using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;

namespace Polyglot.Infrastructure.Persistence;

public class PolyglotDbContext : DbContext
{
    public PolyglotDbContext(DbContextOptions<PolyglotDbContext> options) : base(options) { }

    public DbSet<Language> Languages => Set<Language>();
    public DbSet<Alphabet> Alphabets => Set<Alphabet>();
    public DbSet<AlphabetLetter> AlphabetLetters => Set<AlphabetLetter>();
    public DbSet<VocabularyEntry> VocabularyEntries => Set<VocabularyEntry>();
    public DbSet<WordCategory> WordCategories => Set<WordCategory>();
    public DbSet<ExampleSentence> ExampleSentences => Set<ExampleSentence>();
    public DbSet<GrammarCategory> GrammarCategories => Set<GrammarCategory>();
    public DbSet<GrammarTopic> GrammarTopics => Set<GrammarTopic>();
    public DbSet<GrammarExample> GrammarExamples => Set<GrammarExample>();
    public DbSet<Pronoun> Pronouns => Set<Pronoun>();
    public DbSet<PronounForm> PronounForms => Set<PronounForm>();
    public DbSet<SentenceStructure> SentenceStructures => Set<SentenceStructure>();
    public DbSet<SentenceExample> SentenceExamples => Set<SentenceExample>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<ExerciseQuestion> ExerciseQuestions => Set<ExerciseQuestion>();
    public DbSet<ExerciseAnswer> ExerciseAnswers => Set<ExerciseAnswer>();
    public DbSet<WordProgress> WordProgress => Set<WordProgress>();
    public DbSet<GrammarProgress> GrammarProgress => Set<GrammarProgress>();
    public DbSet<PronounProgress> PronounProgress => Set<PronounProgress>();
    public DbSet<SentenceStructureProgress> SentenceStructureProgress => Set<SentenceStructureProgress>();
    public DbSet<ReviewSchedule> ReviewSchedules => Set<ReviewSchedule>();
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();

    private static readonly DateTime SeedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Езиците се защитават от случайно изтриване: всички връзки към Language са Restrict,
        // а изтриването със съдържание става само през LanguageService (с изрично потвърждение).

        b.Entity<Language>(e =>
        {
            e.ToTable("Languages");
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.NativeName).HasMaxLength(100);
            e.Property(x => x.Code).IsRequired().HasMaxLength(20);
            e.HasIndex(x => x.Name).IsUnique();
            e.HasData(
                SeedLanguage(1, "Английски", "English", "en-US"),
                SeedLanguage(2, "Испански", "Español", "es-ES"),
                SeedLanguage(3, "Немски", "Deutsch", "de-DE"),
                SeedLanguage(4, "Френски", "Français", "fr-FR"),
                SeedLanguage(5, "Италиански", "Italiano", "it-IT"),
                SeedLanguage(6, "Руски", "Русский", "ru-RU"));
        });

        b.Entity<Alphabet>(e =>
        {
            e.ToTable("Alphabets");
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasOne(x => x.Language).WithMany(l => l.Alphabets).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.Name }).IsUnique();
        });

        b.Entity<AlphabetLetter>(e =>
        {
            e.ToTable("AlphabetLetters");
            e.Property(x => x.Upper).HasMaxLength(20);
            e.Property(x => x.Lower).HasMaxLength(20);
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Pronunciation).HasMaxLength(200);
            e.Property(x => x.Transcription).HasMaxLength(200);
            e.Property(x => x.ExampleWord).HasMaxLength(200);
            e.Property(x => x.ExampleTranslation).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasOne(x => x.Alphabet).WithMany(a => a.Letters).HasForeignKey(x => x.AlphabetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.AlphabetId, x.SortOrder });
        });

        b.Entity<WordCategory>(e =>
        {
            e.ToTable("WordCategories");
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.HasOne(x => x.Language).WithMany(l => l.WordCategories).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.Name }).IsUnique();
        });

        b.Entity<VocabularyEntry>(e =>
        {
            e.ToTable("VocabularyEntries");
            e.Property(x => x.Word).IsRequired().HasMaxLength(300);
            e.Property(x => x.TranslationBg).IsRequired().HasMaxLength(500);
            e.Property(x => x.TranslationEn).HasMaxLength(500);
            e.Property(x => x.Pronunciation).HasMaxLength(300);
            e.Property(x => x.Ipa).HasMaxLength(300);
            e.Property(x => x.PartOfSpeech).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(4000);
            e.HasOne(x => x.Language).WithMany(l => l.VocabularyEntries).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.LanguageId, x.Word });
            e.HasIndex(x => new { x.LanguageId, x.IsFavorite });
        });

        b.Entity<ExampleSentence>(e =>
        {
            e.ToTable("ExampleSentences");
            e.Property(x => x.Text).IsRequired().HasMaxLength(1000);
            e.Property(x => x.TranslationBg).HasMaxLength(1000);
            e.Property(x => x.TranslationEn).HasMaxLength(1000);
            e.HasOne(x => x.VocabularyEntry).WithMany(v => v.ExampleSentences).HasForeignKey(x => x.VocabularyEntryId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<GrammarCategory>(e =>
        {
            e.ToTable("GrammarCategories");
            e.Property(x => x.Name).IsRequired().HasMaxLength(150);
            e.HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
            e.HasData(SeedGrammarCategories());
        });

        b.Entity<GrammarTopic>(e =>
        {
            e.ToTable("GrammarTopics");
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Formula).HasMaxLength(2000);
            e.HasOne(x => x.Language).WithMany(l => l.GrammarTopics).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.CategoryId });
        });

        b.Entity<GrammarExample>(e =>
        {
            e.ToTable("GrammarExamples");
            e.Property(x => x.Text).IsRequired().HasMaxLength(1000);
            e.Property(x => x.TranslationBg).HasMaxLength(1000);
            e.Property(x => x.TranslationEn).HasMaxLength(1000);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne(x => x.GrammarTopic).WithMany(t => t.Examples).HasForeignKey(x => x.GrammarTopicId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Pronoun>(e =>
        {
            e.ToTable("Pronouns");
            e.Property(x => x.Form).IsRequired().HasMaxLength(200);
            e.Property(x => x.TranslationBg).IsRequired().HasMaxLength(300);
            e.Property(x => x.TranslationEn).HasMaxLength(300);
            e.Property(x => x.GrammaticalCategory).HasMaxLength(150);
            e.Property(x => x.Gender).HasMaxLength(50);
            e.Property(x => x.Number).HasMaxLength(50);
            e.Property(x => x.Person).HasMaxLength(50);
            e.Property(x => x.Case).HasMaxLength(100);
            e.Property(x => x.ExampleSentence).HasMaxLength(1000);
            e.Property(x => x.ExampleTranslation).HasMaxLength(1000);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasOne(x => x.Language).WithMany(l => l.Pronouns).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.Category });
        });

        b.Entity<PronounForm>(e =>
        {
            e.ToTable("PronounForms");
            e.Property(x => x.Label).IsRequired().HasMaxLength(100);
            e.Property(x => x.Form).IsRequired().HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.Pronoun).WithMany(p => p.Forms).HasForeignKey(x => x.PronounId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SentenceStructure>(e =>
        {
            e.ToTable("SentenceStructures");
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Formula).HasMaxLength(2000);
            e.HasOne(x => x.Language).WithMany(l => l.SentenceStructures).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.LanguageId);
        });

        b.Entity<SentenceExample>(e =>
        {
            e.ToTable("SentenceExamples");
            e.Property(x => x.Text).IsRequired().HasMaxLength(1000);
            e.Property(x => x.TranslationBg).HasMaxLength(1000);
            e.Property(x => x.Segments).HasMaxLength(1000);
            e.HasOne(x => x.SentenceStructure).WithMany(s => s.Examples).HasForeignKey(x => x.SentenceStructureId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Exercise>(e =>
        {
            e.ToTable("Exercises");
            e.HasOne(x => x.Language).WithMany(l => l.Exercises).HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.CompletedAt });
        });

        b.Entity<ExerciseQuestion>(e =>
        {
            e.ToTable("ExerciseQuestions");
            e.Property(x => x.Prompt).IsRequired().HasMaxLength(2000);
            e.Property(x => x.Hint).HasMaxLength(2000);
            e.Property(x => x.UserAnswer).HasMaxLength(2000);
            e.HasOne(x => x.Exercise).WithMany(x => x.Questions).HasForeignKey(x => x.ExerciseId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ExerciseAnswer>(e =>
        {
            e.ToTable("ExerciseAnswers");
            e.Property(x => x.Text).IsRequired().HasMaxLength(2000);
            e.HasOne(x => x.ExerciseQuestion).WithMany(q => q.Answers).HasForeignKey(x => x.ExerciseQuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WordProgress>(e =>
        {
            e.ToTable("WordProgress");
            e.HasOne(x => x.VocabularyEntry).WithOne(v => v.Progress).HasForeignKey<WordProgress>(x => x.VocabularyEntryId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.VocabularyEntryId).IsUnique();
            e.HasIndex(x => x.NextReview);
        });

        b.Entity<GrammarProgress>(e =>
        {
            e.ToTable("GrammarProgress");
            e.HasOne(x => x.GrammarTopic).WithOne(v => v.Progress).HasForeignKey<GrammarProgress>(x => x.GrammarTopicId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.GrammarTopicId).IsUnique();
            e.HasIndex(x => x.NextReview);
        });

        b.Entity<PronounProgress>(e =>
        {
            e.ToTable("PronounProgress");
            e.HasOne(x => x.Pronoun).WithOne(v => v.Progress).HasForeignKey<PronounProgress>(x => x.PronounId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.PronounId).IsUnique();
            e.HasIndex(x => x.NextReview);
        });

        b.Entity<SentenceStructureProgress>(e =>
        {
            e.ToTable("SentenceStructureProgress");
            e.HasOne(x => x.SentenceStructure).WithOne(v => v.Progress).HasForeignKey<SentenceStructureProgress>(x => x.SentenceStructureId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.SentenceStructureId).IsUnique();
            e.HasIndex(x => x.NextReview);
        });

        b.Entity<ReviewSchedule>(e =>
        {
            e.ToTable("ReviewSchedules");
            e.Property(x => x.Source).IsRequired().HasMaxLength(20);
            e.HasOne(x => x.Language).WithMany().HasForeignKey(x => x.LanguageId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.LanguageId, x.ReviewedAt });
        });

        b.Entity<UserSetting>(e =>
        {
            e.ToTable("UserSettings");
            e.Property(x => x.Theme).IsRequired().HasMaxLength(20);
            e.HasOne(x => x.ActiveLanguage).WithMany().HasForeignKey(x => x.ActiveLanguageId).OnDelete(DeleteBehavior.SetNull);
            e.HasData(new UserSetting { Id = 1, Theme = "light", DailyReviewLimit = 30, SpeechRate = 1.0, ShowTooltips = true });
        });

        // Всички дати се записват в UTC и се четат с Kind=Utc, за да се сериализират с „Z“ и да се показват правилно в браузъра.
        var utc = new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        var utcNullable = new ValueConverter<DateTime?, DateTime?>(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        foreach (var entityType in b.Model.GetEntityTypes())
        foreach (var property in entityType.GetProperties())
        {
            if (property.ClrType == typeof(DateTime)) property.SetValueConverter(utc);
            else if (property.ClrType == typeof(DateTime?)) property.SetValueConverter(utcNullable);
        }
    }

    private static Language SeedLanguage(int id, string name, string native, string code) => new()
    {
        Id = id,
        Name = name,
        NativeName = native,
        Code = code,
        Level = CefrLevel.A1,
        TranslationLanguage = TranslationLanguage.Bulgarian,
        SortOrder = id,
        CreatedAt = SeedDate
    };

    /// <summary>Структурни категории (не са учебно съдържание). Потребителят може да ги редактира и допълва.</summary>
    private static GrammarCategory[] SeedGrammarCategories()
    {
        var list = new List<GrammarCategory>();
        void Root(int id, string name, int order) => list.Add(new GrammarCategory { Id = id, Name = name, SortOrder = order });
        void Child(int id, int parent, string name, int order) => list.Add(new GrammarCategory { Id = id, ParentId = parent, Name = name, SortOrder = order });

        Root(1, "Съществителни имена", 1);
        Child(11, 1, "Род", 1); Child(12, 1, "Число", 2); Child(13, 1, "Определителен член", 3);
        Child(14, 1, "Неопределителен член", 4); Child(15, 1, "Падежи", 5);

        Root(2, "Прилагателни имена", 2);
        Child(21, 2, "Съгласуване", 1); Child(22, 2, "Степени за сравнение", 2); Child(23, 2, "Позиция в изречението", 3);

        Root(3, "Глаголи", 3);
        Child(31, 3, "Инфинитив", 1); Child(32, 3, "Спрежение", 2); Child(33, 3, "Лични форми", 3);
        Child(34, 3, "Времена", 4); Child(35, 3, "Неправилни глаголи", 5); Child(36, 3, "Повелително наклонение", 6);
        Child(37, 3, "Условно наклонение", 7); Child(38, 3, "Възвратни глаголи", 8);

        Root(4, "Други граматически теми", 4);
        Child(41, 4, "Наречия", 1); Child(42, 4, "Предлози", 2); Child(43, 4, "Съюзи", 3);
        Child(44, 4, "Членуване", 4); Child(45, 4, "Отрицание", 5); Child(46, 4, "Въпросителни конструкции", 6);
        return list.ToArray();
    }
}
