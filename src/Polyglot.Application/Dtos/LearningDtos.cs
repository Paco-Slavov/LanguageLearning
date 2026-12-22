using System.ComponentModel.DataAnnotations;
using Polyglot.Domain.Enums;

namespace Polyglot.Application.Dtos;

// ---------- Упражнения ----------

public class ExerciseAvailabilityDto
{
    public ExerciseType Type { get; set; }
    public bool IsAvailable { get; set; }
    public int AvailableItems { get; set; }
    public string? Message { get; set; }
}

public class GenerateExerciseRequest
{
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    public ExerciseType Type { get; set; }
    /// <summary>Категория на думите (за речникови упражнения), граматическа категория (за граматика) или вид местоимение (за местоимения).</summary>
    public int? CategoryId { get; set; }
    public CefrLevel? Level { get; set; }
    [Range(1, 50)] public int Count { get; set; } = 10;
    public ExerciseMode Mode { get; set; } = ExerciseMode.Mixed;
}

public class QuestionDto
{
    public int Id { get; set; }
    public int Index { get; set; }
    /// <summary>choice | text | matching | ordering</summary>
    public string Kind { get; set; } = "choice";
    public string Instruction { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public string? Hint { get; set; }
    /// <summary>Текст за произнасяне (на изучавания език), ако има смисъл.</summary>
    public string? SpeakText { get; set; }
    public List<string> Options { get; set; } = new();
    public List<MatchItemDto> Lefts { get; set; } = new();
    public List<string> Rights { get; set; } = new();
    public List<string> Tokens { get; set; } = new();
}

public class MatchItemDto
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class ExerciseSessionDto
{
    public int ExerciseId { get; set; }
    public ExerciseType Type { get; set; }
    public int LanguageId { get; set; }
    public string? Notice { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}

public class PairAnswerDto
{
    public int Id { get; set; }
    public string Right { get; set; } = string.Empty;
}

public class SubmitAnswerRequest
{
    [Range(1, int.MaxValue)] public int QuestionId { get; set; }
    public string? Answer { get; set; }
    public List<PairAnswerDto>? Pairs { get; set; }
    /// <summary>Правилен, но несигурен отговор – води до по-умерено увеличаване на интервала.</summary>
    public bool Unsure { get; set; }
}

public class PairResultDto
{
    public int Id { get; set; }
    public string Left { get; set; } = string.Empty;
    public string CorrectRight { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class AnswerResultDto
{
    public bool IsCorrect { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
    public List<PairResultDto>? PairResults { get; set; }
    public MasteryLevel? Mastery { get; set; }
    public DateTime? NextReview { get; set; }
}

public class ExerciseResultDto
{
    public int ExerciseId { get; set; }
    public int Total { get; set; }
    public int Answered { get; set; }
    public int Correct { get; set; }
    public double Percent { get; set; }
}

public class ExerciseHistoryDto
{
    public int ExerciseId { get; set; }
    public int LanguageId { get; set; }
    public string LanguageName { get; set; } = string.Empty;
    public ExerciseType Type { get; set; }
    public ExerciseMode Mode { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int Total { get; set; }
    public int Correct { get; set; }
    public double Percent { get; set; }
}

// ---------- Повторение ----------

public class ReviewItemDto
{
    public StudyItemType ItemType { get; set; }
    public int ItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public bool IsNew { get; set; }
    public DateTime? NextReview { get; set; }
    public MasteryLevel Mastery { get; set; }
}

public class ReviewTodayDto
{
    public int LanguageId { get; set; }
    public int DailyLimit { get; set; }
    public int TotalDue { get; set; }
    public int TotalNew { get; set; }
    public List<ReviewItemDto> Words { get; set; } = new();
    public List<ReviewItemDto> Grammar { get; set; } = new();
    public List<ReviewItemDto> Pronouns { get; set; } = new();
    public List<ReviewItemDto> Sentences { get; set; } = new();
}

public class RateRequest
{
    public StudyItemType ItemType { get; set; }
    [Range(1, int.MaxValue)] public int ItemId { get; set; }
    public ReviewRating Rating { get; set; }
    /// <summary>Ако потребителят е въвел грешен отговор, оценката се свежда до „Отново“.</summary>
    public bool? WasCorrect { get; set; }
}

public class RateResultDto
{
    public ReviewRating AppliedRating { get; set; }
    public DateTime NextReview { get; set; }
    public double IntervalDays { get; set; }
    public MasteryLevel Mastery { get; set; }
}

public class ReviewWordPromptDto
{
    public int Id { get; set; }
    public string Word { get; set; } = string.Empty;
    public string? Pronunciation { get; set; }
    public string? PartOfSpeech { get; set; }
    public TranslationLanguage TranslationLanguage { get; set; }
}

public class CheckWordRequest
{
    [Range(1, int.MaxValue)] public int WordId { get; set; }
    public string? Answer { get; set; }
}

public class CheckWordResultDto
{
    public bool IsCorrect { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
}

// ---------- Прогрес ----------

public class ProgressOverviewDto
{
    public int? LanguageId { get; set; }
    public int TotalWords { get; set; }
    public int LearnedWords { get; set; }
    public int MasteredWords { get; set; }
    public int WordsToReview { get; set; }
    public int GrammarTopics { get; set; }
    public int GrammarTopicsLearned { get; set; }
    public int ExercisesCompleted { get; set; }
    public double AverageSuccess { get; set; }
}

public class LanguageProgressDto
{
    public int LanguageId { get; set; }
    public string LanguageName { get; set; } = string.Empty;
    public int Words { get; set; }
    public int LearnedWords { get; set; }
    public int MasteredWords { get; set; }
    public int GrammarTopics { get; set; }
    public int GrammarTopicsLearned { get; set; }
    public int ExercisesCompleted { get; set; }
    public double AverageSuccess { get; set; }
}

public class HardWordDto
{
    public int Id { get; set; }
    public int LanguageId { get; set; }
    public string Word { get; set; } = string.Empty;
    public string? Translation { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public double DifficultyScore { get; set; }
}

public class DailyActivityDto
{
    public DateTime Date { get; set; }
    public int Answers { get; set; }
    public int Correct { get; set; }
}
