using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

public class GrammarService : IGrammarService
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public GrammarService(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    // ---------- категории ----------

    public async Task<List<GrammarCategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        await _db.GrammarCategories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new GrammarCategoryDto { Id = c.Id, Name = c.Name, ParentId = c.ParentId, SortOrder = c.SortOrder })
            .ToListAsync(ct);

    public async Task<GrammarCategoryDto> CreateCategoryAsync(GrammarCategoryDto dto, CancellationToken ct = default)
    {
        await ValidateCategoryAsync(dto, null, ct);
        var e = new GrammarCategory { Name = dto.Name.Trim(), ParentId = dto.ParentId, SortOrder = dto.SortOrder };
        _db.GrammarCategories.Add(e);
        await _db.SaveChangesAsync(ct);
        return new GrammarCategoryDto { Id = e.Id, Name = e.Name, ParentId = e.ParentId, SortOrder = e.SortOrder };
    }

    public async Task<GrammarCategoryDto> UpdateCategoryAsync(int id, GrammarCategoryDto dto, CancellationToken ct = default)
    {
        var e = await _db.GrammarCategories.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Категорията не е намерена.");
        await ValidateCategoryAsync(dto, id, ct);
        e.Name = dto.Name.Trim();
        e.ParentId = dto.ParentId;
        e.SortOrder = dto.SortOrder;
        await _db.SaveChangesAsync(ct);
        return new GrammarCategoryDto { Id = e.Id, Name = e.Name, ParentId = e.ParentId, SortOrder = e.SortOrder };
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.GrammarCategories.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Категорията не е намерена.");
        if (await _db.GrammarCategories.AnyAsync(c => c.ParentId == id, ct))
            throw new ConflictException("Категорията има подкатегории. Първо ги изтрийте или преместете.");
        var topics = await _db.GrammarTopics.CountAsync(t => t.CategoryId == id, ct);
        if (topics > 0)
            throw new ConflictException($"В категорията има {topics} граматически теми. Преместете или изтрийте темите, за да не загубите съдържание.", new { topics });
        _db.GrammarCategories.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidateCategoryAsync(GrammarCategoryDto dto, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) throw new ValidationFailedException("name", "Името е задължително.");
        if (dto.ParentId == null) return;
        if (dto.ParentId == id) throw new ValidationFailedException("parentId", "Категорията не може да е родител на себе си.");
        var all = await _db.GrammarCategories.AsNoTracking().Select(c => new { c.Id, c.ParentId }).ToListAsync(ct);
        if (all.All(c => c.Id != dto.ParentId)) throw new ValidationFailedException("parentId", "Родителската категория не съществува.");
        // защита от цикли
        var cursor = dto.ParentId;
        while (cursor != null)
        {
            if (cursor == id) throw new ValidationFailedException("parentId", "Не може да се създава цикъл в категориите.");
            cursor = all.FirstOrDefault(c => c.Id == cursor)?.ParentId;
        }
    }

    // ---------- теми ----------

    public async Task<List<GrammarTopicDto>> QueryTopicsAsync(GrammarQuery query, CancellationToken ct = default)
    {
        var q = _db.GrammarTopics.AsNoTracking().Where(t => t.LanguageId == query.LanguageId);
        if (query.CategoryId != null)
        {
            var ids = await DescendantIdsAsync(query.CategoryId.Value, ct);
            q = q.Where(t => ids.Contains(t.CategoryId));
        }
        if (query.Level != null) q = q.Where(t => t.Level == query.Level);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(t => t.Title.Contains(s) || (t.Theory != null && t.Theory.Contains(s)) || (t.Rules != null && t.Rules.Contains(s)));
        }
        var list = await q.Include(t => t.Category).Include(t => t.Examples).Include(t => t.Progress)
            .OrderBy(t => t.Level).ThenBy(t => t.Title).ToListAsync(ct);
        return list.Select(t => t.ToDto()).ToList();
    }

    public async Task<GrammarTopicDto> GetTopicAsync(int id, CancellationToken ct = default) => (await LoadTopicAsync(id, false, ct)).ToDto();

    private async Task<GrammarTopic> LoadTopicAsync(int id, bool track, CancellationToken ct)
    {
        IQueryable<GrammarTopic> q = _db.GrammarTopics.Include(t => t.Category).Include(t => t.Examples).Include(t => t.Progress);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("Граматическата тема не е намерена.");
    }

    public async Task<GrammarTopicDto> CreateTopicAsync(GrammarTopicDto dto, CancellationToken ct = default)
    {
        await ValidateTopicAsync(dto, ct);
        var e = new GrammarTopic { LanguageId = dto.LanguageId, CreatedAt = _clock.UtcNow };
        ApplyTopic(e, dto);
        _db.GrammarTopics.Add(e);
        await _db.SaveChangesAsync(ct);
        return await GetTopicAsync(e.Id, ct);
    }

    public async Task<GrammarTopicDto> UpdateTopicAsync(int id, GrammarTopicDto dto, CancellationToken ct = default)
    {
        var e = await LoadTopicAsync(id, true, ct);
        dto.LanguageId = e.LanguageId;
        await ValidateTopicAsync(dto, ct);
        ApplyTopic(e, dto);
        await _db.SaveChangesAsync(ct);
        return await GetTopicAsync(id, ct);
    }

    public async Task DeleteTopicAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.GrammarTopics.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("Граматическата тема не е намерена.");
        _db.GrammarTopics.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    private void ApplyTopic(GrammarTopic e, GrammarTopicDto d)
    {
        e.CategoryId = d.CategoryId;
        e.Title = d.Title.Trim();
        e.Level = d.Level;
        e.Theory = d.Theory.Clean();
        e.Rules = d.Rules.Clean();
        e.Formula = d.Formula.Clean();
        e.Notes = d.Notes.Clean();

        _db.GrammarExamples.RemoveRange(e.Examples.ToList());
        e.Examples.Clear();
        var order = 0;
        foreach (var x in d.Examples.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
            e.Examples.Add(new GrammarExample
            {
                Text = x.Text.Trim(), TranslationBg = x.TranslationBg.Clean(), TranslationEn = x.TranslationEn.Clean(),
                Notes = x.Notes.Clean(), SortOrder = order++
            });
    }

    private async Task ValidateTopicAsync(GrammarTopicDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) throw new ValidationFailedException("title", "Заглавието е задължително.");
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        if (!await _db.GrammarCategories.AnyAsync(c => c.Id == dto.CategoryId, ct))
            throw new ValidationFailedException("categoryId", "Избраната категория не съществува.");
    }

    private async Task<List<int>> DescendantIdsAsync(int rootId, CancellationToken ct)
    {
        var all = await _db.GrammarCategories.AsNoTracking().Select(c => new { c.Id, c.ParentId }).ToListAsync(ct);
        var result = new List<int> { rootId };
        for (var i = 0; i < result.Count; i++)
            result.AddRange(all.Where(c => c.ParentId == result[i]).Select(c => c.Id));
        return result;
    }
}

public class SentenceStructureService : ISentenceStructureService
{
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public SentenceStructureService(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<List<SentenceStructureDto>> QueryAsync(SentenceStructureQuery query, CancellationToken ct = default)
    {
        var q = _db.SentenceStructures.AsNoTracking().Where(s => s.LanguageId == query.LanguageId);
        if (query.Level != null) q = q.Where(s => s.Level == query.Level);
        if (query.SentenceType != null) q = q.Where(s => s.SentenceType == query.SentenceType);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var t = query.Search.Trim();
            q = q.Where(s => s.Title.Contains(t) || (s.Theory != null && s.Theory.Contains(t)) || (s.Formula != null && s.Formula.Contains(t)));
        }
        var list = await q.Include(s => s.Examples).Include(s => s.Progress).OrderBy(s => s.Level).ThenBy(s => s.Title).ToListAsync(ct);
        return list.Select(s => s.ToDto()).ToList();
    }

    public async Task<SentenceStructureDto> GetAsync(int id, CancellationToken ct = default) => (await LoadAsync(id, false, ct)).ToDto();

    private async Task<SentenceStructure> LoadAsync(int id, bool track, CancellationToken ct)
    {
        IQueryable<SentenceStructure> q = _db.SentenceStructures.Include(s => s.Examples).Include(s => s.Progress);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Структурата не е намерена.");
    }

    public async Task<SentenceStructureDto> CreateAsync(SentenceStructureDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(dto, ct);
        var e = new SentenceStructure { LanguageId = dto.LanguageId, CreatedAt = _clock.UtcNow };
        Apply(e, dto);
        _db.SentenceStructures.Add(e);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(e.Id, ct);
    }

    public async Task<SentenceStructureDto> UpdateAsync(int id, SentenceStructureDto dto, CancellationToken ct = default)
    {
        var e = await LoadAsync(id, true, ct);
        dto.LanguageId = e.LanguageId;
        await ValidateAsync(dto, ct);
        Apply(e, dto);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.SentenceStructures.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Структурата не е намерена.");
        _db.SentenceStructures.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    private void Apply(SentenceStructure e, SentenceStructureDto d)
    {
        e.Title = d.Title.Trim();
        e.Level = d.Level;
        e.SentenceType = d.SentenceType;
        e.Theory = d.Theory.Clean();
        e.Formula = d.Formula.Clean();
        e.Notes = d.Notes.Clean();

        _db.SentenceExamples.RemoveRange(e.Examples.ToList());
        e.Examples.Clear();
        var order = 0;
        foreach (var x in d.Examples.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
            e.Examples.Add(new SentenceExample
            {
                Text = x.Text.Trim(), TranslationBg = x.TranslationBg.Clean(), Segments = x.Segments.Clean(), SortOrder = order++
            });
    }

    private async Task ValidateAsync(SentenceStructureDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title)) throw new ValidationFailedException("title", "Заглавието е задължително.");
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
    }
}

public class PronounService : IPronounService
{
    private static readonly string[] CsvHeaders =
    {
        "Category", "Form", "TranslationBg", "TranslationEn", "GrammaticalCategory", "Gender", "Number", "Person", "Case",
        "ExampleSentence", "ExampleTranslation", "Notes", "Forms"
    };

    private readonly PolyglotDbContext _db;
    public PronounService(PolyglotDbContext db) => _db = db;

    public async Task<List<PronounDto>> QueryAsync(int languageId, PronounCategory? category, CancellationToken ct = default)
    {
        var q = _db.Pronouns.AsNoTracking().Where(p => p.LanguageId == languageId);
        if (category != null) q = q.Where(p => p.Category == category);
        var list = await q.Include(p => p.Forms).Include(p => p.Progress).OrderBy(p => p.Category).ThenBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
        return list.Select(p => p.ToDto()).ToList();
    }

    public async Task<PronounDto> GetAsync(int id, CancellationToken ct = default) => (await LoadAsync(id, false, ct)).ToDto();

    private async Task<Pronoun> LoadAsync(int id, bool track, CancellationToken ct)
    {
        IQueryable<Pronoun> q = _db.Pronouns.Include(p => p.Forms).Include(p => p.Progress);
        if (!track) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Местоимението не е намерено.");
    }

    public async Task<PronounDto> CreateAsync(PronounDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(dto, ct);
        var e = new Pronoun { LanguageId = dto.LanguageId };
        e.Apply(dto);
        if (dto.SortOrder == 0)
            e.SortOrder = (await _db.Pronouns.Where(p => p.LanguageId == dto.LanguageId && p.Category == dto.Category)
                .Select(p => (int?)p.SortOrder).MaxAsync(ct) ?? 0) + 1;
        foreach (var f in dto.Forms.ToEntities()) e.Forms.Add(f);
        _db.Pronouns.Add(e);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(e.Id, ct);
    }

    public async Task<PronounDto> UpdateAsync(int id, PronounDto dto, CancellationToken ct = default)
    {
        var e = await LoadAsync(id, true, ct);
        dto.LanguageId = e.LanguageId;
        await ValidateAsync(dto, ct);
        e.Apply(dto);
        _db.PronounForms.RemoveRange(e.Forms.ToList());
        e.Forms.Clear();
        foreach (var f in dto.Forms.ToEntities()) e.Forms.Add(f);
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var e = await _db.Pronouns.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Местоимението не е намерено.");
        _db.Pronouns.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<PronounTableDto>> GetTablesAsync(int languageId, CancellationToken ct = default)
    {
        var list = await _db.Pronouns.AsNoTracking().Where(p => p.LanguageId == languageId).Include(p => p.Forms)
            .OrderBy(p => p.Category).ThenBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);

        var tables = new List<PronounTableDto>();
        foreach (var group in list.GroupBy(p => p.Category))
        {
            var table = new PronounTableDto { Category = group.Key, CategoryLabel = PronounLabels.Label(group.Key) };
            foreach (var p in group)
            {
                var row = new PronounTableRowDto { PronounId = p.Id, Form = p.Form, TranslationBg = p.TranslationBg };
                foreach (var f in p.Forms.OrderBy(f => f.SortOrder).ThenBy(f => f.Id))
                {
                    if (!table.Columns.Contains(f.Label)) table.Columns.Add(f.Label);
                    row.Cells[f.Label] = f.Form;
                }
                table.Rows.Add(row);
            }
            tables.Add(table);
        }
        return tables;
    }

    private async Task ValidateAsync(PronounDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Form)) throw new ValidationFailedException("form", "Формата е задължителна.");
        if (string.IsNullOrWhiteSpace(dto.TranslationBg)) throw new ValidationFailedException("translationBg", "Преводът на български е задължителен.");
        if (!Enum.IsDefined(dto.Category)) throw new ValidationFailedException("category", "Невалидна категория.");
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
    }

    // ---------- CSV ----------

    public string TemplateCsv() => CsvWriter.Write(new[] { CsvHeaders.Select(h => (string?)h) });

    public async Task<ImportResultDto> ImportCsvAsync(int languageId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == languageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        var table = CsvTable.Parse(await ImportHelpers.ReadAllAsync(csv, ct));
        var result = ImportHelpers.Start(dryRun, table, "Category", "Form", "TranslationBg");
        if (result.Errors.Count > 0) return result;

        var seen = (await _db.Pronouns.AsNoTracking().Where(p => p.LanguageId == languageId)
                .Select(p => new { p.Category, p.Form, p.TranslationBg }).ToListAsync(ct))
            .Select(p => Key(p.Category, p.Form, p.TranslationBg)).ToHashSet();

        var valid = new List<PronounDto>();
        foreach (var row in table.Rows)
        {
            string Cell(string h) => table.Get(row, h);
            string? error = null;
            PronounCategory category = default;
            var forms = new List<PronounFormDto>();

            if (!PronounLabels.TryParse(Cell("Category"), out category))
                error = $"Непозната категория „{Cell("Category")}“. Допустими: Personal, Possessive, Reflexive, Demonstrative, Interrogative, Relative, Indefinite, Negative (или българските им имена).";
            else if (Cell("Form").Length == 0) error = "Липсва форма на местоимението.";
            else if (Cell("TranslationBg").Length == 0) error = "Липсва превод на български.";
            else if (Cell("Form").Length > 200) error = "Формата е твърде дълга (максимум 200 знака).";
            else if (!TryParseForms(Cell("Forms"), forms, out var formError)) error = formError;
            else if (!seen.Add(Key(category, Cell("Form"), Cell("TranslationBg")))) error = "Дублирано местоимение.";

            if (error != null)
            {
                result.Errors.Add(new ImportErrorDto { Line = row.Line, Message = error });
                continue;
            }

            valid.Add(new PronounDto
            {
                LanguageId = languageId, Category = category, Form = Cell("Form"), TranslationBg = Cell("TranslationBg"),
                TranslationEn = Cell("TranslationEn"), GrammaticalCategory = Cell("GrammaticalCategory"), Gender = Cell("Gender"),
                Number = Cell("Number"), Person = Cell("Person"), Case = Cell("Case"), ExampleSentence = Cell("ExampleSentence"),
                ExampleTranslation = Cell("ExampleTranslation"), Notes = Cell("Notes"), Forms = forms
            });
        }

        result.ValidRows = valid.Count;
        result.Preview = valid.Take(10).Select(v => new Dictionary<string, string>
        {
            ["Category"] = PronounLabels.Label(v.Category), ["Form"] = v.Form, ["TranslationBg"] = v.TranslationBg,
            ["Forms"] = string.Join("; ", v.Forms.Select(f => $"{f.Label}={f.Form}"))
        }).ToList();

        if (dryRun || valid.Count == 0 || (result.Errors.Count > 0 && !skipInvalid)) return result;

        var maxByCategory = new Dictionary<PronounCategory, int>();
        foreach (var dto in valid)
        {
            if (!maxByCategory.TryGetValue(dto.Category, out var max))
                max = await _db.Pronouns.Where(p => p.LanguageId == languageId && p.Category == dto.Category)
                    .Select(p => (int?)p.SortOrder).MaxAsync(ct) ?? 0;
            maxByCategory[dto.Category] = ++max;

            var e = new Pronoun { LanguageId = languageId };
            e.Apply(dto);
            e.SortOrder = max;
            foreach (var f in dto.Forms.ToEntities()) e.Forms.Add(f);
            _db.Pronouns.Add(e);
        }
        await _db.SaveChangesAsync(ct);
        result.ImportedRows = valid.Count;
        return result;
    }

    /// <summary>Формат: „Етикет=Форма; Етикет2=Форма2“.</summary>
    private static bool TryParseForms(string cell, List<PronounFormDto> forms, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(cell)) return true;
        foreach (var part in cell.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0 || idx == part.Length - 1)
            {
                error = $"Невалиден запис във „Forms“: „{part}“. Очакван формат: Етикет=Форма; Етикет2=Форма2.";
                return false;
            }
            forms.Add(new PronounFormDto { Label = part[..idx].Trim(), Form = part[(idx + 1)..].Trim() });
        }
        return true;
    }

    private static string Key(PronounCategory c, string form, string translation) =>
        $"{(int)c}\u0001{TextNormalizer.Normalize(form)}\u0001{TextNormalizer.Normalize(translation)}";
}
