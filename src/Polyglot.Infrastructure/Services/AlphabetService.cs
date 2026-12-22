using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

public class AlphabetService : IAlphabetService
{
    private static readonly string[] Headers =
        { "Upper", "Lower", "Name", "Pronunciation", "Transcription", "ExampleWord", "ExampleTranslation", "Notes" };

    private readonly PolyglotDbContext _db;
    public AlphabetService(PolyglotDbContext db) => _db = db;

    public async Task<List<AlphabetDto>> GetAlphabetsAsync(int languageId, CancellationToken ct = default) =>
        await _db.Alphabets.AsNoTracking().Where(a => a.LanguageId == languageId).OrderBy(a => a.Name)
            .Select(a => new AlphabetDto
            {
                Id = a.Id, LanguageId = a.LanguageId, Name = a.Name, Description = a.Description, LetterCount = a.Letters.Count
            }).ToListAsync(ct);

    public async Task<AlphabetDto> CreateAlphabetAsync(AlphabetDto dto, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == dto.LanguageId, ct)) throw new NotFoundException("Езикът не е намерен.");
        var name = dto.Name.Trim();
        if (await _db.Alphabets.AnyAsync(a => a.LanguageId == dto.LanguageId && a.Name == name, ct))
            throw new ValidationFailedException("name", "Вече има азбука с това име за този език.");
        var e = new Alphabet { LanguageId = dto.LanguageId, Name = name, Description = dto.Description.Clean() };
        _db.Alphabets.Add(e);
        await _db.SaveChangesAsync(ct);
        return new AlphabetDto { Id = e.Id, LanguageId = e.LanguageId, Name = e.Name, Description = e.Description };
    }

    public async Task<AlphabetDto> UpdateAlphabetAsync(int id, AlphabetDto dto, CancellationToken ct = default)
    {
        var e = await _db.Alphabets.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundException("Азбуката не е намерена.");
        var name = dto.Name.Trim();
        if (await _db.Alphabets.AnyAsync(a => a.LanguageId == e.LanguageId && a.Name == name && a.Id != id, ct))
            throw new ValidationFailedException("name", "Вече има азбука с това име за този език.");
        e.Name = name;
        e.Description = dto.Description.Clean();
        await _db.SaveChangesAsync(ct);
        return new AlphabetDto
        {
            Id = e.Id, LanguageId = e.LanguageId, Name = e.Name, Description = e.Description,
            LetterCount = await _db.AlphabetLetters.CountAsync(l => l.AlphabetId == id, ct)
        };
    }

    public async Task DeleteAlphabetAsync(int id, bool force, CancellationToken ct = default)
    {
        var e = await _db.Alphabets.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundException("Азбуката не е намерена.");
        var count = await _db.AlphabetLetters.CountAsync(l => l.AlphabetId == id, ct);
        if (count > 0 && !force)
            throw new ConflictException($"Азбуката съдържа {count} букви. Изтриването е необратимо – потвърдете изрично.", new { letters = count });
        _db.Alphabets.Remove(e); // буквите се изтриват каскадно
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<AlphabetLetterDto>> GetLettersAsync(int alphabetId, CancellationToken ct = default)
    {
        if (!await _db.Alphabets.AnyAsync(a => a.Id == alphabetId, ct)) throw new NotFoundException("Азбуката не е намерена.");
        var letters = await _db.AlphabetLetters.AsNoTracking().Where(l => l.AlphabetId == alphabetId)
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Id).ToListAsync(ct);
        return letters.Select(l => l.ToDto()).ToList();
    }

    public async Task<AlphabetLetterDto> CreateLetterAsync(int alphabetId, AlphabetLetterDto dto, CancellationToken ct = default)
    {
        if (!await _db.Alphabets.AnyAsync(a => a.Id == alphabetId, ct)) throw new NotFoundException("Азбуката не е намерена.");
        ValidateLetter(dto);
        var max = await _db.AlphabetLetters.Where(l => l.AlphabetId == alphabetId).Select(l => (int?)l.SortOrder).MaxAsync(ct) ?? 0;
        var e = new AlphabetLetter { AlphabetId = alphabetId, SortOrder = max + 1 };
        e.Apply(dto);
        _db.AlphabetLetters.Add(e);
        await _db.SaveChangesAsync(ct);
        return e.ToDto();
    }

    public async Task<AlphabetLetterDto> UpdateLetterAsync(int letterId, AlphabetLetterDto dto, CancellationToken ct = default)
    {
        ValidateLetter(dto);
        var e = await _db.AlphabetLetters.FirstOrDefaultAsync(l => l.Id == letterId, ct) ?? throw new NotFoundException("Буквата не е намерена.");
        e.Apply(dto);
        await _db.SaveChangesAsync(ct);
        return e.ToDto();
    }

    public async Task DeleteLetterAsync(int letterId, CancellationToken ct = default)
    {
        var e = await _db.AlphabetLetters.FirstOrDefaultAsync(l => l.Id == letterId, ct) ?? throw new NotFoundException("Буквата не е намерена.");
        _db.AlphabetLetters.Remove(e);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReorderLettersAsync(int alphabetId, IReadOnlyList<int> orderedIds, CancellationToken ct = default)
    {
        var letters = await _db.AlphabetLetters.Where(l => l.AlphabetId == alphabetId).ToListAsync(ct);
        if (letters.Count == 0 && orderedIds.Count == 0) return;
        if (orderedIds.Distinct().Count() != orderedIds.Count || orderedIds.Any(id => letters.All(l => l.Id != id)))
            throw new ValidationFailedException("ids", "Списъкът за подреждане съдържа невалидни или повтарящи се букви.");
        var order = 1;
        foreach (var id in orderedIds) letters.First(l => l.Id == id).SortOrder = order++;
        foreach (var rest in letters.Where(l => !orderedIds.Contains(l.Id)).OrderBy(l => l.SortOrder)) rest.SortOrder = order++;
        await _db.SaveChangesAsync(ct);
    }

    public string LettersTemplateCsv() => CsvWriter.Write(new[] { Headers.Select(h => (string?)h) });

    public async Task<ImportResultDto> ImportLettersAsync(int alphabetId, Stream csv, bool dryRun, bool skipInvalid, CancellationToken ct = default)
    {
        if (!await _db.Alphabets.AnyAsync(a => a.Id == alphabetId, ct)) throw new NotFoundException("Азбуката не е намерена.");
        var table = CsvTable.Parse(await ImportHelpers.ReadAllAsync(csv, ct));
        var result = ImportHelpers.Start(dryRun, table, "Name");
        if (result.Errors.Count > 0) return result;

        var valid = new List<AlphabetLetterDto>();
        foreach (var row in table.Rows)
        {
            var dto = new AlphabetLetterDto
            {
                Upper = table.Get(row, "Upper"), Lower = table.Get(row, "Lower"), Name = table.Get(row, "Name"),
                Pronunciation = table.Get(row, "Pronunciation"), Transcription = table.Get(row, "Transcription"),
                ExampleWord = table.Get(row, "ExampleWord"), ExampleTranslation = table.Get(row, "ExampleTranslation"),
                Notes = table.Get(row, "Notes")
            };
            var error = LetterError(dto);
            if (error != null) result.Errors.Add(new ImportErrorDto { Line = row.Line, Message = error });
            else valid.Add(dto);
        }

        result.ValidRows = valid.Count;
        result.Preview = valid.Take(10).Select(v => new Dictionary<string, string>
        {
            ["Upper"] = v.Upper, ["Lower"] = v.Lower, ["Name"] = v.Name, ["Pronunciation"] = v.Pronunciation ?? ""
        }).ToList();
        if (dryRun || valid.Count == 0 || (result.Errors.Count > 0 && !skipInvalid)) return result;

        var max = await _db.AlphabetLetters.Where(l => l.AlphabetId == alphabetId).Select(l => (int?)l.SortOrder).MaxAsync(ct) ?? 0;
        foreach (var dto in valid)
        {
            var e = new AlphabetLetter { AlphabetId = alphabetId, SortOrder = ++max };
            e.Apply(dto);
            _db.AlphabetLetters.Add(e);
        }
        await _db.SaveChangesAsync(ct);
        result.ImportedRows = valid.Count;
        return result;
    }

    private static string? LetterError(AlphabetLetterDto d)
    {
        if (string.IsNullOrWhiteSpace(d.Name)) return "Името на буквата е задължително.";
        if (string.IsNullOrWhiteSpace(d.Upper) && string.IsNullOrWhiteSpace(d.Lower)) return "Нужна е поне главна или малка буква.";
        if ((d.Upper ?? "").Length > 20 || (d.Lower ?? "").Length > 20) return "Буквата е твърде дълга (максимум 20 знака).";
        if (d.Name.Length > 100) return "Името е твърде дълго (максимум 100 знака).";
        return null;
    }

    private static void ValidateLetter(AlphabetLetterDto d)
    {
        var error = LetterError(d);
        if (error != null) throw new ValidationFailedException("letter", error);
    }
}
