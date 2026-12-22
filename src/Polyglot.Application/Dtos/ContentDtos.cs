using System.ComponentModel.DataAnnotations;
using Polyglot.Domain.Enums;

namespace Polyglot.Application.Dtos;

// ---------- Езици ----------

public class LanguageDto
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [StringLength(100)] public string? NativeName { get; set; }
    [Required, StringLength(20)] public string Code { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public TranslationLanguage TranslationLanguage { get; set; } = TranslationLanguage.Bulgarian;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class LanguageStatsDto
{
    public int Words { get; set; }
    public int Letters { get; set; }
    public int GrammarTopics { get; set; }
    public int Pronouns { get; set; }
    public int SentenceStructures { get; set; }
    public int Exercises { get; set; }
    public bool HasContent => Words + Letters + GrammarTopics + Pronouns + SentenceStructures + Exercises > 0;
}

// ---------- Азбуки ----------

public class AlphabetDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [StringLength(500)] public string? Description { get; set; }
    public int LetterCount { get; set; }
}

public class AlphabetLetterDto
{
    public int Id { get; set; }
    public int AlphabetId { get; set; }
    [StringLength(20)] public string Upper { get; set; } = string.Empty;
    [StringLength(20)] public string Lower { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    [StringLength(200)] public string? Pronunciation { get; set; }
    [StringLength(200)] public string? Transcription { get; set; }
    [StringLength(200)] public string? ExampleWord { get; set; }
    [StringLength(200)] public string? ExampleTranslation { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Речник ----------

public class WordCategoryDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    public int WordCount { get; set; }
}

public class ExampleSentenceDto
{
    public int Id { get; set; }
    [Required, StringLength(1000)] public string Text { get; set; } = string.Empty;
    [StringLength(1000)] public string? TranslationBg { get; set; }
    [StringLength(1000)] public string? TranslationEn { get; set; }
}

public class VocabularyEntryDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    [Required, StringLength(300)] public string Word { get; set; } = string.Empty;
    [Required, StringLength(500)] public string TranslationBg { get; set; } = string.Empty;
    [StringLength(500)] public string? TranslationEn { get; set; }
    [StringLength(300)] public string? Pronunciation { get; set; }
    [StringLength(300)] public string? Ipa { get; set; }
    [StringLength(100)] public string? PartOfSpeech { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public CefrLevel? Level { get; set; }
    [StringLength(4000)] public string? Notes { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsLearned { get; set; }
    public bool IsDifficult { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ExampleSentenceDto> Examples { get; set; } = new();

    // само за четене
    public MasteryLevel Mastery { get; set; }
    public DateTime? NextReview { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
}

public class VocabularyQuery
{
    public int LanguageId { get; set; }
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? PartOfSpeech { get; set; }
    public CefrLevel? Level { get; set; }
    public bool? Favorite { get; set; }
    public bool? Learned { get; set; }
    public bool? Difficult { get; set; }
    /// <summary>word | translation | date | level | category</summary>
    public string SortBy { get; set; } = "word";
    public bool Descending { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class VocabularyFlagsDto
{
    public bool? IsFavorite { get; set; }
    public bool? IsLearned { get; set; }
    public bool? IsDifficult { get; set; }
}

public class LookupEntryDto
{
    public string Word { get; set; } = string.Empty;
    public string? TranslationBg { get; set; }
    public string? TranslationEn { get; set; }
}

// ---------- Граматика ----------

public class GrammarCategoryDto
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public int SortOrder { get; set; }
}

public class GrammarExampleDto
{
    public int Id { get; set; }
    [Required, StringLength(1000)] public string Text { get; set; } = string.Empty;
    [StringLength(1000)] public string? TranslationBg { get; set; }
    [StringLength(1000)] public string? TranslationEn { get; set; }
    [StringLength(1000)] public string? Notes { get; set; }
}

public class GrammarTopicDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public string? Theory { get; set; }
    public string? Rules { get; set; }
    [StringLength(2000)] public string? Formula { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<GrammarExampleDto> Examples { get; set; } = new();
    public MasteryLevel Mastery { get; set; }
    public DateTime? NextReview { get; set; }
}

public class GrammarQuery
{
    public int LanguageId { get; set; }
    public int? CategoryId { get; set; }
    public CefrLevel? Level { get; set; }
    public string? Search { get; set; }
}

// ---------- Местоимения ----------

public class PronounFormDto
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Label { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Form { get; set; } = string.Empty;
    [StringLength(500)] public string? Notes { get; set; }
}

public class PronounDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    public PronounCategory Category { get; set; } = PronounCategory.Personal;
    [Required, StringLength(200)] public string Form { get; set; } = string.Empty;
    [Required, StringLength(300)] public string TranslationBg { get; set; } = string.Empty;
    [StringLength(300)] public string? TranslationEn { get; set; }
    [StringLength(150)] public string? GrammaticalCategory { get; set; }
    [StringLength(50)] public string? Gender { get; set; }
    [StringLength(50)] public string? Number { get; set; }
    [StringLength(50)] public string? Person { get; set; }
    [StringLength(100)] public string? Case { get; set; }
    [StringLength(1000)] public string? ExampleSentence { get; set; }
    [StringLength(1000)] public string? ExampleTranslation { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public int SortOrder { get; set; }
    public List<PronounFormDto> Forms { get; set; } = new();
    public MasteryLevel Mastery { get; set; }
    public DateTime? NextReview { get; set; }
}

public class PronounTableRowDto
{
    public int PronounId { get; set; }
    public string Form { get; set; } = string.Empty;
    public string TranslationBg { get; set; } = string.Empty;
    public Dictionary<string, string> Cells { get; set; } = new();
}

public class PronounTableDto
{
    public PronounCategory Category { get; set; }
    public string CategoryLabel { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public List<PronounTableRowDto> Rows { get; set; } = new();
}

// ---------- Структура на изреченията ----------

public class SentenceExampleDto
{
    public int Id { get; set; }
    [Required, StringLength(1000)] public string Text { get; set; } = string.Empty;
    [StringLength(1000)] public string? TranslationBg { get; set; }
    [StringLength(1000)] public string? Segments { get; set; }
}

public class SentenceStructureDto
{
    public int Id { get; set; }
    [Range(1, int.MaxValue)] public int LanguageId { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public SentenceType SentenceType { get; set; } = SentenceType.Positive;
    public string? Theory { get; set; }
    [StringLength(2000)] public string? Formula { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SentenceExampleDto> Examples { get; set; } = new();
    public MasteryLevel Mastery { get; set; }
    public DateTime? NextReview { get; set; }
}

public class SentenceStructureQuery
{
    public int LanguageId { get; set; }
    public CefrLevel? Level { get; set; }
    public SentenceType? SentenceType { get; set; }
    public string? Search { get; set; }
}

// ---------- Настройки ----------

public class SettingsDto
{
    [RegularExpression("^(light|dark)$", ErrorMessage = "Темата трябва да е „light“ или „dark“.")]
    public string Theme { get; set; } = "light";
    [Range(1, 500)] public int DailyReviewLimit { get; set; } = 30;
    [Range(0.3, 2.0)] public double SpeechRate { get; set; } = 1.0;
    public bool ShowTooltips { get; set; } = true;
    public int? ActiveLanguageId { get; set; }
    public string? VoicePreferencesJson { get; set; }
}
