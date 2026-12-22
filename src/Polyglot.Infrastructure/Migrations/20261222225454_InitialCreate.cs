using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 

namespace Polyglot.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GrammarCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ParentId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrammarCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrammarCategories_GrammarCategories_ParentId",
                        column: x => x.ParentId,
                        principalTable: "GrammarCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Languages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NativeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    TranslationLanguage = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Languages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Alphabets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alphabets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alphabets_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Exercises",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Mode = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    Level = table.Column<int>(type: "int", nullable: true),
                    RequestedCount = table.Column<int>(type: "int", nullable: false),
                    TotalQuestions = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exercises", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Exercises_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GrammarTopics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    Theory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Rules = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Formula = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrammarTopics", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrammarTopics_GrammarCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "GrammarCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GrammarTopics_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pronouns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Form = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TranslationBg = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TranslationEn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    GrammaticalCategory = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Person = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Case = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExampleSentence = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ExampleTranslation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pronouns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pronouns_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    ItemType = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    WasCorrect = table.Column<bool>(type: "bit", nullable: false),
                    IntervalBeforeDays = table.Column<double>(type: "float", nullable: false),
                    IntervalAfterDays = table.Column<double>(type: "float", nullable: false),
                    NextReview = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReviewSchedules_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SentenceStructures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    SentenceType = table.Column<int>(type: "int", nullable: false),
                    Theory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Formula = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SentenceStructures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SentenceStructures_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Theme = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DailyReviewLimit = table.Column<int>(type: "int", nullable: false),
                    SpeechRate = table.Column<double>(type: "float", nullable: false),
                    ShowTooltips = table.Column<bool>(type: "bit", nullable: false),
                    ActiveLanguageId = table.Column<int>(type: "int", nullable: true),
                    VoicePreferencesJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSettings_Languages_ActiveLanguageId",
                        column: x => x.ActiveLanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "WordCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordCategories_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AlphabetLetters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlphabetId = table.Column<int>(type: "int", nullable: false),
                    Upper = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Lower = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Pronunciation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Transcription = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ExampleWord = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ExampleTranslation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlphabetLetters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlphabetLetters_Alphabets_AlphabetId",
                        column: x => x.AlphabetId,
                        principalTable: "Alphabets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExerciseQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExerciseId = table.Column<int>(type: "int", nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Hint = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SourceType = table.Column<int>(type: "int", nullable: false),
                    SourceId = table.Column<int>(type: "int", nullable: true),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UserAnswer = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: true),
                    AnsweredAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExerciseQuestions_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GrammarExamples",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrammarTopicId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TranslationBg = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TranslationEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrammarExamples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrammarExamples_GrammarTopics_GrammarTopicId",
                        column: x => x.GrammarTopicId,
                        principalTable: "GrammarTopics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GrammarProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GrammarTopicId = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    WrongCount = table.Column<int>(type: "int", nullable: false),
                    LastPracticed = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextReview = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntervalDays = table.Column<double>(type: "float", nullable: false),
                    EaseFactor = table.Column<double>(type: "float", nullable: false),
                    Repetitions = table.Column<int>(type: "int", nullable: false),
                    Mastery = table.Column<int>(type: "int", nullable: false),
                    DifficultyScore = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GrammarProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GrammarProgress_GrammarTopics_GrammarTopicId",
                        column: x => x.GrammarTopicId,
                        principalTable: "GrammarTopics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PronounForms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PronounId = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Form = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronounForms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronounForms_Pronouns_PronounId",
                        column: x => x.PronounId,
                        principalTable: "Pronouns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PronounProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PronounId = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    WrongCount = table.Column<int>(type: "int", nullable: false),
                    LastPracticed = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextReview = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntervalDays = table.Column<double>(type: "float", nullable: false),
                    EaseFactor = table.Column<double>(type: "float", nullable: false),
                    Repetitions = table.Column<int>(type: "int", nullable: false),
                    Mastery = table.Column<int>(type: "int", nullable: false),
                    DifficultyScore = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronounProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronounProgress_Pronouns_PronounId",
                        column: x => x.PronounId,
                        principalTable: "Pronouns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SentenceExamples",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SentenceStructureId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TranslationBg = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Segments = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SentenceExamples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SentenceExamples_SentenceStructures_SentenceStructureId",
                        column: x => x.SentenceStructureId,
                        principalTable: "SentenceStructures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SentenceStructureProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SentenceStructureId = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    WrongCount = table.Column<int>(type: "int", nullable: false),
                    LastPracticed = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextReview = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntervalDays = table.Column<double>(type: "float", nullable: false),
                    EaseFactor = table.Column<double>(type: "float", nullable: false),
                    Repetitions = table.Column<int>(type: "int", nullable: false),
                    Mastery = table.Column<int>(type: "int", nullable: false),
                    DifficultyScore = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SentenceStructureProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SentenceStructureProgress_SentenceStructures_SentenceStructureId",
                        column: x => x.SentenceStructureId,
                        principalTable: "SentenceStructures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LanguageId = table.Column<int>(type: "int", nullable: false),
                    Word = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TranslationBg = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TranslationEn = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Pronunciation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Ipa = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PartOfSpeech = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    Level = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    IsFavorite = table.Column<bool>(type: "bit", nullable: false),
                    IsLearned = table.Column<bool>(type: "bit", nullable: false),
                    IsDifficult = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyEntries_Languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "Languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyEntries_WordCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "WordCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ExerciseAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExerciseQuestionId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExerciseAnswers_ExerciseQuestions_ExerciseQuestionId",
                        column: x => x.ExerciseQuestionId,
                        principalTable: "ExerciseQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExampleSentences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VocabularyEntryId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TranslationBg = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TranslationEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExampleSentences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExampleSentences_VocabularyEntries_VocabularyEntryId",
                        column: x => x.VocabularyEntryId,
                        principalTable: "VocabularyEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WordProgress",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VocabularyEntryId = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    WrongCount = table.Column<int>(type: "int", nullable: false),
                    LastPracticed = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextReview = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntervalDays = table.Column<double>(type: "float", nullable: false),
                    EaseFactor = table.Column<double>(type: "float", nullable: false),
                    Repetitions = table.Column<int>(type: "int", nullable: false),
                    Mastery = table.Column<int>(type: "int", nullable: false),
                    DifficultyScore = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WordProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WordProgress_VocabularyEntries_VocabularyEntryId",
                        column: x => x.VocabularyEntryId,
                        principalTable: "VocabularyEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "GrammarCategories",
                columns: new[] { "Id", "Name", "ParentId", "SortOrder" },
                values: new object[,]
                {
                    { 1, "Съществителни имена", null, 1 },
                    { 2, "Прилагателни имена", null, 2 },
                    { 3, "Глаголи", null, 3 },
                    { 4, "Други граматически теми", null, 4 }
                });

            migrationBuilder.InsertData(
                table: "Languages",
                columns: new[] { "Id", "Code", "CreatedAt", "Level", "Name", "NativeName", "SortOrder", "TranslationLanguage" },
                values: new object[,]
                {
                    { 1, "en-US", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Английски", "English", 1, 0 },
                    { 2, "es-ES", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Испански", "Español", 2, 0 },
                    { 3, "de-DE", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Немски", "Deutsch", 3, 0 },
                    { 4, "fr-FR", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Френски", "Français", 4, 0 },
                    { 5, "it-IT", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Италиански", "Italiano", 5, 0 },
                    { 6, "ru-RU", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), 1, "Руски", "Русский", 6, 0 }
                });

            migrationBuilder.InsertData(
                table: "UserSettings",
                columns: new[] { "Id", "ActiveLanguageId", "DailyReviewLimit", "ShowTooltips", "SpeechRate", "Theme", "VoicePreferencesJson" },
                values: new object[] { 1, null, 30, true, 1.0, "light", null });

            migrationBuilder.InsertData(
                table: "GrammarCategories",
                columns: new[] { "Id", "Name", "ParentId", "SortOrder" },
                values: new object[,]
                {
                    { 11, "Род", 1, 1 },
                    { 12, "Число", 1, 2 },
                    { 13, "Определителен член", 1, 3 },
                    { 14, "Неопределителен член", 1, 4 },
                    { 15, "Падежи", 1, 5 },
                    { 21, "Съгласуване", 2, 1 },
                    { 22, "Степени за сравнение", 2, 2 },
                    { 23, "Позиция в изречението", 2, 3 },
                    { 31, "Инфинитив", 3, 1 },
                    { 32, "Спрежение", 3, 2 },
                    { 33, "Лични форми", 3, 3 },
                    { 34, "Времена", 3, 4 },
                    { 35, "Неправилни глаголи", 3, 5 },
                    { 36, "Повелително наклонение", 3, 6 },
                    { 37, "Условно наклонение", 3, 7 },
                    { 38, "Възвратни глаголи", 3, 8 },
                    { 41, "Наречия", 4, 1 },
                    { 42, "Предлози", 4, 2 },
                    { 43, "Съюзи", 4, 3 },
                    { 44, "Членуване", 4, 4 },
                    { 45, "Отрицание", 4, 5 },
                    { 46, "Въпросителни конструкции", 4, 6 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlphabetLetters_AlphabetId_SortOrder",
                table: "AlphabetLetters",
                columns: new[] { "AlphabetId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Alphabets_LanguageId_Name",
                table: "Alphabets",
                columns: new[] { "LanguageId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExampleSentences_VocabularyEntryId",
                table: "ExampleSentences",
                column: "VocabularyEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseAnswers_ExerciseQuestionId",
                table: "ExerciseAnswers",
                column: "ExerciseQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseQuestions_ExerciseId",
                table: "ExerciseQuestions",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_LanguageId_CompletedAt",
                table: "Exercises",
                columns: new[] { "LanguageId", "CompletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GrammarCategories_ParentId",
                table: "GrammarCategories",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_GrammarExamples_GrammarTopicId",
                table: "GrammarExamples",
                column: "GrammarTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_GrammarProgress_GrammarTopicId",
                table: "GrammarProgress",
                column: "GrammarTopicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GrammarProgress_NextReview",
                table: "GrammarProgress",
                column: "NextReview");

            migrationBuilder.CreateIndex(
                name: "IX_GrammarTopics_CategoryId",
                table: "GrammarTopics",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_GrammarTopics_LanguageId_CategoryId",
                table: "GrammarTopics",
                columns: new[] { "LanguageId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_Languages_Name",
                table: "Languages",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronounForms_PronounId",
                table: "PronounForms",
                column: "PronounId");

            migrationBuilder.CreateIndex(
                name: "IX_PronounProgress_NextReview",
                table: "PronounProgress",
                column: "NextReview");

            migrationBuilder.CreateIndex(
                name: "IX_PronounProgress_PronounId",
                table: "PronounProgress",
                column: "PronounId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pronouns_LanguageId_Category",
                table: "Pronouns",
                columns: new[] { "LanguageId", "Category" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewSchedules_LanguageId_ReviewedAt",
                table: "ReviewSchedules",
                columns: new[] { "LanguageId", "ReviewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SentenceExamples_SentenceStructureId",
                table: "SentenceExamples",
                column: "SentenceStructureId");

            migrationBuilder.CreateIndex(
                name: "IX_SentenceStructureProgress_NextReview",
                table: "SentenceStructureProgress",
                column: "NextReview");

            migrationBuilder.CreateIndex(
                name: "IX_SentenceStructureProgress_SentenceStructureId",
                table: "SentenceStructureProgress",
                column: "SentenceStructureId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SentenceStructures_LanguageId",
                table: "SentenceStructures",
                column: "LanguageId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSettings_ActiveLanguageId",
                table: "UserSettings",
                column: "ActiveLanguageId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyEntries_CategoryId",
                table: "VocabularyEntries",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyEntries_LanguageId_IsFavorite",
                table: "VocabularyEntries",
                columns: new[] { "LanguageId", "IsFavorite" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyEntries_LanguageId_Word",
                table: "VocabularyEntries",
                columns: new[] { "LanguageId", "Word" });

            migrationBuilder.CreateIndex(
                name: "IX_WordCategories_LanguageId_Name",
                table: "WordCategories",
                columns: new[] { "LanguageId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WordProgress_NextReview",
                table: "WordProgress",
                column: "NextReview");

            migrationBuilder.CreateIndex(
                name: "IX_WordProgress_VocabularyEntryId",
                table: "WordProgress",
                column: "VocabularyEntryId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlphabetLetters");

            migrationBuilder.DropTable(
                name: "ExampleSentences");

            migrationBuilder.DropTable(
                name: "ExerciseAnswers");

            migrationBuilder.DropTable(
                name: "GrammarExamples");

            migrationBuilder.DropTable(
                name: "GrammarProgress");

            migrationBuilder.DropTable(
                name: "PronounForms");

            migrationBuilder.DropTable(
                name: "PronounProgress");

            migrationBuilder.DropTable(
                name: "ReviewSchedules");

            migrationBuilder.DropTable(
                name: "SentenceExamples");

            migrationBuilder.DropTable(
                name: "SentenceStructureProgress");

            migrationBuilder.DropTable(
                name: "UserSettings");

            migrationBuilder.DropTable(
                name: "WordProgress");

            migrationBuilder.DropTable(
                name: "Alphabets");

            migrationBuilder.DropTable(
                name: "ExerciseQuestions");

            migrationBuilder.DropTable(
                name: "GrammarTopics");

            migrationBuilder.DropTable(
                name: "Pronouns");

            migrationBuilder.DropTable(
                name: "SentenceStructures");

            migrationBuilder.DropTable(
                name: "VocabularyEntries");

            migrationBuilder.DropTable(
                name: "Exercises");

            migrationBuilder.DropTable(
                name: "GrammarCategories");

            migrationBuilder.DropTable(
                name: "WordCategories");

            migrationBuilder.DropTable(
                name: "Languages");
        }
    }
}
