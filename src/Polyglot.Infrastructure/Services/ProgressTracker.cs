using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Logic;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

/// <summary>
/// Единственото място, което променя прогреса. Прогрес се създава/обновява САМО при реален отговор или оценка –
/// показването на материал никога не го отбелязва като усвоен.
/// </summary>
public class ProgressTracker
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public ProgressTracker(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    /// <summary>Прилага оценка и записва ред в журнала (ReviewSchedules). Извикващият вика SaveChanges.</summary>
    public async Task<SrsResult> ApplyAsync(StudyItemType type, int itemId, ReviewRating rating, string source, CancellationToken ct)
    {
        var languageId = await ResolveLanguageIdAsync(type, itemId, ct);
        var progress = await GetOrCreateAsync(type, itemId, ct);
        var now = _clock.UtcNow;
        var before = progress.IntervalDays;

        var result = SpacedRepetitionScheduler.Schedule(
            new SrsState(progress.Repetitions, progress.IntervalDays, progress.EaseFactor, progress.CorrectCount, progress.WrongCount),
            rating, now);

        progress.Repetitions = result.Repetitions;
        progress.IntervalDays = result.IntervalDays;
        progress.EaseFactor = result.EaseFactor;
        progress.CorrectCount = result.CorrectCount;
        progress.WrongCount = result.WrongCount;
        progress.NextReview = result.NextReview;
        progress.Mastery = result.Mastery;
        progress.DifficultyScore = result.Difficulty;
        progress.LastPracticed = now;

        _db.ReviewSchedules.Add(new ReviewSchedule
        {
            LanguageId = languageId,
            ItemType = type,
            ItemId = itemId,
            ReviewedAt = now,
            Rating = rating,
            WasCorrect = rating != ReviewRating.Again,
            IntervalBeforeDays = before,
            IntervalAfterDays = result.IntervalDays,
            NextReview = result.NextReview,
            Source = source
        });
        return result;
    }

    private async Task<int> ResolveLanguageIdAsync(StudyItemType type, int id, CancellationToken ct)
    {
        int? languageId = type switch
        {
            StudyItemType.Word => await _db.VocabularyEntries.Where(x => x.Id == id).Select(x => (int?)x.LanguageId).FirstOrDefaultAsync(ct),
            StudyItemType.Grammar => await _db.GrammarTopics.Where(x => x.Id == id).Select(x => (int?)x.LanguageId).FirstOrDefaultAsync(ct),
            StudyItemType.Pronoun => await _db.Pronouns.Where(x => x.Id == id).Select(x => (int?)x.LanguageId).FirstOrDefaultAsync(ct),
            StudyItemType.SentenceStructure => await _db.SentenceStructures.Where(x => x.Id == id).Select(x => (int?)x.LanguageId).FirstOrDefaultAsync(ct),
            _ => throw new ValidationFailedException("itemType", "За този вид материал не се следи прогрес.")
        };
        return languageId ?? throw new NotFoundException("Учебният материал не е намерен.");
    }

    private async Task<ProgressBase> GetOrCreateAsync(StudyItemType type, int id, CancellationToken ct)
    {
        switch (type)
        {
            case StudyItemType.Word:
            {
                var p = await _db.WordProgress.FirstOrDefaultAsync(x => x.VocabularyEntryId == id, ct);
                if (p == null) { p = new WordProgress { VocabularyEntryId = id }; _db.WordProgress.Add(p); }
                return p;
            }
            case StudyItemType.Grammar:
            {
                var p = await _db.GrammarProgress.FirstOrDefaultAsync(x => x.GrammarTopicId == id, ct);
                if (p == null) { p = new GrammarProgress { GrammarTopicId = id }; _db.GrammarProgress.Add(p); }
                return p;
            }
            case StudyItemType.Pronoun:
            {
                var p = await _db.PronounProgress.FirstOrDefaultAsync(x => x.PronounId == id, ct);
                if (p == null) { p = new PronounProgress { PronounId = id }; _db.PronounProgress.Add(p); }
                return p;
            }
            case StudyItemType.SentenceStructure:
            {
                var p = await _db.SentenceStructureProgress.FirstOrDefaultAsync(x => x.SentenceStructureId == id, ct);
                if (p == null) { p = new SentenceStructureProgress { SentenceStructureId = id }; _db.SentenceStructureProgress.Add(p); }
                return p;
            }
            default:
                throw new ValidationFailedException("itemType", "За този вид материал не се следи прогрес.");
        }
    }
}
