using Polyglot.Domain.Enums;

namespace Polyglot.Domain.Entities;

public abstract class Entity
{
    public int Id { get; set; }
}

public class Language : Entity
{
    public string Name { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    /// <summary>BCP-47 код, например en-US, es-ES, ru-RU (използва се за Speech Synthesis).</summary>
    public string Code { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public TranslationLanguage TranslationLanguage { get; set; } = TranslationLanguage.Bulgarian;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Alphabet> Alphabets { get; set; } = new List<Alphabet>();
    public ICollection<WordCategory> WordCategories { get; set; } = new List<WordCategory>();
    public ICollection<VocabularyEntry> VocabularyEntries { get; set; } = new List<VocabularyEntry>();
    public ICollection<GrammarTopic> GrammarTopics { get; set; } = new List<GrammarTopic>();
    public ICollection<Pronoun> Pronouns { get; set; } = new List<Pronoun>();
    public ICollection<SentenceStructure> SentenceStructures { get; set; } = new List<SentenceStructure>();
    public ICollection<Exercise> Exercises { get; set; } = new List<Exercise>();
}

// ---------- Азбуки ----------

public class Alphabet : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<AlphabetLetter> Letters { get; set; } = new List<AlphabetLetter>();
}

public class AlphabetLetter : Entity
{
    public int AlphabetId { get; set; }
    public Alphabet Alphabet { get; set; } = null!;
    public string Upper { get; set; } = string.Empty;
    public string Lower { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Pronunciation { get; set; }
    public string? Transcription { get; set; }
    public string? ExampleWord { get; set; }
    public string? ExampleTranslation { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Речник ----------

public class WordCategory : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
}

public class VocabularyEntry : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Word { get; set; } = string.Empty;
    public string TranslationBg { get; set; } = string.Empty;
    public string? TranslationEn { get; set; }
    public string? Pronunciation { get; set; }
    public string? Ipa { get; set; }
    public string? PartOfSpeech { get; set; }
    public int? CategoryId { get; set; }
    public WordCategory? Category { get; set; }
    public CefrLevel? Level { get; set; }
    public string? Notes { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsLearned { get; set; }
    public bool IsDifficult { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<ExampleSentence> ExampleSentences { get; set; } = new List<ExampleSentence>();
    public WordProgress? Progress { get; set; }
}

public class ExampleSentence : Entity
{
    public int VocabularyEntryId { get; set; }
    public VocabularyEntry VocabularyEntry { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public string? TranslationBg { get; set; }
    public string? TranslationEn { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Граматика ----------

/// <summary>Общи категории (не са специфични за език). Поддържа йерархия (напр. Глаголи → Времена).</summary>
public class GrammarCategory : Entity
{
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public GrammarCategory? Parent { get; set; }
    public ICollection<GrammarCategory> Children { get; set; } = new List<GrammarCategory>();
    public int SortOrder { get; set; }
}

public class GrammarTopic : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public int CategoryId { get; set; }
    public GrammarCategory Category { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public string? Theory { get; set; }
    public string? Rules { get; set; }
    public string? Formula { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<GrammarExample> Examples { get; set; } = new List<GrammarExample>();
    public GrammarProgress? Progress { get; set; }
}

public class GrammarExample : Entity
{
    public int GrammarTopicId { get; set; }
    public GrammarTopic GrammarTopic { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public string? TranslationBg { get; set; }
    public string? TranslationEn { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Местоимения ----------

public class Pronoun : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public PronounCategory Category { get; set; } = PronounCategory.Personal;
    public string Form { get; set; } = string.Empty;
    public string TranslationBg { get; set; } = string.Empty;
    public string? TranslationEn { get; set; }
    public string? GrammaticalCategory { get; set; }
    public string? Gender { get; set; }
    public string? Number { get; set; }
    public string? Person { get; set; }
    public string? Case { get; set; }
    public string? ExampleSentence { get; set; }
    public string? ExampleTranslation { get; set; }
    public string? Notes { get; set; }
    public int SortOrder { get; set; }

    public ICollection<PronounForm> Forms { get; set; } = new List<PronounForm>();
    public PronounProgress? Progress { get; set; }
}

/// <summary>Допълнителна форма на местоимение (колона в таблицата с форми: падеж, род, число и т.н.).</summary>
public class PronounForm : Entity
{
    public int PronounId { get; set; }
    public Pronoun Pronoun { get; set; } = null!;
    public string Label { get; set; } = string.Empty;
    public string Form { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int SortOrder { get; set; }
}

// ---------- Структура на изреченията ----------

public class SentenceStructure : Entity
{
    public int LanguageId { get; set; }
    public Language Language { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public CefrLevel Level { get; set; } = CefrLevel.A1;
    public SentenceType SentenceType { get; set; } = SentenceType.Positive;
    public string? Theory { get; set; }
    /// <summary>Формула/модел, елементите са разделени с „+“, напр. „Subject + Verb + Object“.</summary>
    public string? Formula { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<SentenceExample> Examples { get; set; } = new List<SentenceExample>();
    public SentenceStructureProgress? Progress { get; set; }
}

public class SentenceExample : Entity
{
    public int SentenceStructureId { get; set; }
    public SentenceStructure SentenceStructure { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public string? TranslationBg { get; set; }
    /// <summary>Сегменти на изречението, разделени с „|“, подравнени към елементите на формулата.</summary>
    public string? Segments { get; set; }
    public int SortOrder { get; set; }
}
