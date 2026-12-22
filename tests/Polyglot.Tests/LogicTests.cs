using Polyglot.Application.Exercises;
using Polyglot.Application.Logic;
using Polyglot.Domain.Enums;

namespace Polyglot.Tests;

public class SchedulerTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static SrsState From(SrsResult r) => new(r.Repetitions, r.IntervalDays, r.EaseFactor, r.CorrectCount, r.WrongCount);

    [Fact]
    public void Good_ratings_grow_the_interval_and_mastery()
    {
        var r1 = SpacedRepetitionScheduler.Schedule(new SrsState(0, 0, 2.5, 0, 0), ReviewRating.Good, Now);
        Assert.Equal(1, r1.IntervalDays, 6);
        Assert.Equal(MasteryLevel.Learning, r1.Mastery);

        var r2 = SpacedRepetitionScheduler.Schedule(From(r1), ReviewRating.Good, Now);
        Assert.Equal(3, r2.IntervalDays, 6);
        Assert.Equal(MasteryLevel.Familiar, r2.Mastery);

        var r3 = SpacedRepetitionScheduler.Schedule(From(r2), ReviewRating.Good, Now);
        Assert.True(r3.IntervalDays > 7);
        Assert.Equal(MasteryLevel.Known, r3.Mastery);
    }

    [Fact]
    public void Again_resets_repetitions_and_lowers_ease()
    {
        var known = new SrsState(3, 8, 2.5, 3, 0);
        var r = SpacedRepetitionScheduler.Schedule(known, ReviewRating.Again, Now);
        Assert.Equal(0, r.Repetitions);
        Assert.True(r.IntervalDays < 0.01);
        Assert.True(r.EaseFactor < 2.5);
        Assert.Equal(1, r.WrongCount);
    }

    [Fact]
    public void Easier_ratings_give_longer_intervals()
    {
        var s = new SrsState(2, 3, 2.5, 2, 0);
        var hard = SpacedRepetitionScheduler.Schedule(s, ReviewRating.Hard, Now).IntervalDays;
        var good = SpacedRepetitionScheduler.Schedule(s, ReviewRating.Good, Now).IntervalDays;
        var easy = SpacedRepetitionScheduler.Schedule(s, ReviewRating.Easy, Now).IntervalDays;
        Assert.True(hard < good && good < easy);
    }

    [Fact]
    public void No_attempts_means_new()
        => Assert.Equal(MasteryLevel.New, SpacedRepetitionScheduler.ComputeMastery(0, 0, 0, 0));
}

public class TextAndCsvTests
{
    [Fact]
    public void Normalizer_ignores_case_and_punctuation()
        => Assert.True(TextNormalizer.SameText("  Hello, World! ", "hello world"));

    [Fact]
    public void Variants_are_split()
        => Assert.Equal(4, TextNormalizer.SplitVariants("къща, дом; жилище").Count);

    [Fact]
    public void Csv_parses_bom_quotes_semicolons_and_line_numbers()
    {
        var csv = "\uFEFFWord;TranslationBg;Notes\r\nhouse;къща;\"a;b\"\r\n\r\n\"say \"\"hi\"\"\";здравей;x\r\n";
        var t = CsvTable.Parse(csv);
        Assert.Equal(3, t.Headers.Count);
        Assert.Equal(2, t.Rows.Count);
        Assert.Equal("a;b", t.Get(t.Rows[0], "Notes"));
        Assert.Equal("say \"hi\"", t.Get(t.Rows[1], "word"));
        Assert.Equal(4, t.Rows[1].Line);
    }

    [Fact]
    public void Csv_writer_roundtrips()
    {
        var written = CsvWriter.Write(new[] { new string?[] { "a,b", "c" } });
        Assert.Equal("a,b", CsvTable.Parse("h1,h2\r\n" + written).Rows[0].Cells[0]);
    }
}

public class GeneratorTests
{
    private static WordItem W(int id, string w, string bg, string pos, params string[] sentences) => new()
    {
        Id = id, Word = w, Bg = bg, PartOfSpeech = pos,
        Sentences = sentences.Select(x => new SentenceItem { Text = x, Bg = "превод " + id }).ToList()
    };

    private static List<WordItem> Words() => new()
    {
        W(1, "house", "къща", "noun", "I have a house."), W(2, "dog", "куче", "noun", "The dog runs fast."),
        W(3, "cat", "котка", "noun"), W(4, "run", "бягам", "verb"),
        W(5, "book", "книга", "noun", "This is my book."), W(6, "water", "вода", "noun")
    };

    private static GenerationInput Input(int count = 20, List<WordItem>? words = null)
    {
        var w = words ?? Words();
        return new GenerationInput { Count = count, Words = w, DistractorWords = w };
    }

    [Fact]
    public void MultipleChoice_has_unique_questions_and_valid_options()
    {
        var o = ExerciseGenerator.Generate(ExerciseType.MultipleChoice, Input(), new Random(1));
        Assert.True(o.Ok);
        Assert.Equal(6, o.Questions.Count);
        Assert.NotNull(o.Notice);
        Assert.Equal(6, o.Questions.Select(q => q.SourceId).Distinct().Count());
        Assert.All(o.Questions, q =>
        {
            Assert.Equal(4, q.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.Contains(q.Accepted[0], q.Options);
        });
    }

    [Fact]
    public void MultipleChoice_fails_clearly_with_too_few_words()
    {
        var o = ExerciseGenerator.Generate(ExerciseType.MultipleChoice, Input(5, Words().Take(3).ToList()), new Random(1));
        Assert.False(o.Ok);
        Assert.Contains("4", o.Error);
    }

    [Fact]
    public void TranslationWriting_accepts_normalized_answers()
    {
        var o = ExerciseGenerator.Generate(ExerciseType.TranslationWriting, Input(), new Random(1));
        var q = o.Questions.First(x => x.Prompt == "house");
        Assert.True(AnswerEvaluator.IsCorrect("Къща!", q.Accepted));
    }

    [Fact]
    public void FillInBlanks_uses_only_words_with_sentences()
    {
        var o = ExerciseGenerator.Generate(ExerciseType.FillInBlanks, Input(), new Random(1));
        Assert.True(o.Ok);
        Assert.Equal(3, o.Questions.Count);
        Assert.All(o.Questions, q => Assert.Contains("_____", q.Prompt));
    }

    [Fact]
    public void SentenceConstruction_skips_very_short_sentences()
    {
        var input = new GenerationInput
        {
            Count = 5,
            Sentences = new()
            {
                new SentencePoolItem { Source = StudyItemType.Word, SourceId = 1, Text = "I have a house.", Bg = "Имам къща." },
                new SentencePoolItem { Source = StudyItemType.Word, SourceId = 2, Text = "Hi there", Bg = "x" }
            }
        };
        var o = ExerciseGenerator.Generate(ExerciseType.SentenceConstruction, input, new Random(1));
        Assert.True(o.Ok);
        Assert.Single(o.Questions);
        Assert.Equal(4, o.Questions[0].Tokens.Count);
    }

    [Fact]
    public void Grammar_reports_missing_data_instead_of_inventing_content()
    {
        var o = ExerciseGenerator.Generate(ExerciseType.GrammarExercise, new GenerationInput(), new Random(1));
        Assert.False(o.Ok);
        Assert.False(string.IsNullOrWhiteSpace(o.Error));
    }
}
