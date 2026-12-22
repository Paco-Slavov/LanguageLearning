using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Exercises;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

public class ExerciseService : IExerciseService
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;
    private readonly ProgressTracker _tracker;
    private readonly Random _rng = new();

    public ExerciseService(PolyglotDbContext db, IClock clock, ProgressTracker tracker)
    {
        _db = db;
        _clock = clock;
        _tracker = tracker;
    }

    // ---------- налични упражнения ----------

    public async Task<List<ExerciseAvailabilityDto>> GetAvailabilityAsync(
        int languageId, int? categoryId, CefrLevel? level, ExerciseMode mode, CancellationToken ct = default)
    {
        var result = new List<ExerciseAvailabilityDto>();
        foreach (var type in Enum.GetValues<ExerciseType>())
        {
            var input = await LoadInputAsync(languageId, type, categoryId, level, mode, int.MaxValue, ct);
            var output = ExerciseGenerator.Generate(type, input, _rng);
            result.Add(new ExerciseAvailabilityDto
            {
                Type = type,
                IsAvailable = output.Ok,
                AvailableItems = output.Ok ? output.AvailableQuestions : 0,
                Message = output.Ok ? null : output.Error
            });
        }
        return result;
    }

    // ---------- генериране ----------

    public async Task<ExerciseSessionDto> GenerateAsync(GenerateExerciseRequest request, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(request.Type)) throw new ValidationFailedException("type", "Невалиден вид упражнение.");
        var input = await LoadInputAsync(request.LanguageId, request.Type, request.CategoryId, request.Level, request.Mode, request.Count, ct);
        var output = ExerciseGenerator.Generate(request.Type, input, _rng);
        if (!output.Ok)
            throw new ValidationFailedException("exercise", output.Error ?? "Няма достатъчно учебно съдържание за това упражнение.");

        var exercise = new Exercise
        {
            LanguageId = request.LanguageId,
            Type = request.Type,
            Mode = request.Mode,
            CategoryId = request.CategoryId,
            Level = request.Level,
            RequestedCount = request.Count,
            TotalQuestions = output.Questions.Count,
            StartedAt = _clock.UtcNow
        };

        var entities = new List<ExerciseQuestion>();
        var index = 0;
        foreach (var q in output.Questions)
        {
            var payload = new QuestionPayload
            {
                Kind = QuestionPayload.KindName(q.Kind),
                Instruction = q.Instruction,
                SpeakText = q.SpeakText,
                Pairs = q.Pairs.Select(p => new PayloadPair { Id = p.SourceId, Left = p.Left, Right = p.Right }).ToList(),
                Rights = q.Rights,
                Tokens = q.Tokens
            };
            var entity = new ExerciseQuestion
            {
                OrderIndex = index++,
                Prompt = q.Prompt,
                Hint = q.Hint,
                SourceType = q.Source,
                SourceId = q.SourceId,
                PayloadJson = payload.ToJson()
            };

            var sort = 0;
            if (q.Kind == QuestionKind.Choice)
            {
                var correct = q.Accepted.First();
                foreach (var option in q.Options)
                    entity.Answers.Add(new ExerciseAnswer
                    {
                        Text = option,
                        IsCorrect = TextNormalizer.Normalize(option) == TextNormalizer.Normalize(correct),
                        SortOrder = sort++
                    });
            }
            else if (q.Kind != QuestionKind.Matching)
            {
                foreach (var accepted in q.Accepted)
                    entity.Answers.Add(new ExerciseAnswer { Text = accepted, IsCorrect = true, SortOrder = sort++ });
            }

            exercise.Questions.Add(entity);
            entities.Add(entity);
        }

        _db.Exercises.Add(exercise);
        await _db.SaveChangesAsync(ct);

        var session = new ExerciseSessionDto
        {
            ExerciseId = exercise.Id, Type = exercise.Type, LanguageId = exercise.LanguageId, Notice = output.Notice
        };
        for (var i = 0; i < entities.Count; i++)
        {
            var g = output.Questions[i];
            session.Questions.Add(new QuestionDto
            {
                Id = entities[i].Id,
                Index = i,
                Kind = QuestionPayload.KindName(g.Kind),
                Instruction = g.Instruction,
                Prompt = g.Prompt,
                Hint = g.Hint,
                SpeakText = g.SpeakText,
                Options = g.Kind == QuestionKind.Choice ? g.Options : new List<string>(),
                Lefts = g.Pairs.Select(p => new MatchItemDto { Id = p.SourceId, Text = p.Left }).ToList(),
                Rights = g.Rights,
                Tokens = g.Tokens
            });
        }
        return session;
    }

    // ---------- отговор ----------

    public async Task<AnswerResultDto> SubmitAnswerAsync(int exerciseId, SubmitAnswerRequest request, CancellationToken ct = default)
    {
        var q = await _db.ExerciseQuestions.Include(x => x.Answers)
                    .FirstOrDefaultAsync(x => x.Id == request.QuestionId && x.ExerciseId == exerciseId, ct)
                ?? throw new NotFoundException("Въпросът не е намерен.");
        if (q.AnsweredAt != null) throw new ConflictException("На този въпрос вече е отговорено.");

        var payload = QuestionPayload.FromJson(q.PayloadJson);
        var now = _clock.UtcNow;
        var response = new AnswerResultDto();
        SrsResult? lastSrs = null;

        if (payload.Kind == "matching")
        {
            var given = request.Pairs ?? new List<PairAnswerDto>();
            response.PairResults = new List<PairResultDto>();
            foreach (var pair in payload.Pairs)
            {
                var g = given.FirstOrDefault(x => x.Id == pair.Id);
                var ok = g != null && TextNormalizer.SameText(g.Right, pair.Right);
                response.PairResults.Add(new PairResultDto { Id = pair.Id, Left = pair.Left, CorrectRight = pair.Right, IsCorrect = ok });
                lastSrs = await _tracker.ApplyAsync(StudyItemType.Word, pair.Id,
                    SpacedRepetitionScheduler.RatingFromAnswer(ok, request.Unsure), "exercise", ct);
            }
            response.IsCorrect = response.PairResults.All(r => r.IsCorrect);
            response.CorrectAnswer = string.Join("; ", payload.Pairs.Select(p => $"{p.Left} = {p.Right}"));
            q.UserAnswer = string.Join("; ", given.Select(x => $"{x.Id}={x.Right}"));
        }
        else
        {
            var accepted = q.Answers.Where(a => a.IsCorrect).OrderBy(a => a.SortOrder).Select(a => a.Text).ToList();
            response.IsCorrect = AnswerEvaluator.IsCorrect(request.Answer, accepted);
            response.CorrectAnswer = accepted.FirstOrDefault() ?? string.Empty;
            q.UserAnswer = request.Answer;
            if (q.SourceType != StudyItemType.Letter && q.SourceId != null)
                lastSrs = await _tracker.ApplyAsync(q.SourceType, q.SourceId.Value,
                    SpacedRepetitionScheduler.RatingFromAnswer(response.IsCorrect, request.Unsure), "exercise", ct);
        }

        q.IsCorrect = response.IsCorrect;
        q.AnsweredAt = now;
        await _db.SaveChangesAsync(ct);

        if (lastSrs != null && payload.Kind != "matching")
        {
            response.Mastery = lastSrs.Mastery;
            response.NextReview = lastSrs.NextReview;
        }
        return response;
    }

    public async Task<ExerciseResultDto> CompleteAsync(int exerciseId, CancellationToken ct = default)
    {
        var ex = await _db.Exercises.Include(e => e.Questions).FirstOrDefaultAsync(e => e.Id == exerciseId, ct)
                 ?? throw new NotFoundException("Упражнението не е намерено.");
        var answered = ex.Questions.Count(x => x.AnsweredAt != null);
        var correct = ex.Questions.Count(x => x.IsCorrect == true);
        ex.CorrectCount = correct;
        ex.TotalQuestions = ex.Questions.Count;
        ex.CompletedAt ??= _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new ExerciseResultDto
        {
            ExerciseId = ex.Id,
            Total = ex.TotalQuestions,
            Answered = answered,
            Correct = correct,
            Percent = ex.TotalQuestions == 0 ? 0 : Math.Round(correct * 100.0 / ex.TotalQuestions, 1)
        };
    }

    public async Task<List<ExerciseHistoryDto>> GetHistoryAsync(int? languageId, int take, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 200);
        var list = await _db.Exercises.AsNoTracking()
            .Where(e => e.CompletedAt != null && (languageId == null || e.LanguageId == languageId))
            .OrderByDescending(e => e.CompletedAt).Take(take)
            .Select(e => new { e.Id, e.LanguageId, LanguageName = e.Language.Name, e.Type, e.Mode, e.StartedAt, e.CompletedAt, e.TotalQuestions, e.CorrectCount })
            .ToListAsync(ct);
        return list.Select(e => new ExerciseHistoryDto
        {
            ExerciseId = e.Id, LanguageId = e.LanguageId, LanguageName = e.LanguageName, Type = e.Type, Mode = e.Mode,
            StartedAt = e.StartedAt, CompletedAt = e.CompletedAt, Total = e.TotalQuestions, Correct = e.CorrectCount,
            Percent = e.TotalQuestions == 0 ? 0 : Math.Round(e.CorrectCount * 100.0 / e.TotalQuestions, 1)
        }).ToList();
    }

    // ---------- зареждане на данни от SQL Server ----------

    private async Task<GenerationInput> LoadInputAsync(
        int languageId, ExerciseType type, int? categoryId, CefrLevel? level, ExerciseMode mode, int count, CancellationToken ct)
    {
        var language = await _db.Languages.AsNoTracking().FirstOrDefaultAsync(l => l.Id == languageId, ct)
                       ?? throw new NotFoundException("Езикът не е намерен.");
        var input = new GenerationInput { Count = count, Translation = language.TranslationLanguage };
        var endOfToday = _clock.EndOfTodayUtc;

        bool Passes(int attempts, DateTime? next, bool tracked) => mode switch
        {
            ExerciseMode.New => !tracked || attempts == 0,
            ExerciseMode.Review => tracked && next != null && next <= endOfToday,
            _ => true
        };

        switch (type)
        {
            case ExerciseType.MultipleChoice:
            case ExerciseType.TranslationWriting:
            case ExerciseType.ReverseTranslation:
            case ExerciseType.WordMatching:
            case ExerciseType.FillInBlanks:
            {
                var withSentences = type == ExerciseType.FillInBlanks;
                var rows = await LoadWordRowsAsync(languageId, ct);
                var sentences = withSentences ? await LoadSentencesAsync(languageId, ct) : null;
                input.DistractorWords = rows.Select(r => ToWordItem(r, null)).ToList();
                input.Words = rows
                    .Where(r => (categoryId == null || r.CategoryId == categoryId) && (level == null || r.Level == level) && Passes(r.Attempts, r.Next, r.Tracked))
                    .Select(r => ToWordItem(r, sentences)).ToList();
                break;
            }

            case ExerciseType.SentenceConstruction:
            {
                var rows = await LoadWordRowsAsync(languageId, ct);
                var sentences = await LoadSentencesAsync(languageId, ct);
                foreach (var r in rows.Where(r => (categoryId == null || r.CategoryId == categoryId) && (level == null || r.Level == level) && Passes(r.Attempts, r.Next, r.Tracked)))
                    if (sentences.TryGetValue(r.Id, out var list))
                        input.Sentences.AddRange(list.Select(s => new SentencePoolItem
                        {
                            Source = StudyItemType.Word, SourceId = r.Id, Text = s.Text, Bg = s.Bg, En = s.En
                        }));

                var structures = await _db.SentenceStructures.AsNoTracking().Where(s => s.LanguageId == languageId)
                    .Select(s => new
                    {
                        s.Id, s.Level, Tracked = s.Progress != null,
                        Attempts = s.Progress != null ? s.Progress.CorrectCount + s.Progress.WrongCount : 0,
                        Next = s.Progress != null ? s.Progress.NextReview : null,
                        Examples = s.Examples.Select(x => new { x.Text, x.TranslationBg }).ToList()
                    }).ToListAsync(ct);
                foreach (var s in structures.Where(s => (level == null || s.Level == level) && Passes(s.Attempts, s.Next, s.Tracked)))
                    input.Sentences.AddRange(s.Examples.Select(x => new SentencePoolItem
                    {
                        Source = StudyItemType.SentenceStructure, SourceId = s.Id, Text = x.Text, Bg = x.TranslationBg
                    }));
                break;
            }

            case ExerciseType.AlphabetPractice:
                input.Letters = await _db.AlphabetLetters.AsNoTracking().Where(l => l.Alphabet.LanguageId == languageId)
                    .OrderBy(l => l.AlphabetId).ThenBy(l => l.SortOrder)
                    .Select(l => new LetterItem { Id = l.Id, Upper = l.Upper, Lower = l.Lower, Name = l.Name, Pronunciation = l.Pronunciation })
                    .ToListAsync(ct);
                break;

            case ExerciseType.GrammarExercise:
            {
                var topics = await _db.GrammarTopics.AsNoTracking().Where(t => t.LanguageId == languageId)
                    .Select(t => new
                    {
                        t.Id, t.Title, t.CategoryId, t.Level, Tracked = t.Progress != null,
                        Attempts = t.Progress != null ? t.Progress.CorrectCount + t.Progress.WrongCount : 0,
                        Next = t.Progress != null ? t.Progress.NextReview : null,
                        Examples = t.Examples.OrderBy(x => x.SortOrder).Select(x => new { x.Text, x.TranslationBg, x.TranslationEn }).ToList()
                    }).ToListAsync(ct);

                var categoryIds = categoryId == null ? null : await DescendantGrammarCategoriesAsync(categoryId.Value, ct);
                GrammarExampleItem Map(int id, string title, string text, string? bg, string? en) =>
                    new() { TopicId = id, TopicTitle = title, Text = text, Bg = bg, En = en };

                input.AllGrammarExamples = topics.SelectMany(t => t.Examples.Select(x => Map(t.Id, t.Title, x.Text, x.TranslationBg, x.TranslationEn))).ToList();
                input.GrammarExamples = topics
                    .Where(t => (categoryIds == null || categoryIds.Contains(t.CategoryId)) && (level == null || t.Level == level) && Passes(t.Attempts, t.Next, t.Tracked))
                    .SelectMany(t => t.Examples.Select(x => Map(t.Id, t.Title, x.Text, x.TranslationBg, x.TranslationEn))).ToList();
                break;
            }

            case ExerciseType.PronounExercise:
            {
                var rows = await _db.Pronouns.AsNoTracking().Where(p => p.LanguageId == languageId)
                    .Select(p => new
                    {
                        p.Id, p.Category, p.Form, p.TranslationBg, p.TranslationEn, p.ExampleSentence, p.ExampleTranslation,
                        Tracked = p.Progress != null,
                        Attempts = p.Progress != null ? p.Progress.CorrectCount + p.Progress.WrongCount : 0,
                        Next = p.Progress != null ? p.Progress.NextReview : null
                    }).ToListAsync(ct);
                input.AllPronouns = rows.Select(r => new PronounItem
                {
                    Id = r.Id, Form = r.Form, Bg = r.TranslationBg, En = r.TranslationEn, Example = r.ExampleSentence, ExampleTranslation = r.ExampleTranslation
                }).ToList();
                input.Pronouns = rows
                    .Where(r => (categoryId == null || (int)r.Category == categoryId) && Passes(r.Attempts, r.Next, r.Tracked))
                    .Select(r => new PronounItem
                    {
                        Id = r.Id, Form = r.Form, Bg = r.TranslationBg, En = r.TranslationEn, Example = r.ExampleSentence, ExampleTranslation = r.ExampleTranslation
                    }).ToList();
                break;
            }
        }
        return input;
    }

    private sealed record WordRow(int Id, string Word, string TranslationBg, string? TranslationEn, string? PartOfSpeech,
        string? Pronunciation, int? CategoryId, CefrLevel? Level, bool Tracked, int Attempts, DateTime? Next);

    private async Task<List<WordRow>> LoadWordRowsAsync(int languageId, CancellationToken ct) =>
        await _db.VocabularyEntries.AsNoTracking().Where(v => v.LanguageId == languageId)
            .Select(v => new WordRow(
                v.Id, v.Word, v.TranslationBg, v.TranslationEn, v.PartOfSpeech, v.Pronunciation, v.CategoryId, v.Level,
                v.Progress != null,
                v.Progress != null ? v.Progress.CorrectCount + v.Progress.WrongCount : 0,
                v.Progress != null ? v.Progress.NextReview : null))
            .ToListAsync(ct);

    private async Task<Dictionary<int, List<SentenceItem>>> LoadSentencesAsync(int languageId, CancellationToken ct)
    {
        var rows = await _db.ExampleSentences.AsNoTracking().Where(e => e.VocabularyEntry.LanguageId == languageId)
            .OrderBy(e => e.SortOrder)
            .Select(e => new { e.VocabularyEntryId, e.Text, e.TranslationBg, e.TranslationEn }).ToListAsync(ct);
        return rows.GroupBy(r => r.VocabularyEntryId).ToDictionary(
            g => g.Key,
            g => g.Select(r => new SentenceItem { Text = r.Text, Bg = r.TranslationBg, En = r.TranslationEn }).ToList());
    }

    private static WordItem ToWordItem(WordRow r, Dictionary<int, List<SentenceItem>>? sentences) => new()
    {
        Id = r.Id, Word = r.Word, Bg = r.TranslationBg, En = r.TranslationEn, PartOfSpeech = r.PartOfSpeech, Pronunciation = r.Pronunciation,
        Sentences = sentences != null && sentences.TryGetValue(r.Id, out var list) ? list : new List<SentenceItem>()
    };

    private async Task<HashSet<int>> DescendantGrammarCategoriesAsync(int rootId, CancellationToken ct)
    {
        var all = await _db.GrammarCategories.AsNoTracking().Select(c => new { c.Id, c.ParentId }).ToListAsync(ct);
        var result = new List<int> { rootId };
        for (var i = 0; i < result.Count; i++)
            result.AddRange(all.Where(c => c.ParentId == result[i]).Select(c => c.Id));
        return result.ToHashSet();
    }
}
