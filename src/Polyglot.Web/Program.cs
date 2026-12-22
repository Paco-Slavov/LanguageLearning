using System.Text.Json.Serialization;
using Polyglot.Infrastructure;
using Polyglot.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PolyglotDb")
    ?? throw new InvalidOperationException("Липсва connection string „PolyglotDb“ в appsettings.json.");

builder.Services.AddPolyglotInfrastructure(connectionString);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await PolyglotInfrastructure.InitializeDatabaseAsync(app.Services);

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/v1/swagger.json", "Polyglot API v1");
    o.RoutePrefix = "swagger";
});

app.MapControllers();

app.Run();

// Нужно за интеграционните тестове (WebApplicationFactory<Program>).
public partial class Program { }
