using System.Globalization;
using System.Text;

namespace Polyglot.Application.Logic;

public static class TextNormalizer
{
    /// <summary>Нормализира текст за сравнение на отговори: малки букви, без пунктуация, единични интервали.</summary>
    public static string Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        s = s.Normalize(NormalizationForm.FormC).Trim().ToLowerInvariant();
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c == '’' || c == '‘' || c == '`') sb.Append('\'');
            else if (char.IsPunctuation(c) && c != '-' && c != '\'') sb.Append(' ');
            else if (char.IsWhiteSpace(c)) sb.Append(' ');
            else sb.Append(c);
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool SameText(string? a, string? b) => Normalize(a) == Normalize(b);

    /// <summary>Приемливи варианти на превод: целият текст и частите, разделени с „;“, „/“ или „,“.</summary>
    public static List<string> SplitVariants(string? text)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return result;
        var seen = new HashSet<string>();
        void Add(string v)
        {
            v = v.Trim();
            if (v.Length == 0) return;
            if (seen.Add(Normalize(v))) result.Add(v);
        }
        Add(text);
        foreach (var part in text.Split(new[] { ';', '/', ',' }, StringSplitOptions.RemoveEmptyEntries)) Add(part);
        return result;
    }

    public static string RemoveDiacritics(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static List<string> DistinctTexts(IEnumerable<string> texts)
    {
        var seen = new HashSet<string>();
        var list = new List<string>();
        foreach (var t in texts)
            if (!string.IsNullOrWhiteSpace(t) && seen.Add(Normalize(t))) list.Add(t);
        return list;
    }
}
