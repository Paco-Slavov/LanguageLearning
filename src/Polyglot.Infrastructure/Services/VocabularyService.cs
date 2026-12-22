using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

public class VocabularyService : IVocabularyService
{
    private static readonly string[] CsvHeaders =
    {
        "Word", "TranslationBg", "TranslationEn", "Pronunciation", "Ipa", "PartOfSpeech", "Category", "Level",
        "ExampleSentence", "ExampleTranslationBg", "ExampleTranslationEn", "Notes", "IsFavorite", "IsLearned", "IsDifficult"
    };
    private const string ExampleSeparator = "||";

    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public VocabularyService(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    // ---------- запитване ----------

    public async Task<PagedResult<VocabularyEntryDto>> QueryAsync(VocabularyQuery query, CancellationToken ct = default)
    {
        var q = _db.VocabularyEntries.AsNoTracking().Where(v => v.LanguageId == query.LanguageId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(v => v.Word.Contains(s) || v.TranslationBg.Contains(s)
                             || (v.TranslationEn != null && v.TranslationEn.Contains(s))
                             || (v.Notes != null && v.Notes.Contains(s)));
        }
        if (query.CategoryId != null) q = q.Where(v => v.CategoryId == query.CategoryId);
        if (!string.IsNullOrWhiteSpace(query.PartOfSpeech)) { var pos = query.PartOfSpeech.Trim(); q = q.Where(v => v.PartOfSpeech == pos); }
        if (query.Level != null) q = q.Where(v => v.Level == query.Level);
        if (query.Favorite != null) q = q.Where(v => v.IsFavorite == query.Favorite);
        if (query.Learned != null) q = q.Where(v => v.IsLearned == query.Learned);
        if (query.Difficult != null) q = q.Where(v => v.IsDifficult == query.Difficult);

        var desc = query.Descending;
        IOrderedQueryable<VocabularyEntry> ordered = (query.SortBy ?? "word").ToLowerInvariant() switch
        {
            "translation" => desc ? q.OrderByDescending(v => v.TranslationBg) : q.OrderBy(v => v.TranslationBg),
            "date" => desc ? q.OrderByDescending(v => v.CreatedAt) : q.OrderBy(v => v.CreatedAt),
            "level" => desc ? q.OrderByDescending(v => v.Level) : q.OrderBy(v => v.Level),
            "category" => desc ? q.OrderByDescending(v => v.Category!.Name) : q.OrderBy(v => v.Category!.Name),
            _ => desc ? q.OrderByDescending(v => v.Word) : q.OrderBy(v => v.Word)
        };

        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 200);
        var total = await q.CountAsync(ct);
        var items = await ordered.ThenBy(v => v.Id)
            .Skip((page - 1) * size).Take(size)
            .Include(v => v.Category).Include(v => v.ExampleSentences).Include(v => v.Progress)
            .ToListAsync(ct);

        return new PagedResult<VocabularyEntryDto>
        {
            Items = items.Select(v => v.ToDto()).ToList(), Total = total, Page = page, PageSize = size
        };
    }

    public async Task<VocabularyEntryDto> GetAsync(int id, CancellationToken ct = default) => (await LoadAsync(id, false, ct)).ToDto();

    private async Task<VocabularyEntry> LoadAsync(int id, bool track, CancellationToken ct)
    {
        IQueryable<VocabularyEntry> q = _db.VocabularyEntries.Include(v => v.Category).Include(v => v.ExampleSentences).Include(v => v.Progress);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException("Думата не е намерена.");
    }

    // ---------- CRUD ----------

    public async Task<VocabularyEntryDto> CreateAsync(VocabularyEntryDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(dto, null, ct);
        var e = new VocabularyEntry { LanguageId = dto.LanguageId, CreatedAt = _clock.UtcNow };
        e.Apply(dto);
        foreach (var ex in dto.Examples.ToEntities()) e.ExampleSentences.Add(ex);
        _db.VocabularyEntries.Add(e);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(e.Id, ct);
    }

    public async Task<VocabularyEntryDto> UpdateAsync(int id, VocabularyEntryDto dto, CancellationToken ct = default)
    {
        var e = await LoadAsync(id, true, ct);
        dto.LanguageId = e.LanguageId; // езикът на думата не се сменя
        await ValidateAsync(dto, id, ct);
        e.Apply(dto);
        _db.ExampleSentences.RemoveRange(e.ExampleSentences.ToList());
        e.ExampleSentences.Clear();
        foreach (var ex in dto.Examples.ToEntities()) e.ExampleSentences.Add(ex);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.VocabularyEntries.FirstOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException("Думата не е намерена.");
        _db.VocabularyEntries.Remove(e); // примерите и прогресът се изтриват каскадно
        await _db.SaveChangesAsync(ct);
    }

    public async Task<VocabularyEntryDto> SetFlagsAsync(int id, VocabularyFlagsDto flags, CancellationToken ct = default)
    {
        var e = await _db.VocabularyEntries.FirstOrDefaultAsync(v => v.Id == id, ct) ?? throw new NotFoundException("Думата не е намерена.");
        if (flags.IsFavorite != null) e.IsFavorite = flags.IsFavorite.Value;
        if (flags.IsLearned != null) e.IsLearned = flags.IsLearned.Value;
        if (flags.IsDifficult != null) e.IsDifficult = flags.IsDifficult.Value;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<List<LookupEntryDto>> LookupAsync(int languageId, CancellationToken ct = default) =>
        await _db.VocabularyEntries.AsNoTracking().Where(v => v.LanguageId == languageId)
            .Select(v => new LookupEntryDto { Word = v.Word, TranslationBg = v.TranslationBg, TranslationEn = v.TranslationEn })
            .ToListAsync(ct);

    private async Task ValidateAsync(VocabularyEntryDto dto, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Word)) throw new ValidationFailedException("word", "Думата е задължителна.");
        if (string.IsNullOrWhiteSpace(dto.TranslationBg)) throw new ValidationFailedException("translationBg", "Преводът на български е задължителен.");
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        if (dto.CategoryId != null && !await _db.WordCategories.AnyAsync(c => c.Id == dto.CategoryId && c.LanguageId == dto.LanguageId, ct))
            throw new ValidationFailedException("categoryId", "Избраната категория не принадлежи към този език.");

        var word = dto.Word.Trim();
        var tr = dto.TranslationBg.Trim();
        if (await _db.VocabularyEntries.AnyAsync(v => v.LanguageId == dto.LanguageId && v.Word == word && v.TranslationBg == tr && v.Id != id, ct))
            throw new ValidationFailedException("word", "Тази дума с този превод вече съществува в речника.");
    }

    // ---------- категории ----------

    public async Task<List<WordCategoryDto>> GetCategoriesAsync(int languageId, CancellationToken ct = default) =>
        await _db.WordCategories.AsNoTracking().Where(c => c.LanguageId == languageId).OrderBy(c => c.Name)
            .Select(c => new WordCategoryDto
            {
                Id = c.Id, LanguageId = c.LanguageId, Name = c.Name,
                WordCount = _db.VocabularyEntries.Count(v => v.CategoryId == c.Id)
            }).ToListAsync(ct);

    public async Task<WordCategoryDto> CreateCategoryAsync(WordCategoryDto dto, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        var name = dto.Name.Trim();
        if (await _db.WordCategories.AnyAsync(c => c.LanguageId == dto.LanguageId && c.Name == name, ct))
            throw new ValidationFailedException("name", "Вече има категория с това име.");
        var e = new WordCategory { LanguageId = dto.LanguageId, Name = name };
        _db.WordCategories.Add(e);
        await _db.SaveChangesAsync(ct);
        return new WordCategoryDto { Id = e.Id, LanguageId = e.LanguageId, Name = e.Name };
    }

    public async Task<WordCategoryDto> UpdateCategoryAsync(int id, WordCategoryDto dto, CancellationToken ct = default)
    {
        var e = await _db.WordCategories.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Категорията не е намерена.");
        var name = dto.Name.Trim();
        if (await _db.WordCategories.AnyAsync(c => c.LanguageId == e.LanguageId && c.Name == name && c.Id != id, ct))
            throw new ValidationFailedException("name", "Вече има категория с това име.");
        e.Name = name;
        await _db.SaveChangesAsync(ct);
        return new WordCategoryDto { Id = e.Id, LanguageId = e.LanguageId, Name = e.Name };
    }

    /// <summary>Изтриването на категория НЕ изтрива думите – те остават без категория.</summary>
    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.WordCategories.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Категорията не е намерена.");
        _db.WordCategories.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- CSV ----------

    public string TemplateCsv() => CsvWriter.Write(new[] { CsvHeaders.Select(h => (string?)h) });

    public async Task<string> ExportCsvAsync(int languageId, CancellationToken ct = default)
    {
        var words = await _db.VocabularyEntries.AsNoTracking().Where(v => v.LanguageId == languageId)
            .Include(v => v.Category).Include(v => v.ExampleSentences).OrderBy(v => v.Word).ToListAsync(ct);

        var rows = new List<IEnumerable<string?>> { CsvHeaders.Select(h => (string?)h) };
        foreach (var v in words)
        {
            var ex = v.ExampleSentences.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToList();
            string Join(Func<ExampleSentence, string?> f) => string.Join($" {ExampleSeparator} ", ex.Select(x => f(x) ?? string.Empty));
            rows.Add(new string?[]
            {
                v.Word, v.TranslationBg, v.TranslationEn, v.Pronunciation, v.Ipa, v.PartOfSpeech, v.Category?.Name,
                v.Level?.ToString(), Join(x => x.Text), Join(x => x.TranslationBg), Join(x => x.TranslationEn), v.Notes,
                v.IsFavorite ? "1" : "0", v.IsLearned ? "1" : "0", v.IsDifficult ? "1" : "0"
            });
        }
        return CsvWriter.Write(rows);
    }

    private sealed class ParsedWord
    {
        public VocabularyEntryDto Dto { get; init; } = new();
        public string? CategoryName { get; init; }
    }

    public async Task<ImportResultDto> ImportCsvAsync(int languageId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == languageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        var table = CsvTable.Parse(await ImportHelpers.ReadAllAsync(csv, ct));
        var result = ImportHelpers.Start(dryRun, table, "Word", "TranslationBg");
        if (result.Errors.Count > 0) return result;

        var existing = (await _db.VocabularyEntries.AsNoTracking().Where(v => v.LanguageId == languageId)
                .Select(v => new { v.Word, v.TranslationBg }).ToListAsync(ct))
            .Select(v => Key(v.Word, v.TranslationBg)).ToHashSet();

        var valid = new List<ParsedWord>();
        foreach (var row in table.Rows)
        {
            string Cell(string h) => table.Get(row, h);
            var word = Cell("Word");
            var bg = Cell("TranslationBg");

            string? error = null;
            if (word.Length == 0) error = "Липсва дума.";
            else if (bg.Length == 0) error = "Липсва превод на български.";
            else if (word.Length > 300) error = "Думата е твърде дълга (максимум 300 знака).";
            else if (bg.Length > 500) error = "Преводът е твърде дълъг (максимум 500 знака).";
            else if (!ImportHelpers.TryParseLevel(Cell("Level"), out _)) error = $"Невалидно ниво „{Cell("Level")}“. Допустими: A1, A2, B1, B2, C1, C2.";
            else if (!existing.Add(Key(word, bg))) error = "Дублирана дума (вече съществува в речника или по-горе във файла).";

            if (error != null)
            {
                result.Errors.Add(new ImportErrorDto { Line = row.Line, Message = error });
                continue;
            }

            ImportHelpers.TryParseLevel(Cell("Level"), out var level);
            var texts = Split(Cell("ExampleSentence"));
            var trBg = Split(Cell("ExampleTranslationBg"));
            var trEn = Split(Cell("ExampleTranslationEn"));
            var dto = new VocabularyEntryDto
            {
                LanguageId = languageId, Word = word, TranslationBg = bg, TranslationEn = Cell("TranslationEn"),
                Pronunciation = Cell("Pronunciation"), Ipa = Cell("Ipa"), PartOfSpeech = Cell("PartOfSpeech"), Level = level,
                Notes = Cell("Notes"), IsFavorite = ImportHelpers.ParseBool(Cell("IsFavorite")),
                IsLearned = ImportHelpers.ParseBool(Cell("IsLearned")), IsDifficult = ImportHelpers.ParseBool(Cell("IsDifficult")),
                Examples = texts.Select((t, i) => new ExampleSentenceDto
                {
                    Text = t,
                    TranslationBg = i < trBg.Count ? trBg[i] : null,
                    TranslationEn = i < trEn.Count ? trEn[i] : null
                }).ToList()
            };
            valid.Add(new ParsedWord { Dto = dto, CategoryName = Cell("Category") });
        }

        result.ValidRows = valid.Count;
        result.Preview = valid.Take(10).Select(v => new Dictionary<string, string>
        {
            ["Word"] = v.Dto.Word, ["TranslationBg"] = v.Dto.TranslationBg, ["PartOfSpeech"] = v.Dto.PartOfSpeech ?? "",
            ["Category"] = v.CategoryName ?? "", ["Level"] = v.Dto.Level?.ToString() ?? ""
        }).ToList();

        if (dryRun || valid.Count == 0 || (result.Errors.Count > 0 && !skipInvalid)) return result;

        var categories = await _db.WordCategories.Where(c => c.LanguageId == languageId).ToListAsync(ct);
        var now = _clock.UtcNow;
        foreach (var p in valid)
        {
            var e = new VocabularyEntry { LanguageId = languageId, CreatedAt = now };
            e.Apply(p.Dto);
            if (!string.IsNullOrWhiteSpace(p.CategoryName))
            {
                var name = p.CategoryName.Trim();
                var cat = categories.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
                if (cat == null)
                {
                    cat = new WordCategory { LanguageId = languageId, Name = name };
                    _db.WordCategories.Add(cat);
                    categories.Add(cat);
                }
                e.Category = cat;
            }
            foreach (var ex in p.Dto.Examples.ToEntities()) e.ExampleSentences.Add(ex);
            _db.VocabularyEntries.Add(e);
        }
        await _db.SaveChangesAsync(ct);
        result.ImportedRows = valid.Count;
        return result;
    }

    private static string Key(string word, string translation) =>
        TextNormalizer.Normalize(word) + "\u0001" + TextNormalizer.Normalize(translation);

    private static List<string> Split(string cell) =>
        string.IsNullOrWhiteSpace(cell)
            ? new List<string>()
            : cell.Split(ExampleSeparator, StringSplitOptions.None).Select(x => x.Trim()).ToList();
}
