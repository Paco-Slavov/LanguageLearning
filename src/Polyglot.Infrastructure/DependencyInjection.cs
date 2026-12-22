using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polyglot.Application.Common;
using Polyglot.Application.Services;
using Polyglot.Infrastructure.Persistence;
using Polyglot.Infrastructure.Services;

namespace Polyglot.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTime EndOfTodayUtc => DateTime.Today.AddDays(1).ToUniversalTime();
}

public static class PolyglotInfrastructure
{
    public static IServiceCollection AddPolyglotInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PolyglotDbContext>(o => o.UseSqlServer(connectionString));
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ProgressTracker>();
        services.AddScoped<ILanguageService, LanguageService>();
        services.AddScoped<IAlphabetService, AlphabetService>();
        services.AddScoped<IVocabularyService, VocabularyService>();
        services.AddScoped<IGrammarService, GrammarService>();
        services.AddScoped<IPronounService, PronounService>();
        services.AddScoped<ISentenceStructureService, SentenceStructureService>();
        services.AddScoped<IExerciseService, ExerciseService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IProgressService, ProgressService>();
        services.AddScoped<ISettingsService, SettingsService>();
        return services;
    }

    /// <summary>
    /// Ако в проекта има миграции – прилага ги (Migrate). Ако още няма генерирани миграции –
    /// създава схемата директно (EnsureCreated), за да може приложението да стартира веднага.
    /// </summary>
    public static async Task InitializeDatabaseAsync(IServiceProvider provider, CancellationToken ct = default)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PolyglotDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");

        if (db.Database.GetMigrations().Any())
        {
            logger.LogInformation("Прилагане на EF Core миграции...");
            await db.Database.MigrateAsync(ct);
        }
        else
        {
            logger.LogWarning("Не са намерени миграции – схемата се създава с EnsureCreated. Генерирайте миграция: dotnet ef migrations add InitialCreate");
            await db.Database.EnsureCreatedAsync(ct);
        }
    }
}
