using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Polyglot.Infrastructure.Persistence;

/// <summary>Позволява `dotnet ef migrations add ...` без стартиране на уеб приложението.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<PolyglotDbContext>
{
    public const string DefaultConnectionString =
        @"Server=DESKTOP-04CHU2C\SQLEXPRESS;Database=PolyglotDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    public PolyglotDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("POLYGLOT_CONNECTION") ?? DefaultConnectionString;
        var options = new DbContextOptionsBuilder<PolyglotDbContext>().UseSqlServer(cs).Options;
        return new PolyglotDbContext(options);
    }
}
