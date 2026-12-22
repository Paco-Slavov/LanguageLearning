using Polyglot.Domain.Enums;

namespace Polyglot.Application.Logic;

public static class PronounLabels
{
    public static readonly IReadOnlyDictionary<PronounCategory, string> Labels = new Dictionary<PronounCategory, string>
    {
        [PronounCategory.Personal] = "Лични местоимения",
        [PronounCategory.Possessive] = "Притежателни местоимения",
        [PronounCategory.Reflexive] = "Възвратни местоимения",
        [PronounCategory.Demonstrative] = "Показателни местоимения",
        [PronounCategory.Interrogative] = "Въпросителни местоимения",
        [PronounCategory.Relative] = "Относителни местоимения",
        [PronounCategory.Indefinite] = "Неопределителни местоимения",
        [PronounCategory.Negative] = "Отрицателни местоимения"
    };

    public static string Label(PronounCategory c) => Labels.TryGetValue(c, out var l) ? l : c.ToString();

    /// <summary>Приема английското име на категорията (Personal), българския етикет или първата дума от него (Лични).</summary>
    public static bool TryParse(string? text, out PronounCategory category)
    {
        category = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim();
        if (Enum.TryParse(text, true, out PronounCategory parsed) && Enum.IsDefined(parsed)) { category = parsed; return true; }
        foreach (var (key, label) in Labels)
        {
            var first = label.Split(' ')[0];
            if (label.Equals(text, StringComparison.OrdinalIgnoreCase) || first.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                category = key;
                return true;
            }
        }
        return false;
    }
}
