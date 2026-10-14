using System.Text;

namespace DataCast.Application.Features.Predictions;

// Writes the scored file: the original columns followed by the prediction columns, quoted where needed.
public static class PredictionCsvWriter
{
    public static byte[] Write(IReadOnlyList<string> headers, IEnumerable<string?[]> rows, string delimiter)
    {
        var text = new StringBuilder();
        text.AppendLine(string.Join(delimiter, headers.Select(h => Quote(h, delimiter))));
        foreach (var row in rows)
            text.AppendLine(string.Join(delimiter, row.Select(v => Quote(v ?? string.Empty, delimiter))));

        // UTF-8 with BOM so Excel shows ë and ç correctly.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Quote(string value, string delimiter) =>
        value.Contains(delimiter) || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
