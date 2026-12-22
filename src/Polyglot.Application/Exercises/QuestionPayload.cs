using System.Text.Json;
using Polyglot.Application.Logic;

namespace Polyglot.Application.Exercises;

public sealed class PayloadPair
{
    public int Id { get; set; }
    public string Left { get; set; } = string.Empty;
    public string Right { get; set; } = string.Empty;
}

/// <summary>Служебни данни на въпроса, записани в ExerciseQuestion.PayloadJson.</summary>
public sealed class QuestionPayload
{
    public string Kind { get; set; } = "choice";
    public string Instruction { get; set; } = string.Empty;
    public string? SpeakText { get; set; }
    public List<PayloadPair> Pairs { get; set; } = new();
    public List<string> Rights { get; set; } = new();
    public List<string> Tokens { get; set; } = new();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static QuestionPayload FromJson(string? json) =>
        string.IsNullOrWhiteSpace(json) ? new QuestionPayload() : JsonSerializer.Deserialize<QuestionPayload>(json, Json) ?? new QuestionPayload();

    public static string KindName(QuestionKind k) => k.ToString().ToLowerInvariant();
}

public static class AnswerEvaluator
{
    public static bool IsCorrect(string? answer, IEnumerable<string> accepted)
    {
        var n = TextNormalizer.Normalize(answer);
        if (n.Length == 0) return false;
        return accepted.Any(a => TextNormalizer.Normalize(a) == n);
    }
}
