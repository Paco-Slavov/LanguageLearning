using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Polyglot.Infrastructure.Persistence;

namespace Polyglot.Tests;

/// <summary>
/// Стартира приложението срещу отделна тестова база (PolyglotDb_Tests) на същия SQL Server Express.
/// Базата се създава наново при всеки пуск и се изтрива накрая. Основната PolyglotDb не се пипа.
/// </summary>
public class PolyglotFactory : WebApplicationFactory<Program>
{
    private const string TestConnection =
        "Server=DESKTOP-04CHU2C\\SQLEXPRESS;Database=PolyglotDb_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:PolyglotDb", Environment.GetEnvironmentVariable("POLYGLOT_TEST_CONNECTION") ?? TestConnection);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            using var scope = Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<PolyglotDbContext>().Database.EnsureDeleted();
        }
        base.Dispose(disposing);
    }
}

public class ApiTests : IClassFixture<PolyglotFactory>
{
    private readonly HttpClient _http;

    public ApiTests(PolyglotFactory factory) => _http = factory.CreateClient();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private async Task<JsonElement> GetJson(string url)
    {
        var res = await _http.GetAsync(url);
        res.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private async Task<JsonElement> PostJson(string url, object body, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var res = await _http.PostAsJsonAsync(url, body, Json);
        Assert.Equal(expected, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        return string.IsNullOrEmpty(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    [Fact]
    public async Task Seeds_sample_languages_and_settings_without_learning_content()
    {
        var languages = await GetJson("/api/languages");
        Assert.True(languages.GetArrayLength() >= 6);
        var settings = await GetJson("/api/settings");
        Assert.Equal(30, settings.GetProperty("dailyReviewLimit").GetInt32());

        var langId = languages[0].GetProperty("id").GetInt32();
        var vocab = await GetJson($"/api/vocabulary?languageId={langId}");
        Assert.Equal(0, vocab.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Vocabulary_crud_search_and_validation()
    {
        var langId = (await GetJson("/api/languages"))[0].GetProperty("id").GetInt32();

        // валидация: липсва превод
        var bad = await _http.PostAsJsonAsync("/api/vocabulary", new { languageId = langId, word = "house", translationBg = "" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var created = await PostJson("/api/vocabulary", new
        {
            languageId = langId, word = "house", translationBg = "къща",
            examples = new[] { new { text = "I have a house.", translationBg = "Имам къща." } }
        }, HttpStatusCode.Created);
        var id = created.GetProperty("id").GetInt32();

        var found = await GetJson($"/api/vocabulary?languageId={langId}&search=къща");
        Assert.Equal(1, found.GetProperty("total").GetInt32());

        var del = await _http.DeleteAsync($"/api/vocabulary/{id}");
        Assert.True(del.IsSuccessStatusCode);
        var gone = await _http.GetAsync($"/api/vocabulary/{id}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Csv_import_validates_before_saving()
    {
        var langId = (await GetJson("/api/languages"))[1].GetProperty("id").GetInt32();
        var csv = "Word,TranslationBg\r\nperro,куче\r\n,липсва дума\r\ngato,котка\r\n";

        async Task<JsonElement> Upload(bool dryRun)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", "words.csv");
            var res = await _http.PostAsync($"/api/vocabulary/import?languageId={langId}&dryRun={dryRun.ToString().ToLower()}&skipInvalid=true", form);
            res.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone();
        }

        var preview = await Upload(true);
        Assert.Equal(1, preview.GetProperty("errors").GetArrayLength());
        Assert.Equal(0, (await GetJson($"/api/vocabulary?languageId={langId}")).GetProperty("total").GetInt32());

        await Upload(false);
        Assert.Equal(2, (await GetJson($"/api/vocabulary?languageId={langId}")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Exercise_needs_enough_data_then_records_progress_only_on_answers()
    {
        var langId = (await GetJson("/api/languages"))[2].GetProperty("id").GetInt32();

        // без данни – ясна грешка, не измислено съдържание
        var empty = await _http.PostAsJsonAsync("/api/exercises/generate", new { languageId = langId, type = "MultipleChoice", count = 5 }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var pairs = new[] { ("Haus", "къща"), ("Hund", "куче"), ("Katze", "котка"), ("Buch", "книга"), ("Wasser", "вода") };
        foreach (var (w, t) in pairs)
            await PostJson("/api/vocabulary", new { languageId = langId, word = w, translationBg = t }, HttpStatusCode.Created);

        // само показване не създава прогрес
        var today = await GetJson($"/api/review/today?languageId={langId}");
        Assert.Equal(0, today.GetProperty("totalDue").GetInt32());

        var session = await PostJson("/api/exercises/generate", new { languageId = langId, type = "TranslationWriting", count = 5 });
        var exerciseId = session.GetProperty("exerciseId").GetInt32();
        var q = session.GetProperty("questions")[0];
        var prompt = q.GetProperty("prompt").GetString()!;
        var correct = pairs.First(p => p.Item1 == prompt).Item2;

        var answer = await PostJson($"/api/exercises/{exerciseId}/answer", new { questionId = q.GetProperty("id").GetInt32(), answer = correct });
        Assert.True(answer.GetProperty("isCorrect").GetBoolean());

        var result = await PostJson($"/api/exercises/{exerciseId}/complete", new { });
        Assert.Equal(1, result.GetProperty("correct").GetInt32());

        var overview = await GetJson($"/api/progress/overview?languageId={langId}");
        Assert.Equal(1, overview.GetProperty("exercisesCompleted").GetInt32());
    }

    [Fact]
    public async Task Language_with_content_requires_force_to_delete()
    {
        var lang = await PostJson("/api/languages", new { name = "Тест", code = "pl-PL", level = "A1", translationLanguage = "Bulgarian" }, HttpStatusCode.Created);
        var id = lang.GetProperty("id").GetInt32();
        await PostJson("/api/vocabulary", new { languageId = id, word = "dom", translationBg = "къща" }, HttpStatusCode.Created);

        var soft = await _http.DeleteAsync($"/api/languages/{id}");
        Assert.Equal(HttpStatusCode.Conflict, soft.StatusCode);

        var forced = await _http.DeleteAsync($"/api/languages/{id}?force=true");
        Assert.True(forced.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Missing_resources_return_404_problem_details()
    {
        var res = await _http.GetAsync("/api/vocabulary/999999");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
