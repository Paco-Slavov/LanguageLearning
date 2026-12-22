using Polyglot.Domain.Enums;

namespace Polyglot.Application.Logic;

public sealed record SrsState(int Repetitions, double IntervalDays, double EaseFactor, int CorrectCount, int WrongCount);

public sealed record SrsResult(
    int Repetitions,
    double IntervalDays,
    double EaseFactor,
    DateTime NextReview,
    MasteryLevel Mastery,
    double Difficulty,
    int CorrectCount,
    int WrongCount);

/// <summary>
/// Алгоритъм, вдъхновен от SM-2. Интервалите зависят единствено от реалните оценки/резултати –
/// самото показване на материал никога не го прави „усвоен“.
/// </summary>
public static class SpacedRepetitionScheduler
{
    public const double MinEase = 1.3;
    public const double MaxIntervalDays = 365;
    /// <summary>Грешен отговор: връщане след ~10 минути.</summary>
    public const double AgainIntervalDays = 10.0 / (24 * 60);

    public static SrsResult Schedule(SrsState s, ReviewRating rating, DateTime nowUtc)
    {
        var reps = s.Repetitions;
        var interval = s.IntervalDays;
        var ease = s.EaseFactor;
        var correct = s.CorrectCount;
        var wrong = s.WrongCount;

        switch (rating)
        {
            case ReviewRating.Again:
                wrong++;
                reps = 0;
                ease = Math.Max(MinEase, ease - 0.20);
                interval = AgainIntervalDays;
                break;

            case ReviewRating.Hard: // правилен, но несигурен – умерено увеличаване
                correct++;
                ease = Math.Max(MinEase, ease - 0.15);
                interval = reps == 0 ? 0.5 : Math.Max(1, interval * 1.2);
                reps++;
                break;

            case ReviewRating.Good: // правилен и уверен
                correct++;
                interval = reps == 0 ? 1 : reps == 1 ? 3 : interval * ease;
                reps++;
                break;

            case ReviewRating.Easy:
                correct++;
                ease += 0.15;
                interval = reps == 0 ? 4 : reps == 1 ? 7 : interval * ease * 1.3;
                reps++;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(rating));
        }

        interval = Math.Min(MaxIntervalDays, interval);
        var next = nowUtc.AddDays(interval);
        var mastery = ComputeMastery(reps, interval, correct, wrong);
        var difficulty = ComputeDifficulty(correct, wrong, ease);
        return new SrsResult(reps, interval, ease, next, mastery, difficulty, correct, wrong);
    }

    public static MasteryLevel ComputeMastery(int repetitions, double intervalDays, int correct, int wrong)
    {
        if (correct + wrong == 0) return MasteryLevel.New;
        if (repetitions == 0) return MasteryLevel.Learning;
        if (repetitions >= 4 && intervalDays >= 30) return MasteryLevel.Mastered;
        if (repetitions >= 2 && intervalDays >= 7) return MasteryLevel.Known;
        if (repetitions >= 2) return MasteryLevel.Familiar;
        return MasteryLevel.Learning;
    }

    /// <summary>0–100: комбинация от дял грешки и лекота (ease factor).</summary>
    public static double ComputeDifficulty(int correct, int wrong, double ease)
    {
        var attempts = correct + wrong;
        if (attempts == 0) return 0;
        var wrongRatio = (double)wrong / attempts;
        var easePenalty = Math.Max(0, (2.5 - ease) / 1.2 * 30);
        return Math.Round(Math.Clamp(wrongRatio * 70 + easePenalty, 0, 100), 1);
    }

    /// <summary>Оценка от упражнение: грешен → Отново; верен, но несигурен → Трудно; верен → Добре.</summary>
    public static ReviewRating RatingFromAnswer(bool isCorrect, bool unsure) =>
        !isCorrect ? ReviewRating.Again : unsure ? ReviewRating.Hard : ReviewRating.Good;
}
