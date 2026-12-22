using System.Text;

namespace Polyglot.Application.Logic;

public sealed class CsvRow
{
    public int Line { get; init; }
    public string[] Cells { get; init; } = Array.Empty<string>();
}

/// <summary>Минимален RFC 4180 парсер: кавички, нови редове в полета, автоматично разпознаване на „,“, „;“ и табулация.</summary>
public sealed class CsvTable
{
    private readonly Dictionary<string, int> _index = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Headers { get; } = new();
    public List<CsvRow> Rows { get; } = new();

    public bool HasHeader(string name) => _index.ContainsKey(name);

    public string Get(CsvRow row, string header) =>
        _index.TryGetValue(header, out var i) && i < row.Cells.Length ? row.Cells[i].Trim() : string.Empty;

    public static CsvTable Parse(string text)
    {
        var table = new CsvTable();
        if (string.IsNullOrEmpty(text)) return table;
        if (text[0] == '\uFEFF') text = text[1..];

        var delimiter = DetectDelimiter(text);
        var records = new List<(int line, List<string> cells)>();
        var cells = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var recordLine = 1;

        void EndField() { cells.Add(field.ToString()); field.Clear(); }
        void EndRecord()
        {
            EndField();
            if (cells.Any(c => c.Trim().Length > 0)) records.Add((recordLine, cells));
            cells = new List<string>();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else
                {
                    if (c == '\n') line++;
                    field.Append(c);
                }
            }
            else if (c == '"' && field.Length == 0) inQuotes = true;
            else if (c == delimiter) EndField();
            else if (c == '\r') { /* пропуска се */ }
            else if (c == '\n')
            {
                EndRecord();
                line++;
                recordLine = line;
            }
            else field.Append(c);
        }
        if (field.Length > 0 || cells.Count > 0) EndRecord();

        if (records.Count == 0) return table;
        for (var i = 0; i < records[0].cells.Count; i++)
        {
            var h = records[0].cells[i].Trim();
            table.Headers.Add(h);
            if (h.Length > 0) table._index.TryAdd(h, i);
        }
        foreach (var (l, c) in records.Skip(1))
            table.Rows.Add(new CsvRow { Line = l, Cells = c.ToArray() });
        return table;
    }

    private static char DetectDelimiter(string text)
    {
        var end = text.IndexOf('\n');
        var first = end < 0 ? text : text[..end];
        var counts = new[] { ',', ';', '\t' }.Select(d => (d, n: first.Count(ch => ch == d))).OrderByDescending(x => x.n).First();
        return counts.n == 0 ? ',' : counts.d;
    }
}

public static class CsvWriter
{
    public static string Write(IEnumerable<IEnumerable<string?>> rows)
    {
        var sb = new StringBuilder();
        foreach (var row in rows)
            sb.Append(string.Join(',', row.Select(Escape))).Append("\r\n");
        return sb.ToString();
    }

    private static string Escape(string? v)
    {
        v ??= string.Empty;
        return v.IndexOfAny(new[] { ',', '"', '\n', '\r', ';' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
