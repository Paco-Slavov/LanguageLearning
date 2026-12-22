using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Polyglot.Application.Common;
using Polyglot.Application.Dtos;
using Polyglot.Application.Logic;
using Polyglot.Application.Services;
using Polyglot.Domain.Entities;
using Polyglot.Domain.Enums;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Infrastructure.Services;

internal static class ImportHelpers
{
    public static async Task<string> ReadAllAsync(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return await reader.ReadToEndAsync(ct);
    }

    public static ImportResultDto Start(bool dryRun, CsvTable table, params string[] requiredHeaders)
    {
        var result = new ImportResultDto { DryRun = dryRun, TotalRows = table.Rows.Count };
        foreach (var h in requiredHeaders.Where(h => !table.HasHeader(h)))
            result.Errors.Add(new ImportErrorDto { Line = 1, Message = $"Липсва задължителна колона „{h}“." });
        if (table.Headers.Count == 0)
            result.Errors.Add(new ImportErrorDto { Line = 1, Message = "Файлът е празен или няма заглавен ред." });
        return result;
    }

    public static bool ParseBool(string v) =>
        v.Trim().ToLowerInvariant() is "1" or "true" or "yes" or "да" or "y" or "x";

    public static bool TryParseLevel(string v, out CefrLevel? level)
    {
        level = null;
        if (string.IsNullOrWhiteSpace(v)) return true;
        if (Enum.TryParse(v.Trim(), true, out CefrLevel parsed) && Enum.IsDefined(parsed) && v.Trim().Length == 2) { level = parsed; return true; }
        return false;
    }
}

public class LanguageService : ILanguageService
{
    private static readonly Regex CodeRegex = new(@"^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})*$", RegexOptions.Compiled);
    private readonly PolyglotDbContext _db;
    private readonly IClock _clock;

    public LanguageService(PolyglotDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<List<LanguageDto>> GetAllAsync(CancellationToken ct = default)
    {
        var activeId = await _db.UserSettings.AsNoTracking().Select(s => s.ActiveLanguageId).FirstOrDefaultAsync(ct);
        var list = await _db.Languages.AsNoTracking().OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync(ct);
        return list.Select(l => l.ToDto(l.Id == activeId)).ToList();
    }

    public async Task<LanguageDto> GetAsync(int id, CancellationToken ct = default)
    {
        var l = await _db.Languages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Езикът не е намерен.");
        var activeId = await _db.UserSettings.AsNoTracking().Select(s => s.ActiveLanguageId).FirstOrDefaultAsync(ct);
        return l.ToDto(l.Id == activeId);
    }

    public async Task<LanguageDto> CreateAsync(LanguageDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        await EnsureNameFreeAsync(dto.Name, null, ct);
        var maxOrder = await _db.Languages.Select(l => (int?)l.SortOrder).MaxAsync(ct) ?? 0;
        var entity = new Language { CreatedAt = _clock.UtcNow, SortOrder = maxOrder + 1 };
        Apply(entity, dto);
        _db.Languages.Add(entity);
        await _db.SaveChangesAsync(ct);

        // първият добавен език става активен
        var settings = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (settings != null && settings.ActiveLanguageId == null)
        {
            settings.ActiveLanguageId = entity.Id;
            await _db.SaveChangesAsync(ct);
        }
        return await GetAsync(entity.Id, ct);
    }

    public async Task<LanguageDto> UpdateAsync(int id, LanguageDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        var entity = await _db.Languages.FirstOrDefaultAsync(x => x.Id == id, ct)
                     ?? throw new NotFoundException("Езикът не е намерен.");
        await EnsureNameFreeAsync(dto.Name, id, ct);
        Apply(entity, dto);
        entity.SortOrder = dto.SortOrder > 0 ? dto.SortOrder : entity.SortOrder;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<LanguageStatsDto> GetStatsAsync(int id, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == id, ct)) throw new NotFoundException("Езикът не е намерен.");
        return new LanguageStatsDto
        {
            Words = await _db.VocabularyEntries.CountAsync(x => x.LanguageId == id, ct),
            Letters = await _db.AlphabetLetters.CountAsync(x => x.Alphabet.LanguageId == id, ct),
            GrammarTopics = await _db.GrammarTopics.CountAsync(x => x.LanguageId == id, ct),
            Pronouns = await _db.Pronouns.CountAsync(x => x.LanguageId == id, ct),
            SentenceStructures = await _db.SentenceStructures.CountAsync(x => x.LanguageId == id, ct),
            Exercises = await _db.Exercises.CountAsync(x => x.LanguageId == id, ct)
        };
    }

    public async Task DeleteAsync(int id, bool force, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == id, ct)) throw new NotFoundException("Езикът не е намерен.");
        var stats = await GetStatsAsync(id, ct);
        if (stats.HasContent && !force)
            throw new ConflictException(
                "Езикът съдържа учебно съдържание. Изтриването е необратимо и ще премахне думите, азбуките, граматиката и прогреса. Потвърдете изрично.",
                stats);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.ReviewSchedules.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.Exercises.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.VocabularyEntries.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.WordCategories.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.Alphabets.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.GrammarTopics.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.Pronouns.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.SentenceStructures.Where(x => x.LanguageId == id).ExecuteDeleteAsync(ct);
        await _db.Languages.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
        _db.ChangeTracker.Clear();
    }

    public async Task<LanguageDto> ActivateAsync(int id, CancellationToken ct = default)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == id, ct)) throw new NotFoundException("Езикът не е намерен.");
        var settings = await _db.UserSettings.FirstAsync(ct);
        settings.ActiveLanguageId = id;
        await _db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    private static void Validate(LanguageDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) throw new ValidationFailedException("name", "Името на езика е задължително.");
        if (!CodeRegex.IsMatch(dto.Code?.Trim() ?? string.Empty))
            throw new ValidationFailedException("code", "Езиковият код трябва да е във формат като en-US, es-ES, de-DE.");
    }

    private static void Apply(Language e, LanguageDto d)
    {
        e.Name = d.Name.Trim();
        e.NativeName = d.NativeName.Clean();
        e.Code = d.Code.Trim();
        e.Level = d.Level;
        // При английски преводът задължително е на български.
        e.TranslationLanguage = e.Code.StartsWith("en", StringComparison.OrdinalIgnoreCase)
            ? TranslationLanguage.Bulgarian
            : d.TranslationLanguage;
    }

    private async Task EnsureNameFreeAsync(string name, int? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        if (await _db.Languages.AnyAsync(l => l.Name == trimmed && l.Id != exceptId, ct))
            throw new ValidationFailedException("name", "Вече има език с това име.");
    }
}

public class SettingsService : ISettingsService
{
    private readonly PolyglotDbContext _db;
    public SettingsService(PolyglotDbContext db) => _db = db;

    public async Task<SettingsDto> GetAsync(CancellationToken ct = default)
    {
        var s = await GetEntityAsync(ct);
        return ToDto(s);
    }

    public async Task<SettingsDto> UpdateAsync(SettingsDto dto, CancellationToken ct = default)
    {
        if (dto.ActiveLanguageId != null && !await _db.Languages.AnyAsync(l => l.Id == dto.ActiveLanguageId, ct))
            throw new ValidationFailedException("activeLanguageId", "Избраният активен език не съществува.");
        if (!string.IsNullOrWhiteSpace(dto.VoicePreferencesJson))
        {
            if (dto.VoicePreferencesJson.Length > 8000)
                throw new ValidationFailedException("voicePreferencesJson", "Настройките за гласове са твърде големи.");
            try { using var _ = JsonDocument.Parse(dto.VoicePreferencesJson); }
            catch (JsonException) { throw new ValidationFailedException("voicePreferencesJson", "Настройките за гласове не са валиден JSON."); }
        }

        var s = await GetEntityAsync(ct);
        s.Theme = dto.Theme;
        s.DailyReviewLimit = dto.DailyReviewLimit;
        s.SpeechRate = dto.SpeechRate;
        s.ShowTooltips = dto.ShowTooltips;
        s.ActiveLanguageId = dto.ActiveLanguageId;
        s.VoicePreferencesJson = dto.VoicePreferencesJson.Clean();
        await _db.SaveChangesAsync(ct);
        return ToDto(s);
    }

    private async Task<UserSetting> GetEntityAsync(CancellationToken ct)
    {
        var s = await _db.UserSettings.FirstOrDefaultAsync(ct);
        if (s != null) return s;
        s = new UserSetting();
        _db.UserSettings.Add(s);
        await _db.SaveChangesAsync(ct);
        return s;
    }

    private static SettingsDto ToDto(UserSetting s) => new()
    {
        Theme = s.Theme, DailyReviewLimit = s.DailyReviewLimit, SpeechRate = s.SpeechRate, ShowTooltips = s.ShowTooltips,
        ActiveLanguageId = s.ActiveLanguageId, VoicePreferencesJson = s.VoicePreferencesJson
    };
}
