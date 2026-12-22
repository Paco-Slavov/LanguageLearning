using Polyglot.Domain.Enums;

namespace Polyglot.Domain.Entities;

// ---------- Упражнения ----------

public class Exercise : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public ExerciseType Type { get; set; }
    public ExerciseMode Mode { get; set; }
    public int? CategoryId { get; set; }
    public CefrLevel? Level { get; set; }
    public int RequestedCount { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ICollection<ExerciseQuestion> Questions { get; set; } = new List<ExerciseQuestion>();
}

public class ExerciseQuestion : Entity
{
    public int ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;
    public int OrderIndex { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public StudyItemType SourceType { get; set; }
    public int? SourceId { get; set; }
    /// <summary>JSON със служебни данни за въпроса (вид, двойки за свързване, разбъркани думи).</summary>
    public string PayloadJson { get; set; } = "{}";
    public string? UserAnswer { get; set; }
    public bool? IsCorrect { get; set; }
    public DateTime? AnsweredAt { get; set; }

    public ICollection<ExerciseAnswer> Answers { get; set; } = new List<ExerciseAnswer>();
}

/// <summary>Варианти за отговор (при избор) или приемливи верни отговори (при писмени въпроси).</summary>
public class ExerciseAnswer : Entity
{
    public int ExerciseQuestionId { get; set; }
    public ExerciseQuestion ExerciseQuestion { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Прогрес и Spaced Repetition ----------

public abstract class ProgressBase : Entity
{
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public DateTime? LastPracticed { get; set; }
    public DateTime? NextReview { get; set; }
    /// <summary>Текущ интервал в дни (може да е дробен, напр. 10 минути = 0.0069).</summary>
    public double IntervalDays { get; set; }
    public double EaseFactor { get; set; } = 2.5;
    public int Repetitions { get; set; }
    public MasteryLevel Mastery { get; set; } = MasteryLevel.New;
    /// <summary>Показател за трудност 0–100 (по-високо = по-трудно).</summary>
    public double DifficultyScore { get; set; }
}

public class WordProgress : ProgressBase
{
    public int VocabularyEntryId { get; set; }
    public VocabularyEntry VocabularyEntry { get; set; } = null!;
}

public class GrammarProgress : ProgressBase
{
    public int GrammarTopicId { get; set; }
    public GrammarTopic GrammarTopic { get; set; } = null!;
}

public class PronounProgress : ProgressBase
{
    public int PronounId { get; set; }
    public Pronoun Pronoun { get; set; } = null!;
}

public class SentenceStructureProgress : ProgressBase
{
    public int SentenceStructureId { get; set; }
    public SentenceStructure SentenceStructure { get; set; } = null!;
}

/// <summary>Журнал на всяко повторение/отговор: основа за история и ежедневна активност.</summary>
public class ReviewSchedule : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public StudyItemType ItemType { get; set; }
    public int ItemId { get; set; }
    public DateTime ReviewedAt { get; set; }
    public ReviewRating Rating { get; set; }
    public bool WasCorrect { get; set; }
    public double IntervalBeforeDays { get; set; }
    public double IntervalAfterDays { get; set; }
    public DateTime NextReview { get; set; }
    /// <summary>"review" или "exercise".</summary>
    public string Source { get; set; } = "review";
}

public class UserSetting : Entity
{
    /// <summary>"light" или "dark".</summary>
    public string Theme { get; set; } = "light";
    public int DailyReviewLimit { get; set; } = 30;
    public double SpeechRate { get; set; } = 1.0;
    public bool ShowTooltips { get; set; } = true;
    public int? ActiveLanguageId { get; set; }
    public Language? ActiveLanguage { get; set; }
    /// <summary>JSON речник: езиков код → voiceURI.</summary>
    public string? VoicePreferencesJson { get; set; }
}
