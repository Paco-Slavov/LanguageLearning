using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Domain.Enums;

namespace Polyglot.Application.Services;

public interface ILanguageService
{
    Task<List<LanguageDto>> GetAllAsync(CancellationToken ct = default);
    Task<LanguageDto> GetAsync(int id, CancellationToken ct = default);
    Task<LanguageDto> CreateAsync(LanguageDto dto, CancellationToken ct = default);
    Task<LanguageDto> UpdateAsync(int id, LanguageDto dto, CancellationToken ct = default);
    Task<LanguageStatsDto> GetStatsAsync(int id, CancellationToken ct = default);
    /// <summary>Без force изтриването на език със съдържание се блокира (ConflictException).</summary>
    Task DeleteAsync(int id, bool force, CancellationToken ct = default);
    Task<LanguageDto> ActivateAsync(int id, CancellationToken ct = default);
}

public interface IAlphabetService
{
    Task<List<AlphabetDto>> GetAlphabetsAsync(int languageId, CancellationToken ct = default);
    Task<AlphabetDto> CreateAlphabetAsync(AlphabetDto dto, CancellationToken ct = default);
    Task<AlphabetDto> UpdateAlphabetAsync(int id, AlphabetDto dto, CancellationToken ct = default);
    Task DeleteAlphabetAsync(int id, bool force, CancellationToken ct = default);
    Task<List<AlphabetLetterDto>> GetLettersAsync(int alphabetId, CancellationToken ct = default);
    Task<AlphabetLetterDto> CreateLetterAsync(int alphabetId, AlphabetLetterDto dto, CancellationToken ct = default);
    Task<AlphabetLetterDto> UpdateLetterAsync(int letterId, AlphabetLetterDto dto, CancellationToken ct = default);
    Task DeleteLetterAsync(int letterId, CancellationToken ct = default);
    Task ReorderLettersAsync(int alphabetId, IReadOnlyList<int> orderedIds, CancellationToken ct = default);
    Task<ImportResultDto> ImportLettersAsync(int alphabetId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default);
    string LettersTemplateCsv();
}

public interface IVocabularyService
{
    Task<PagedResult<VocabularyEntryDto>> QueryAsync(VocabularyQuery query, CancellationToken ct = default);
    Task<VocabularyEntryDto> GetAsync(int id, CancellationToken ct = default);
    Task<VocabularyEntryDto> CreateAsync(VocabularyEntryDto dto, CancellationToken ct = default);
    Task<VocabularyEntryDto> UpdateAsync(int id, VocabularyEntryDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<VocabularyEntryDto> SetFlagsAsync(int id, VocabularyFlagsDto flags, CancellationToken ct = default);
    Task<List<LookupEntryDto>> LookupAsync(int languageId, CancellationToken ct = default);

    Task<List<WordCategoryDto>> GetCategoriesAsync(int languageId, CancellationToken ct = default);
    Task<WordCategoryDto> CreateCategoryAsync(WordCategoryDto dto, CancellationToken ct = default);
    Task<WordCategoryDto> UpdateCategoryAsync(int id, WordCategoryDto dto, CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);

    Task<string> ExportCsvAsync(int languageId, CancellationToken ct = default);
    string TemplateCsv();
    Task<ImportResultDto> ImportCsvAsync(int languageId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default);
}

public interface IGrammarService
{
    Task<List<GrammarCategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<GrammarCategoryDto> CreateCategoryAsync(GrammarCategoryDto dto, CancellationToken ct = default);
    Task<GrammarCategoryDto> UpdateCategoryAsync(int id, GrammarCategoryDto dto, CancellationToken ct = default);
    Task DeleteCategoryAsync(int id, CancellationToken ct = default);

    Task<List<GrammarTopicDto>> QueryTopicsAsync(GrammarQuery query, CancellationToken ct = default);
    Task<GrammarTopicDto> GetTopicAsync(int id, CancellationToken ct = default);
    Task<GrammarTopicDto> CreateTopicAsync(GrammarTopicDto dto, CancellationToken ct = default);
    Task<GrammarTopicDto> UpdateTopicAsync(int id, GrammarTopicDto dto, CancellationToken ct = default);
    Task DeleteTopicAsync(int id, CancellationToken ct = default);
}

public interface IPronounService
{
    Task<List<PronounDto>> QueryAsync(int languageId, PronounCategory? category, CancellationToken ct = default);
    Task<PronounDto> GetAsync(int id, CancellationToken ct = default);
    Task<PronounDto> CreateAsync(PronounDto dto, CancellationToken ct = default);
    Task<PronounDto> UpdateAsync(int id, PronounDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<List<PronounTableDto>> GetTablesAsync(int languageId, CancellationToken ct = default);
    Task<ImportResultDto> ImportCsvAsync(int languageId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default);
    string TemplateCsv();
}

public interface ISentenceStructureService
{
    Task<List<SentenceStructureDto>> QueryAsync(SentenceStructureQuery query, CancellationToken ct = default);
    Task<SentenceStructureDto> GetAsync(int id, CancellationToken ct = default);
    Task<SentenceStructureDto> CreateAsync(SentenceStructureDto dto, CancellationToken ct = default);
    Task<SentenceStructureDto> UpdateAsync(int id, SentenceStructureDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IExerciseService
{
    Task<List<ExerciseAvailabilityDto>> GetAvailabilityAsync(int languageId, int? categoryId, CefrLevel? level, ExerciseMode mode, CancellationToken ct = default);
    Task<ExerciseSessionDto> GenerateAsync(GenerateExerciseRequest request, CancellationToken ct = default);
    Task<AnswerResultDto> SubmitAnswerAsync(int exerciseId, SubmitAnswerRequest request, CancellationToken ct = default);
    Task<ExerciseResultDto> CompleteAsync(int exerciseId, CancellationToken ct = default);
    Task<List<ExerciseHistoryDto>> GetHistoryAsync(int? languageId, int take, CancellationToken ct = default);
}

public interface IReviewService
{
    Task<ReviewTodayDto> GetTodayAsync(int languageId, CancellationToken ct = default);
    Task<RateResultDto> RateAsync(RateRequest request, CancellationToken ct = default);
    Task<ReviewWordPromptDto> GetWordPromptAsync(int wordId, CancellationToken ct = default);
    Task<CheckWordResultDto> CheckWordAsync(CheckWordRequest request, CancellationToken ct = default);
}

public interface IProgressService
{
    Task<ProgressOverviewDto> GetOverviewAsync(int? languageId, CancellationToken ct = default);
    Task<List<LanguageProgressDto>> GetByLanguageAsync(CancellationToken ct = default);
    Task<List<HardWordDto>> GetHardestWordsAsync(int? languageId, int take, CancellationToken ct = default);
    Task<List<DailyActivityDto>> GetDailyActivityAsync(int? languageId, int days, CancellationToken ct = default);
}

public interface ISettingsService
{
    Task<SettingsDto> GetAsync(CancellationToken ct = default);
    Task<SettingsDto> UpdateAsync(SettingsDto dto, CancellationToken ct = default);
}
