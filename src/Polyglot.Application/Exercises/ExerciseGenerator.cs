using System.Text.RegularExpressions;
using Polyglot.Application.Logic;
using Polyglot.Domain.Enums;

namespace Polyglot.Application.Exercises;

public enum QuestionKind { Choice, Text, Matching, Ordering }

public sealed class SentenceItem
{
    public string Text { get; init; } = string.Empty;
    public string? Bg { get; init; }
    public string? En { get; init; }
}

public sealed class WordItem
{
    public int Id { get; init; }
    public string Word { get; init; } = string.Empty;
    public string? Bg { get; init; }
    public string? En { get; init; }
    public string? PartOfSpeech { get; init; }
    public string? Pronunciation { get; init; }
    public List<SentenceItem> Sentences { get; init; } = new();
}

public sealed class LetterItem
{
    public int Id { get; init; }
    public string Upper { get; init; } = string.Empty;
    public string Lower { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Pronunciation { get; init; }
    public string Display => string.IsNullOrWhiteSpace(Lower) || Lower == Upper ? Upper : string.IsNullOrWhiteSpace(Upper) ? Lower : Upper + Lower;
}

public sealed class GrammarExampleItem
{
    public int TopicId { get; init; }
    public string TopicTitle { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public string? Bg { get; init; }
    public string? En { get; init; }
}

public sealed class PronounItem
{
    public int Id { get; init; }
    public string Form { get; init; } = string.Empty;
    public string? Bg { get; init; }
    public string? En { get; init; }
    public string? Example { get; init; }
    public string? ExampleTranslation { get; init; }
}

public sealed class SentencePoolItem
{
    public StudyItemType Source { get; init; }
    public int SourceId { get; init; }
    public string Text { get; init; } = string.Empty;
    public string? Bg { get; init; }
    public string? En { get; init; }
}

public sealed class GenerationInput
{
    public int Count { get; set; } = 10;
    public TranslationLanguage Translation { get; set; } = TranslationLanguage.Bulgarian;
    public List<WordItem> Words { get; set; } = new();
    public List<WordItem> DistractorWords { get; set; } = new();
    public List<LetterItem> Letters { get; set; } = new();
    public List<GrammarExampleItem> GrammarExamples { get; set; } = new();
    public List<GrammarExampleItem> AllGrammarExamples { get; set; } = new();
    public List<PronounItem> Pronouns { get; set; } = new();
    public List<PronounItem> AllPronouns { get; set; } = new();
    public List<SentencePoolItem> Sentences { get; set; } = new();
}

public sealed record GenPair(int SourceId, string Left, string Right);

public sealed class GenQuestion
{
    public QuestionKind Kind { get; set; }
    public string Instruction { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public string? SpeakText { get; set; }
    public StudyItemType Source { get; set; }
    public int? SourceId { get; set; }
    public List<string> Options { get; set; } = new();
    public List<string> Accepted { get; set; } = new();
    public List<GenPair> Pairs { get; set; } = new();
    public List<string> Rights { get; set; } = new();
    public List<string> Tokens { get; set; } = new();
}

public sealed class GenerationOutput
{
    public List<GenQuestion> Questions { get; set; } = new();
    public int AvailableQuestions { get; set; }
    public string? Notice { get; set; }
    /// <summary>Ако не може да се генерира валидно упражнение – разбираемо съобщение за потребителя.</summary>
    public string? Error { get; set; }
    public bool Ok => Error == null && Questions.Count > 0;
}

/// <summary>
/// Генерира въпроси единствено от подадените записи (които идват от SQL Server). Не използва външни източници.
/// Всеки въпрос се основава на различен учебен елемент; верният отговор винаги присъства; вариантите са уникални.
/// </summary>
public static class ExerciseGenerator
{
    private const string Blank = "_____";

    public static GenerationOutput Generate(ExerciseType type, GenerationInput input, Random rng)
    {
        var output = new GenerationOutput();
        List<GenQuestion> all;
        string? error;
        switch (type)
        {
            case ExerciseType.MultipleChoice: all = BuildMultipleChoice(input, rng, out error); break;
            case ExerciseType.TranslationWriting: all = BuildTranslationWriting(input, rng, out error); break;
            case ExerciseType.ReverseTranslation: all = BuildReverseTranslation(input, rng, out error); break;
            case ExerciseType.WordMatching: all = BuildMatching(input, rng, out error); break;
            case ExerciseType.FillInBlanks: all = BuildFillInBlanks(input, rng, out error); break;
            case ExerciseType.AlphabetPractice: all = BuildAlphabet(input, rng, out error); break;
            case ExerciseType.GrammarExercise: all = BuildGrammar(input, rng, out error); break;
            case ExerciseType.PronounExercise: all = BuildPronouns(input, rng, out error); break;
            case ExerciseType.SentenceConstruction: all = BuildSentences(input, rng, out error); break;
            default: throw new ArgumentOutOfRangeException(nameof(type));
        }

        output.AvailableQuestions = all.Count;
        if (all.Count == 0)
        {
            output.Error = error ?? "Няма достатъчно учебно съдържание за този вид упражнение.";
            return output;
        }

        output.Questions = all.Take(Math.Max(1, input.Count)).ToList();
        if (all.Count < input.Count)
            output.Notice = $"Заявени са {input.Count} въпроса, но от наличното съдържание могат да се създадат само {all.Count} различни. Думите не се повтарят в рамките на сесията.";
        return output;
    }

    // ---------- помощни ----------

    public static List<T> Shuffle<T>(IEnumerable<T> source, Random rng)
    {
        var list = source.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    private static string? Tr(WordItem w, TranslationLanguage tr) => tr == TranslationLanguage.English ? w.En : w.Bg;
    private static string? Tr(GrammarExampleItem e, TranslationLanguage tr) => (tr == TranslationLanguage.English ? e.En : e.Bg) is { Length: > 0 } t ? t : null;
    private static string? Tr(PronounItem p, TranslationLanguage tr) => tr == TranslationLanguage.English ? p.En : p.Bg;
    private static string? Tr(SentencePoolItem s, TranslationLanguage tr) => tr == TranslationLanguage.English ? s.En : s.Bg;
    private static string? Tr(SentenceItem s, TranslationLanguage tr) => tr == TranslationLanguage.English ? s.En : s.Bg;
    private static bool Has(string? s) => !string.IsNullOrWhiteSpace(s);
    private static string TrName(TranslationLanguage tr) => tr == TranslationLanguage.English ? "английски" : "български";

    /// <summary>Избира до (total-1) правдоподобни грешни отговора, различни от верния и помежду си. null, ако не стигат.</summary>
    private static List<string>? MakeOptions(string correct, IEnumerable<string> orderedDistractorPool, Random rng, int total = 4)
    {
        var picked = new List<string>();
        var seen = new HashSet<string> { TextNormalizer.Normalize(correct) };
        foreach (var d in orderedDistractorPool)
        {
            if (!Has(d)) continue;
            if (seen.Add(TextNormalizer.Normalize(d))) picked.Add(d);
            if (picked.Count == total - 1) break;
        }
        if (picked.Count == 0) return null;
        picked.Add(correct);
        return Shuffle(picked, rng);
    }

    private static GenQuestion Choice(string instruction, string prompt, string correct, List<string> options,
        StudyItemType source, int? sourceId, string? speak = null, string? hint = null) => new()
    {
        Kind = QuestionKind.Choice,
        Instruction = instruction,
        Prompt = prompt,
        Hint = hint,
        SpeakText = speak,
        Source = source,
        SourceId = sourceId,
        Options = options,
        Accepted = new List<string> { correct }
    };

    private static Match? FindWord(string sentence, string word)
    {
        if (!Has(sentence) || !Has(word)) return null;
        var rx = new Regex($@"(?<![\p{{L}}\p{{M}}]){Regex.Escape(word.Trim())}(?![\p{{L}}\p{{M}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var m = rx.Match(sentence);
        return m.Success ? m : null;
    }

    // ---------- 1. Multiple Choice ----------

    private static List<GenQuestion> BuildMultipleChoice(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var pool = inp.DistractorWords.Where(w => Has(Tr(w, tr))).ToList();
        var distinct = TextNormalizer.DistinctTexts(pool.Select(w => Tr(w, tr)!)).Count;
        var result = new List<GenQuestion>();
        error = null;
        if (distinct < 4)
        {
            error = $"За „Избор на правилен превод“ са нужни поне 4 думи с различен {TrName(tr)} превод. Налични: {distinct}. Добави още думи в „Моят речник“.";
            return result;
        }

        foreach (var w in Shuffle(inp.Words.Where(x => Has(Tr(x, tr))), rng))
        {
            var correct = Tr(w, tr)!;
            var ordered = Shuffle(pool.Where(d => d.Id != w.Id), rng)
                .OrderBy(d => Has(w.PartOfSpeech) && string.Equals(d.PartOfSpeech, w.PartOfSpeech, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .Select(d => Tr(d, tr)!);
            var options = MakeOptions(correct, ordered, rng);
            if (options == null) continue;
            result.Add(Choice("Избери правилния превод", w.Word, correct, options, StudyItemType.Word, w.Id, w.Word, w.Pronunciation));
        }
        if (result.Count == 0) error = "Няма думи с превод, подходящи за избраните филтри.";
        return result;
    }

    // ---------- 2. Translation Writing ----------

    private static List<GenQuestion> BuildTranslationWriting(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = Shuffle(inp.Words.Where(w => Has(Tr(w, tr))), rng).Select(w => new GenQuestion
        {
            Kind = QuestionKind.Text,
            Instruction = $"Напиши превода на {TrName(tr)}",
            Prompt = w.Word,
            Hint = w.PartOfSpeech,
            SpeakText = w.Word,
            Source = StudyItemType.Word,
            SourceId = w.Id,
            Accepted = TextNormalizer.SplitVariants(Tr(w, tr))
        }).ToList();
        error = result.Count == 0 ? $"Няма думи с {TrName(tr)} превод, подходящи за избраните филтри." : null;
        return result;
    }

    // ---------- 3. Reverse Translation ----------

    private static List<GenQuestion> BuildReverseTranslation(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = new List<GenQuestion>();
        foreach (var w in Shuffle(inp.Words.Where(x => Has(Tr(x, tr))), rng))
        {
            var norm = TextNormalizer.Normalize(Tr(w, tr));
            // думи с идентичен превод (синоними) също са верни отговори
            var accepted = TextNormalizer.DistinctTexts(
                new[] { w.Word }.Concat(inp.DistractorWords.Where(d => d.Id != w.Id && TextNormalizer.Normalize(Tr(d, tr)) == norm).Select(d => d.Word))).ToList();
            result.Add(new GenQuestion
            {
                Kind = QuestionKind.Text,
                Instruction = "Напиши думата на изучавания език",
                Prompt = Tr(w, tr)!,
                Hint = w.PartOfSpeech,
                Source = StudyItemType.Word,
                SourceId = w.Id,
                Accepted = accepted
            });
        }
        error = result.Count == 0 ? $"Няма думи с {TrName(tr)} превод, подходящи за избраните филтри." : null;
        return result;
    }

    // ---------- 4. Word Matching ----------

    private static List<GenQuestion> BuildMatching(GenerationInput inp, Random rng, out string? error)
    {
        const int perRound = 5;
        var tr = inp.Translation;
        var remaining = Shuffle(inp.Words.Where(w => Has(Tr(w, tr))), rng);
        var result = new List<GenQuestion>();

        while (remaining.Count >= 3)
        {
            var chunk = new List<WordItem>();
            var usedTr = new HashSet<string>();
            var usedWord = new HashSet<string>();
            foreach (var w in remaining)
            {
                if (chunk.Count == perRound) break;
                if (usedTr.Contains(TextNormalizer.Normalize(Tr(w, tr))) || usedWord.Contains(TextNormalizer.Normalize(w.Word))) continue;
                chunk.Add(w);
                usedTr.Add(TextNormalizer.Normalize(Tr(w, tr)));
                usedWord.Add(TextNormalizer.Normalize(w.Word));
            }
            if (chunk.Count < 3) break;
            foreach (var w in chunk) remaining.Remove(w);

            var pairs = chunk.Select(w => new GenPair(w.Id, w.Word, Tr(w, tr)!)).ToList();
            result.Add(new GenQuestion
            {
                Kind = QuestionKind.Matching,
                Instruction = "Свържи думите с техния превод",
                Prompt = "Свържи думите",
                Source = StudyItemType.Word,
                Pairs = pairs,
                Rights = Shuffle(pairs.Select(p => p.Right), rng)
            });
        }
        error = result.Count == 0
            ? $"За „Свързване на думи“ са нужни поне 3 думи с различен {TrName(tr)} превод. Добави още думи в „Моят речник“."
            : null;
        return result;
    }

    // ---------- 5. Fill in the Blanks ----------

    private static List<GenQuestion> BuildFillInBlanks(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = new List<GenQuestion>();
        foreach (var w in Shuffle(inp.Words, rng))
        {
            foreach (var s in Shuffle(w.Sentences, rng))
            {
                var m = FindWord(s.Text, w.Word);
                if (m == null) continue;
                var prompt = s.Text.Remove(m.Index, m.Length).Insert(m.Index, Blank);
                var accepted = TextNormalizer.DistinctTexts(new[] { m.Value, w.Word }).ToList();
                result.Add(new GenQuestion
                {
                    Kind = QuestionKind.Text,
                    Instruction = "Попълни липсващата дума",
                    Prompt = prompt,
                    Hint = Tr(s, tr) ?? Tr(w, tr),
                    Source = StudyItemType.Word,
                    SourceId = w.Id,
                    Accepted = accepted
                });
                break; // една дума – един въпрос
            }
        }
        error = result.Count == 0
            ? "Няма примерни изречения, в които думата да се среща точно както е записана в речника. Добави примерни изречения към думите."
            : null;
        return result;
    }

    // ---------- 6. Alphabet Practice ----------

    private static List<GenQuestion> BuildAlphabet(GenerationInput inp, Random rng, out string? error)
    {
        var letters = inp.Letters.Where(l => Has(l.Name) && Has(l.Display)).ToList();
        var result = new List<GenQuestion>();
        error = null;
        var distinctNames = TextNormalizer.DistinctTexts(letters.Select(l => l.Name)).Count;
        if (distinctNames < 4)
        {
            error = $"За „Упражнения с букви“ са нужни поне 4 букви с име. Налични: {distinctNames}. Добави букви в модул „Азбуки“.";
            return result;
        }
        var pronPool = letters.Where(l => Has(l.Pronunciation)).ToList();
        var pronDistinct = TextNormalizer.DistinctTexts(pronPool.Select(l => l.Pronunciation!)).Count;

        foreach (var l in Shuffle(letters, rng))
        {
            var variants = new List<int> { 1, 2 };
            if (Has(l.Pronunciation) && pronDistinct >= 4) variants.Add(3);
            var v = variants[rng.Next(variants.Count)];
            var others = Shuffle(letters.Where(x => x.Id != l.Id), rng);
            List<string>? options;
            GenQuestion q;
            switch (v)
            {
                case 1:
                    options = MakeOptions(l.Name, others.Select(x => x.Name), rng);
                    if (options == null) continue;
                    q = Choice("Как се казва буквата?", l.Display, l.Name, options, StudyItemType.Letter, l.Id);
                    break;
                case 2:
                    options = MakeOptions(l.Display, others.Select(x => x.Display), rng);
                    if (options == null) continue;
                    q = Choice("Коя е буквата?", l.Name, l.Display, options, StudyItemType.Letter, l.Id);
                    break;
                default:
                    options = MakeOptions(l.Pronunciation!, others.Where(x => Has(x.Pronunciation)).Select(x => x.Pronunciation!), rng);
                    if (options == null) continue;
                    q = Choice("Какво е произношението на буквата?", l.Display, l.Pronunciation!, options, StudyItemType.Letter, l.Id);
                    break;
            }
            result.Add(q);
        }
        return result;
    }

    // ---------- 7. Grammar ----------

    private static List<GenQuestion> BuildGrammar(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = new List<GenQuestion>();
        var topics = inp.AllGrammarExamples.GroupBy(e => e.TopicId).Select(g => g.First().TopicTitle).ToList();
        var topicVariantOk = TextNormalizer.DistinctTexts(topics).Count >= 2;
        var translated = inp.AllGrammarExamples.Where(e => Has(Tr(e, tr))).ToList();
        var translationVariantOk = TextNormalizer.DistinctTexts(translated.Select(e => Tr(e, tr)!)).Count >= 4;

        foreach (var e in Shuffle(inp.GrammarExamples.Where(x => Has(x.Text)), rng))
        {
            var variants = new List<int>();
            if (topicVariantOk) variants.Add(1);
            if (translationVariantOk && Has(Tr(e, tr))) variants.Add(2);
            if (variants.Count == 0) continue;
            var v = variants[rng.Next(variants.Count)];

            List<string>? options;
            if (v == 1)
            {
                var pool = Shuffle(inp.AllGrammarExamples.Where(x => x.TopicId != e.TopicId).Select(x => x.TopicTitle), rng);
                options = MakeOptions(e.TopicTitle, pool, rng);
                if (options == null) continue;
                result.Add(Choice("Към коя граматическа тема принадлежи изречението?", e.Text, e.TopicTitle, options,
                    StudyItemType.Grammar, e.TopicId, e.Text));
            }
            else
            {
                var correct = Tr(e, tr)!;
                var pool = Shuffle(translated.Where(x => x.TopicId != e.TopicId || x.Text != e.Text).Select(x => Tr(x, tr)!), rng);
                options = MakeOptions(correct, pool, rng);
                if (options == null) continue;
                result.Add(Choice("Избери верния превод на изречението", e.Text, correct, options,
                    StudyItemType.Grammar, e.TopicId, e.Text, e.TopicTitle));
            }
        }
        error = result.Count == 0
            ? "За граматически упражнения са нужни граматически теми с примерни изречения (поне 2 теми с примери или поне 4 примера с превод). Добави примери към граматическите теми."
            : null;
        return result;
    }

    // ---------- 8. Pronouns ----------

    private static List<GenQuestion> BuildPronouns(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = new List<GenQuestion>();
        var withTr = inp.AllPronouns.Where(p => Has(Tr(p, tr))).ToList();
        var trOk = TextNormalizer.DistinctTexts(withTr.Select(p => Tr(p, tr)!)).Count >= 4;
        var formOk = TextNormalizer.DistinctTexts(withTr.Select(p => p.Form)).Count >= 4;

        foreach (var p in Shuffle(inp.Pronouns, rng))
        {
            var variants = new List<int>();
            if (trOk && Has(Tr(p, tr))) { variants.Add(1); if (formOk) variants.Add(2); }
            if (Has(p.Example) && FindWord(p.Example!, p.Form) != null) variants.Add(3);
            if (variants.Count == 0) continue;
            var v = variants[rng.Next(variants.Count)];

            if (v == 1)
            {
                var correct = Tr(p, tr)!;
                var options = MakeOptions(correct, Shuffle(withTr.Where(x => x.Id != p.Id), rng).Select(x => Tr(x, tr)!), rng);
                if (options == null) continue;
                result.Add(Choice("Избери превода на местоимението", p.Form, correct, options, StudyItemType.Pronoun, p.Id, p.Form));
            }
            else if (v == 2)
            {
                var myTr = TextNormalizer.Normalize(Tr(p, tr));
                // изключват се форми със същия превод, за да няма два верни варианта
                var pool = Shuffle(withTr.Where(x => x.Id != p.Id && TextNormalizer.Normalize(Tr(x, tr)) != myTr), rng).Select(x => x.Form);
                var options = MakeOptions(p.Form, pool, rng);
                if (options == null) continue;
                result.Add(Choice("Избери местоимението на изучавания език", Tr(p, tr)!, p.Form, options, StudyItemType.Pronoun, p.Id));
            }
            else
            {
                var m = FindWord(p.Example!, p.Form)!;
                result.Add(new GenQuestion
                {
                    Kind = QuestionKind.Text,
                    Instruction = "Попълни липсващото местоимение",
                    Prompt = p.Example!.Remove(m.Index, m.Length).Insert(m.Index, Blank),
                    Hint = Has(p.ExampleTranslation) ? p.ExampleTranslation : Tr(p, tr),
                    Source = StudyItemType.Pronoun,
                    SourceId = p.Id,
                    Accepted = TextNormalizer.DistinctTexts(new[] { m.Value, p.Form }).ToList()
                });
            }
        }
        error = result.Count == 0
            ? "За упражнения с местоимения са нужни поне 4 местоимения с различен превод или местоимения с примерно изречение, съдържащо формата. Добави ги в модул „Местоимения“."
            : null;
        return result;
    }

    // ---------- 9. Sentence Construction ----------

    private static List<GenQuestion> BuildSentences(GenerationInput inp, Random rng, out string? error)
    {
        var tr = inp.Translation;
        var result = new List<GenQuestion>();
        var seen = new HashSet<string>();
        foreach (var s in Shuffle(inp.Sentences, rng))
        {
            var tokens = s.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToList();
            if (tokens.Count < 3 || !seen.Add(TextNormalizer.Normalize(s.Text))) continue;

            List<string>? shuffled = null;
            for (var i = 0; i < 8; i++)
            {
                var candidate = Shuffle(tokens, rng);
                if (!candidate.SequenceEqual(tokens)) { shuffled = candidate; break; }
            }
            if (shuffled == null) continue; // всички думи са еднакви – няма смислено разбъркване

            var translation = Tr(s, tr) ?? s.Bg ?? s.En;
            result.Add(new GenQuestion
            {
                Kind = QuestionKind.Ordering,
                Instruction = "Подреди думите, за да получиш изречение",
                Prompt = Has(translation) ? translation! : "Изграждане на изречение",
                Source = s.Source,
                SourceId = s.SourceId,
                Tokens = shuffled,
                Accepted = new List<string> { string.Join(' ', tokens) }
            });
        }
        error = result.Count == 0
            ? "Няма примерни изречения с поне 3 думи. Добави примери към думите или към структурите на изреченията."
            : null;
        return result;
    }
}
