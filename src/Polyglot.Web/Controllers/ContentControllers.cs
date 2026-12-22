using System.Text;
using Microsoft.AspNetCore.Mvc;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Enums;

namespace Polyglot.Web.Controllers;

internal static class CsvHttp
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static FileContentResult Download(ControllerBase c, string csv, string fileName)
    {
        var enc = new UTF8Encoding(true); // BOM, за да се отваря правилно в Excel
        return c.File(enc.GetPreamble().Concat(enc.GetBytes(csv)).ToArray(), "text/csv; charset=utf-8", fileName);
    }

    public static Stream Open(IFormFile? file)
    {
        if (file == null || file.Length == 0) throw new ValidationFailedException("file", "Изберете непразен CSV файл.");
        if (file.Length > MaxBytes) throw new ValidationFailedException("file", "Файлът е твърде голям (максимум 5 MB).");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".csv" && ext != ".txt") throw new ValidationFailedException("file", "Поддържат се само .csv файлове.");
        return file.OpenReadStream();
    }
}

[ApiController]
[Route("api/[controller]")]
public class LanguagesController : ControllerBase
{
    private readonly ILanguageService _service;
    public LanguagesController(ILanguageService service) => _service = service;

    [HttpGet] public async Task<ActionResult<List<LanguageDto>>> GetAll(CancellationToken ct) => await _service.GetAllAsync(ct);

    [HttpGet("{id:int}")] public async Task<ActionResult<LanguageDto>> Get(int id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<LanguageDto>> Create(LanguageDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")] public async Task<ActionResult<LanguageDto>> Update(int id, LanguageDto dto, CancellationToken ct) => await _service.UpdateAsync(id, dto, ct);

    [HttpGet("{id:int}/stats")] public async Task<ActionResult<LanguageStatsDto>> Stats(int id, CancellationToken ct) => await _service.GetStatsAsync(id, ct);

    [HttpPost("{id:int}/activate")] public async Task<ActionResult<LanguageDto>> Activate(int id, CancellationToken ct) => await _service.ActivateAsync(id, ct);

    /// <summary>Език със съдържание се изтрива само с ?force=true (изрично потвърждение).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] bool force, CancellationToken ct)
    {
        await _service.DeleteAsync(id, force, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
public class AlphabetsController : ControllerBase
{
    private readonly IAlphabetService _service;
    public AlphabetsController(IAlphabetService service) => _service = service;

    [HttpGet] public async Task<ActionResult<List<AlphabetDto>>> GetAlphabets([FromQuery] int languageId, CancellationToken ct) => await _service.GetAlphabetsAsync(languageId, ct);

    [HttpPost] public async Task<ActionResult<AlphabetDto>> Create(AlphabetDto dto, CancellationToken ct) => await _service.CreateAlphabetAsync(dto, ct);

    [HttpPut("{id:int}")] public async Task<ActionResult<AlphabetDto>> Update(int id, AlphabetDto dto, CancellationToken ct) => await _service.UpdateAlphabetAsync(id, dto, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] bool force, CancellationToken ct)
    {
        await _service.DeleteAlphabetAsync(id, force, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/letters")] public async Task<ActionResult<List<AlphabetLetterDto>>> Letters(int id, CancellationToken ct) => await _service.GetLettersAsync(id, ct);

    [HttpPost("{id:int}/letters")] public async Task<ActionResult<AlphabetLetterDto>> CreateLetter(int id, AlphabetLetterDto dto, CancellationToken ct) => await _service.CreateLetterAsync(id, dto, ct);

    [HttpPut("letters/{letterId:int}")] public async Task<ActionResult<AlphabetLetterDto>> UpdateLetter(int letterId, AlphabetLetterDto dto, CancellationToken ct) => await _service.UpdateLetterAsync(letterId, dto, ct);

    [HttpDelete("letters/{letterId:int}")]
    public async Task<IActionResult> DeleteLetter(int letterId, CancellationToken ct)
    {
        await _service.DeleteLetterAsync(letterId, ct);
        return NoContent();
    }

    [HttpPut("{id:int}/letters/order")]
    public async Task<IActionResult> Reorder(int id, [FromBody] List<int> orderedIds, CancellationToken ct)
    {
        await _service.ReorderLettersAsync(id, orderedIds, ct);
        return NoContent();
    }

    [HttpGet("letters/template")] public IActionResult Template() => CsvHttp.Download(this, _service.LettersTemplateCsv(), "alphabet-letters-template.csv");

    [HttpPost("{id:int}/letters/import")]
    public async Task<ActionResult<ImportResultDto>> Import(int id, IFormFile file, [FromQuery] bool dryRun, [FromQuery] bool skipInvalid, CancellationToken ct)
    {
        await using var stream = CsvHttp.Open(file);
        return await _service.ImportLettersAsync(id, stream, dryRun, skipInvalid, ct);
    }
}

[ApiController]
[Route("api/[controller]")]
public class VocabularyController : ControllerBase
{
    private readonly IVocabularyService _service;
    public VocabularyController(IVocabularyService service) => _service = service;

    [HttpGet] public async Task<ActionResult<PagedResult<VocabularyEntryDto>>> Query([FromQuery] VocabularyQuery query, CancellationToken ct) => await _service.QueryAsync(query, ct);

    [HttpGet("{id:int}")] public async Task<ActionResult<VocabularyEntryDto>> Get(int id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<VocabularyEntryDto>> Create(VocabularyEntryDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")] public async Task<ActionResult<VocabularyEntryDto>> Update(int id, VocabularyEntryDto dto, CancellationToken ct) => await _service.UpdateAsync(id, dto, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/flags")] public async Task<ActionResult<VocabularyEntryDto>> Flags(int id, VocabularyFlagsDto flags, CancellationToken ct) => await _service.SetFlagsAsync(id, flags, ct);

    /// <summary>Лек списък дума → превод за Tooltip.</summary>
    [HttpGet("lookup")] public async Task<ActionResult<List<LookupEntryDto>>> Lookup([FromQuery] int languageId, CancellationToken ct) => await _service.LookupAsync(languageId, ct);

    [HttpGet("categories")] public async Task<ActionResult<List<WordCategoryDto>>> Categories([FromQuery] int languageId, CancellationToken ct) => await _service.GetCategoriesAsync(languageId, ct);

    [HttpPost("categories")] public async Task<ActionResult<WordCategoryDto>> CreateCategory(WordCategoryDto dto, CancellationToken ct) => await _service.CreateCategoryAsync(dto, ct);

    [HttpPut("categories/{id:int}")] public async Task<ActionResult<WordCategoryDto>> UpdateCategory(int id, WordCategoryDto dto, CancellationToken ct) => await _service.UpdateCategoryAsync(id, dto, ct);

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        await _service.DeleteCategoryAsync(id, ct);
        return NoContent();
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] int languageId, CancellationToken ct) =>
        CsvHttp.Download(this, await _service.ExportCsvAsync(languageId, ct), $"vocabulary-{languageId}.csv");

    [HttpGet("template")] public IActionResult Template() => CsvHttp.Download(this, _service.TemplateCsv(), "vocabulary-template.csv");

    /// <summary>dryRun=true само валидира и връща грешките; без грешки (или със skipInvalid=true) записва валидните редове.</summary>
    [HttpPost("import")]
    public async Task<ActionResult<ImportResultDto>> Import([FromQuery] int languageId, IFormFile file, [FromQuery] bool dryRun, [FromQuery] bool skipInvalid, CancellationToken ct)
    {
        await using var stream = CsvHttp.Open(file);
        return await _service.ImportCsvAsync(languageId, stream, dryRun, skipInvalid, ct);
    }
}

[ApiController]
[Route("api/[controller]")]
public class GrammarController : ControllerBase
{
    private readonly IGrammarService _service;
    public GrammarController(IGrammarService service) => _service = service;

    [HttpGet("categories")] public async Task<ActionResult<List<GrammarCategoryDto>>> Categories(CancellationToken ct) => await _service.GetCategoriesAsync(ct);

    [HttpPost("categories")] public async Task<ActionResult<GrammarCategoryDto>> CreateCategory(GrammarCategoryDto dto, CancellationToken ct) => await _service.CreateCategoryAsync(dto, ct);

    [HttpPut("categories/{id:int}")] public async Task<ActionResult<GrammarCategoryDto>> UpdateCategory(int id, GrammarCategoryDto dto, CancellationToken ct) => await _service.UpdateCategoryAsync(id, dto, ct);

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        await _service.DeleteCategoryAsync(id, ct);
        return NoContent();
    }

    [HttpGet("topics")] public async Task<ActionResult<List<GrammarTopicDto>>> Topics([FromQuery] GrammarQuery query, CancellationToken ct) => await _service.QueryTopicsAsync(query, ct);

    [HttpGet("topics/{id:int}")] public async Task<ActionResult<GrammarTopicDto>> GetTopic(int id, CancellationToken ct) => await _service.GetTopicAsync(id, ct);

    [HttpPost("topics")]
    public async Task<ActionResult<GrammarTopicDto>> CreateTopic(GrammarTopicDto dto, CancellationToken ct)
    {
        var created = await _service.CreateTopicAsync(dto, ct);
        return CreatedAtAction(nameof(GetTopic), new { id = created.Id }, created);
    }

    [HttpPut("topics/{id:int}")] public async Task<ActionResult<GrammarTopicDto>> UpdateTopic(int id, GrammarTopicDto dto, CancellationToken ct) => await _service.UpdateTopicAsync(id, dto, ct);

    [HttpDelete("topics/{id:int}")]
    public async Task<IActionResult> DeleteTopic(int id, CancellationToken ct)
    {
        await _service.DeleteTopicAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
public class PronounsController : ControllerBase
{
    private readonly IPronounService _service;
    public PronounsController(IPronounService service) => _service = service;

    [HttpGet] public async Task<ActionResult<List<PronounDto>>> Query([FromQuery] int languageId, [FromQuery] PronounCategory? category, CancellationToken ct) => await _service.QueryAsync(languageId, category, ct);

    [HttpGet("{id:int}")] public async Task<ActionResult<PronounDto>> Get(int id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<PronounDto>> Create(PronounDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")] public async Task<ActionResult<PronounDto>> Update(int id, PronounDto dto, CancellationToken ct) => await _service.UpdateAsync(id, dto, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Таблици с всички форми на местоименията, групирани по категория.</summary>
    [HttpGet("tables")] public async Task<ActionResult<List<PronounTableDto>>> Tables([FromQuery] int languageId, CancellationToken ct) => await _service.GetTablesAsync(languageId, ct);

    [HttpGet("categories")]
    public ActionResult<IEnumerable<object>> Categories() =>
        Ok(PronounLabels.Labels.Select(kv => new { value = kv.Key.ToString(), label = kv.Value }));

    [HttpGet("template")] public IActionResult Template() => CsvHttp.Download(this, _service.TemplateCsv(), "pronouns-template.csv");

    [HttpPost("import")]
    public async Task<ActionResult<ImportResultDto>> Import([FromQuery] int languageId, IFormFile file, [FromQuery] bool dryRun, [FromQuery] bool skipInvalid, CancellationToken ct)
    {
        await using var stream = CsvHttp.Open(file);
        return await _service.ImportCsvAsync(languageId, stream, dryRun, skipInvalid, ct);
    }
}

[ApiController]
[Route("api/[controller]")]
public class SentenceStructuresController : ControllerBase
{
    private readonly ISentenceStructureService _service;
    public SentenceStructuresController(ISentenceStructureService service) => _service = service;

    [HttpGet] public async Task<ActionResult<List<SentenceStructureDto>>> Query([FromQuery] SentenceStructureQuery query, CancellationToken ct) => await _service.QueryAsync(query, ct);

    [HttpGet("{id:int}")] public async Task<ActionResult<SentenceStructureDto>> Get(int id, CancellationToken ct) => await _service.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<SentenceStructureDto>> Create(SentenceStructureDto dto, CancellationToken ct)
    {
        var created = await _service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")] public async Task<ActionResult<SentenceStructureDto>> Update(int id, SentenceStructureDto dto, CancellationToken ct) => await _service.UpdateAsync(id, dto, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
