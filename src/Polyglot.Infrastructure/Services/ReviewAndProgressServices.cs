using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

public class ReviewService : IReviewService
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;
    private readonly ProgressTracker _tracker;

    public ReviewService(PolyglotDbContext db, IClock clock, ProgressTracker tracker)
    {
        _db = db;
        _clock = clock;
        _tracker = tracker;
    }

    public async Task<ReviewTodayDto> GetTodayAsync(int languageId, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == languageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        var settings = await _db.UserSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        var limit = settings?.DailyReviewLimit ?? 30;
        var end = _clock.EndOfTodayUtc;
        var remaining = limit;

        var dto = new ReviewTodayDto { LanguageId = languageId, DailyLimit = limit };

        // 1) Просрочени/за днес – първо най-старите
        dto.Words = await _db.WordProgress.AsNoTracking()
            .Where(p => p.VocabularyEntry.LanguageId == languageId && p.NextReview != null && p.NextReview <= end)
            .OrderBy(p => p.NextReview).Take(remaining)
            .Select(p => new ReviewItemDto
            {
                ItemType = StudyItemType.Word, ItemId = p.VocabularyEntryId, Title = p.VocabularyEntry.Word,
                Subtitle = p.VocabularyEntry.PartOfSpeech, NextReview = p.NextReview, Mastery = p.Mastery
            }).ToListAsync(ct);
        remaining -= dto.Words.Count;

        dto.Grammar = await _db.GrammarProgress.AsNoTracking()
            .Where(p => p.GrammarTopic.LanguageId == languageId && p.NextReview != null && p.NextReview <= end)
            .OrderBy(p => p.NextReview).Take(Math.Max(0, remaining))
            .Select(p => new ReviewItemDto
            {
                ItemType = StudyItemType.Grammar, ItemId = p.GrammarTopicId, Title = p.GrammarTopic.Title,
                Subtitle = p.GrammarTopic.Category.Name, NextReview = p.NextReview, Mastery = p.Mastery
            }).ToListAsync(ct);
        remaining -= dto.Grammar.Count;

        dto.Pronouns = await _db.PronounProgress.AsNoTracking()
            .Where(p => p.Pronoun.LanguageId == languageId && p.NextReview != null && p.NextReview <= end)
            .OrderBy(p => p.NextReview).Take(Math.Max(0, remaining))
            .Select(p => new ReviewItemDto
            {
                ItemType = StudyItemType.Pronoun, ItemId = p.PronounId, Title = p.Pronoun.Form,
                Subtitle = null, NextReview = p.NextReview, Mastery = p.Mastery
            }).ToListAsync(ct);
        remaining -= dto.Pronouns.Count;

        dto.Sentences = await _db.SentenceStructureProgress.AsNoTracking()
            .Where(p => p.SentenceStructure.LanguageId == languageId && p.NextReview != null && p.NextReview <= end)
            .OrderBy(p => p.NextReview).Take(Math.Max(0, remaining))
            .Select(p => new ReviewItemDto
            {
                ItemType = StudyItemType.SentenceStructure, ItemId = p.SentenceStructureId, Title = p.SentenceStructure.Title,
                Subtitle = null, NextReview = p.NextReview, Mastery = p.Mastery
            }).ToListAsync(ct);
        remaining -= dto.Sentences.Count;
        dto.TotalDue = dto.Words.Count + dto.Grammar.Count + dto.Pronouns.Count + dto.Sentences.Count;

        // 2) Нови (още неупражнявани) – само докато има свободен дневен лимит
        if (remaining > 0)
        {
            var newWords = await _db.VocabularyEntries.AsNoTracking()
                .Where(v => v.LanguageId == languageId && v.Progress == null)
                .OrderBy(v => v.CreatedAt).ThenBy(v => v.Id).Take(remaining)
                .Select(v => new ReviewItemDto
                {
                    ItemType = StudyItemType.Word, ItemId = v.Id, Title = v.Word, Subtitle = v.PartOfSpeech, IsNew = true
                }).ToListAsync(ct);
            dto.Words.AddRange(newWords);
            remaining -= newWords.Count;
        }
        if (remaining > 0)
        {
            var newTopics = await _db.GrammarTopics.AsNoTracking()
                .Where(t => t.LanguageId == languageId && t.Progress == null)
                .OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).Take(remaining)
                .Select(t => new ReviewItemDto
                {
                    ItemType = StudyItemType.Grammar, ItemId = t.Id, Title = t.Title, Subtitle = t.Category.Name, IsNew = true
                }).ToListAsync(ct);
            dto.Grammar.AddRange(newTopics);
            remaining -= newTopics.Count;
        }
        if (remaining > 0)
        {
            var newPronouns = await _db.Pronouns.AsNoTracking()
                .Where(p => p.LanguageId == languageId && p.Progress == null)
                .OrderBy(p => p.Category).ThenBy(p => p.SortOrder).Take(remaining)
                .Select(p => new ReviewItemDto
                {
                    ItemType = StudyItemType.Pronoun, ItemId = p.Id, Title = p.Form, IsNew = true
                }).ToListAsync(ct);
            dto.Pronouns.AddRange(newPronouns);
            remaining -= newPronouns.Count;
        }
        if (remaining > 0)
        {
            var newStructures = await _db.SentenceStructures.AsNoTracking()
                .Where(s => s.LanguageId == languageId && s.Progress == null)
                .OrderBy(s => s.CreatedAt).ThenBy(s => s.Id).Take(remaining)
                .Select(s => new ReviewItemDto
                {
                    ItemType = StudyItemType.SentenceStructure, ItemId = s.Id, Title = s.Title, IsNew = true
                }).ToListAsync(ct);
            dto.Sentences.AddRange(newStructures);
        }
        dto.TotalNew = dto.Words.Count(x => x.IsNew) + dto.Grammar.Count(x => x.IsNew)
                       + dto.Pronouns.Count(x => x.IsNew) + dto.Sentences.Count(x => x.IsNew);
        return dto;
    }

    public async Task<RateResultDto> RateAsync(RateRequest request, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(request.Rating)) throw new ValidationFailedException("rating", "Невалидна оценка.");
        // Грешен отговор не може да бъде оценен като „знаех го“.
        var rating = request.WasCorrect == false ? ReviewRating.Again : request.Rating;
        var srs = await _tracker.ApplyAsync(request.ItemType, request.ItemId, rating, "review", ct);
        await _db.SaveChangesAsync(ct);
        return new RateResultDto
        {
            AppliedRating = rating, NextReview = srs.NextReview, IntervalDays = srs.IntervalDays, Mastery = srs.Mastery
        };
    }

    public async Task<ReviewWordPromptDto> GetWordPromptAsync(int wordId, CancellationToken ct = default)
    {
        var v = await _db.VocabularyEntries.AsNoTracking().Include(x => x.Language).FirstOrDefaultAsync(x => x.Id == wordId, ct)
                ?? throw new NotFoundException("Думата не е намерена.");
        return new ReviewWordPromptDto
        {
            Id = v.Id, Word = v.Word, Pronunciation = v.Pronunciation, PartOfSpeech = v.PartOfSpeech,
            TranslationLanguage = EffectiveTranslation(v)
        };
    }

    public async Task<CheckWordResultDto> CheckWordAsync(CheckWordRequest request, CancellationToken ct = default)
    {
        var v = await _db.VocabularyEntries.AsNoTracking().Include(x => x.Language).FirstOrDefaultAsync(x => x.Id == request.WordId, ct)
                ?? throw new NotFoundException("Думата не е намерена.");
        var translation = EffectiveTranslation(v) == TranslationLanguage.English ? v.TranslationEn! : v.TranslationBg;
        var accepted = TextNormalizer.SplitVariants(translation);
        return new CheckWordResultDto
        {
            IsCorrect = accepted.Any(a => TextNormalizer.SameText(a, request.Answer)),
            CorrectAnswer = translation
        };
    }

    /// <summary>Използва се английски превод само ако е избран за езика И съществува за думата.</summary>
    private static TranslationLanguage EffectiveTranslation(VocabularyEntry v) =>
        v.Language.TranslationLanguage == TranslationLanguage.English && !string.IsNullOrWhiteSpace(v.TranslationEn)
            ? TranslationLanguage.English
            : TranslationLanguage.Bulgarian;
}

public class ProgressService : IProgressService
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public ProgressService(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<ProgressOverviewDto> GetOverviewAsync(int? languageId, CancellationToken ct = default)
    {
        var end = _clock.EndOfTodayUtc;
        var words = _db.VocabularyEntries.AsNoTracking().Where(v => languageId == null || v.LanguageId == languageId);
        var topics = _db.GrammarTopics.AsNoTracking().Where(t => languageId == null || t.LanguageId == languageId);
        var exercises = _db.Exercises.AsNoTracking().Where(e => e.CompletedAt != null && (languageId == null || e.LanguageId == languageId));
        var answered = _db.ExerciseQuestions.AsNoTracking()
            .Where(q => q.IsCorrect != null && (languageId == null || q.Exercise.LanguageId == languageId));

        var answeredCount = await answered.CountAsync(ct);
        var correctCount = answeredCount == 0 ? 0 : await answered.CountAsync(q => q.IsCorrect == true, ct);

        return new ProgressOverviewDto
        {
            LanguageId = languageId,
            TotalWords = await words.CountAsync(ct),
            LearnedWords = await words.CountAsync(v => v.IsLearned, ct),
            MasteredWords = await words.CountAsync(v => v.Progress != null && v.Progress.Mastery >= MasteryLevel.Known, ct),
            WordsToReview = await words.CountAsync(v => v.Progress != null && v.Progress.NextReview != null && v.Progress.NextReview <= end, ct),
            GrammarTopics = await topics.CountAsync(ct),
            GrammarTopicsLearned = await topics.CountAsync(t => t.Progress != null && t.Progress.Mastery >= MasteryLevel.Known, ct),
            ExercisesCompleted = await exercises.CountAsync(ct),
            AverageSuccess = answeredCount == 0 ? 0 : Math.Round(correctCount * 100.0 / answeredCount, 1)
        };
    }

    public async Task<List<LanguageProgressDto>> GetByLanguageAsync(CancellationToken ct = default)
    {
        var languages = await _db.Languages.AsNoTracking().OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync(ct);
        var result = new List<LanguageProgressDto>();
        foreach (var l in languages)
        {
            var o = await GetOverviewAsync(l.Id, ct);
            result.Add(new LanguageProgressDto
            {
                LanguageId = l.Id, LanguageName = l.Name, Words = o.TotalWords, LearnedWords = o.LearnedWords,
                MasteredWords = o.MasteredWords, GrammarTopics = o.GrammarTopics, GrammarTopicsLearned = o.GrammarTopicsLearned,
                ExercisesCompleted = o.ExercisesCompleted, AverageSuccess = o.AverageSuccess
            });
        }
        return result;
    }

    public async Task<List<HardWordDto>> GetHardestWordsAsync(int? languageId, int take, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        var list = await _db.WordProgress.AsNoTracking()
            .Where(p => p.WrongCount > 0 && (languageId == null || p.VocabularyEntry.LanguageId == languageId))
            .OrderByDescending(p => p.DifficultyScore).ThenByDescending(p => p.WrongCount).Take(take)
            .Select(p => new HardWordDto
            {
                Id = p.VocabularyEntryId, LanguageId = p.VocabularyEntry.LanguageId, Word = p.VocabularyEntry.Word,
                Translation = p.VocabularyEntry.TranslationBg, CorrectCount = p.CorrectCount, WrongCount = p.WrongCount,
                DifficultyScore = p.DifficultyScore
            }).ToListAsync(ct);
        return list;
    }

    public async Task<List<DailyActivityDto>> GetDailyActivityAsync(int? languageId, int days, CancellationToken ct = default)
    {
        days = Math.Clamp(days, 1, 365);
        var firstLocalDay = DateTime.Today.AddDays(-(days - 1));
        var sinceUtc = firstLocalDay.ToUniversalTime();
        var rows = await _db.ReviewSchedules.AsNoTracking()
            .Where(r => r.ReviewedAt >= sinceUtc && (languageId == null || r.LanguageId == languageId))
            .Select(r => new { r.ReviewedAt, r.WasCorrect }).ToListAsync(ct);

        var byDay = rows
            .GroupBy(r => DateTime.SpecifyKind(r.ReviewedAt, DateTimeKind.Utc).ToLocalTime().Date)
            .ToDictionary(g => g.Key, g => (Total: g.Count(), Correct: g.Count(x => x.WasCorrect)));

        var result = new List<DailyActivityDto>();
        for (var i = 0; i < days; i++)
        {
            var day = firstLocalDay.AddDays(i);
            byDay.TryGetValue(day, out var v);
            result.Add(new DailyActivityDto { Date = day, Answers = v.Total, Correct = v.Correct });
        }
        return result;
    }
}
