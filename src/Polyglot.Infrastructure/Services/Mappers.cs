using Polyglot.Application.Dtos;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;

namespace Polyglot.Infrastructure.Services;

internal static class Mappers
{
    public static string? Clean(this string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public static LanguageDto ToDto(this Language l, bool isActive) => new()
    {
        Id = l.Id, Name = l.Name, NativeName = l.NativeName, Code = l.Code, Level = l.Level,
        TranslationLanguage = l.TranslationLanguage, SortOrder = l.SortOrder, IsActive = isActive, CreatedAt = l.CreatedAt
    };

    public static AlphabetLetterDto ToDto(this AlphabetLetter l) => new()
    {
        Id = l.Id, AlphabetId = l.AlphabetId, Upper = l.Upper, Lower = l.Lower, Name = l.Name,
        Pronunciation = l.Pronunciation, Transcription = l.Transcription, ExampleWord = l.ExampleWord,
        ExampleTranslation = l.ExampleTranslation, Notes = l.Notes, SortOrder = l.SortOrder
    };

    public static void Apply(this AlphabetLetter e, AlphabetLetterDto d)
    {
        e.Upper = (d.Upper ?? string.Empty).Trim();
        e.Lower = (d.Lower ?? string.Empty).Trim();
        e.Name = d.Name.Trim();
        e.Pronunciation = d.Pronunciation.Clean();
        e.Transcription = d.Transcription.Clean();
        e.ExampleWord = d.ExampleWord.Clean();
        e.ExampleTranslation = d.ExampleTranslation.Clean();
        e.Notes = d.Notes.Clean();
    }

    public static VocabularyEntryDto ToDto(this VocabularyEntry v) => new()
    {
        Id = v.Id, LanguageId = v.LanguageId, Word = v.Word, TranslationBg = v.TranslationBg, TranslationEn = v.TranslationEn,
        Pronunciation = v.Pronunciation, Ipa = v.Ipa, PartOfSpeech = v.PartOfSpeech, CategoryId = v.CategoryId,
        CategoryName = v.Category?.Name, Level = v.Level, Notes = v.Notes, IsFavorite = v.IsFavorite, IsLearned = v.IsLearned,
        IsDifficult = v.IsDifficult, CreatedAt = v.CreatedAt,
        Examples = v.ExampleSentences.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).Select(x => new ExampleSentenceDto
        {
            Id = x.Id, Text = x.Text, TranslationBg = x.TranslationBg, TranslationEn = x.TranslationEn
        }).ToList(),
        Mastery = v.Progress?.Mastery ?? MasteryLevel.New,
        NextReview = v.Progress?.NextReview,
        CorrectCount = v.Progress?.CorrectCount ?? 0,
        WrongCount = v.Progress?.WrongCount ?? 0
    };

    public static void Apply(this VocabularyEntry e, VocabularyEntryDto d)
    {
        e.Word = d.Word.Trim();
        e.TranslationBg = d.TranslationBg.Trim();
        e.TranslationEn = d.TranslationEn.Clean();
        e.Pronunciation = d.Pronunciation.Clean();
        e.Ipa = d.Ipa.Clean();
        e.PartOfSpeech = d.PartOfSpeech.Clean();
        e.CategoryId = d.CategoryId;
        e.Level = d.Level;
        e.Notes = d.Notes.Clean();
        e.IsFavorite = d.IsFavorite;
        e.IsLearned = d.IsLearned;
        e.IsDifficult = d.IsDifficult;
    }

    public static List<ExampleSentence> ToEntities(this IEnumerable<ExampleSentenceDto> examples) =>
        examples.Where(x => !string.IsNullOrWhiteSpace(x.Text)).Select((x, i) => new ExampleSentence
        {
            Text = x.Text.Trim(), TranslationBg = x.TranslationBg.Clean(), TranslationEn = x.TranslationEn.Clean(), SortOrder = i
        }).ToList();

    public static GrammarTopicDto ToDto(this GrammarTopic t) => new()
    {
        Id = t.Id, LanguageId = t.LanguageId, CategoryId = t.CategoryId, CategoryName = t.Category?.Name, Title = t.Title,
        Level = t.Level, Theory = t.Theory, Rules = t.Rules, Formula = t.Formula, Notes = t.Notes, CreatedAt = t.CreatedAt,
        Examples = t.Examples.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).Select(x => new GrammarExampleDto
        {
            Id = x.Id, Text = x.Text, TranslationBg = x.TranslationBg, TranslationEn = x.TranslationEn, Notes = x.Notes
        }).ToList(),
        Mastery = t.Progress?.Mastery ?? MasteryLevel.New,
        NextReview = t.Progress?.NextReview
    };

    public static PronounDto ToDto(this Pronoun p) => new()
    {
        Id = p.Id, LanguageId = p.LanguageId, Category = p.Category, Form = p.Form, TranslationBg = p.TranslationBg,
        TranslationEn = p.TranslationEn, GrammaticalCategory = p.GrammaticalCategory, Gender = p.Gender, Number = p.Number,
        Person = p.Person, Case = p.Case, ExampleSentence = p.ExampleSentence, ExampleTranslation = p.ExampleTranslation,
        Notes = p.Notes, SortOrder = p.SortOrder,
        Forms = p.Forms.OrderBy(f => f.SortOrder).ThenBy(f => f.Id).Select(f => new PronounFormDto
        {
            Id = f.Id, Label = f.Label, Form = f.Form, Notes = f.Notes
        }).ToList(),
        Mastery = p.Progress?.Mastery ?? MasteryLevel.New,
        NextReview = p.Progress?.NextReview
    };

    public static void Apply(this Pronoun e, PronounDto d)
    {
        e.Category = d.Category;
        e.Form = d.Form.Trim();
        e.TranslationBg = d.TranslationBg.Trim();
        e.TranslationEn = d.TranslationEn.Clean();
        e.GrammaticalCategory = d.GrammaticalCategory.Clean();
        e.Gender = d.Gender.Clean();
        e.Number = d.Number.Clean();
        e.Person = d.Person.Clean();
        e.Case = d.Case.Clean();
        e.ExampleSentence = d.ExampleSentence.Clean();
        e.ExampleTranslation = d.ExampleTranslation.Clean();
        e.Notes = d.Notes.Clean();
        e.SortOrder = d.SortOrder;
    }

    public static List<PronounForm> ToEntities(this IEnumerable<PronounFormDto> forms) =>
        forms.Where(f => !string.IsNullOrWhiteSpace(f.Label) && !string.IsNullOrWhiteSpace(f.Form)).Select((f, i) => new PronounForm
        {
            Label = f.Label.Trim(), Form = f.Form.Trim(), Notes = f.Notes.Clean(), SortOrder = i
        }).ToList();

    public static SentenceStructureDto ToDto(this SentenceStructure s) => new()
    {
        Id = s.Id, LanguageId = s.LanguageId, Title = s.Title, Level = s.Level, SentenceType = s.SentenceType,
        Theory = s.Theory, Formula = s.Formula, Notes = s.Notes, CreatedAt = s.CreatedAt,
        Examples = s.Examples.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).Select(x => new SentenceExampleDto
        {
            Id = x.Id, Text = x.Text, TranslationBg = x.TranslationBg, Segments = x.Segments
        }).ToList(),
        Mastery = s.Progress?.Mastery ?? MasteryLevel.New,
        NextReview = s.Progress?.NextReview
    };
}
