using System.Text;
using System.Text.RegularExpressions;

namespace DataCast.Infrastructure.Files;

// Heuristics for CSV exports, including Kosovo/Albania style files (';' separator, '1.234,56' numbers).
internal static partial class CsvFormatDetector
{
    // Order matters: on equal consistency the earlier delimiter wins, so ';' beats ',' in files
    // where ',' only appears as a decimal separator.
    private static readonly char[] DelimiterCandidates = ['\t', ';', '|', ','];

    public static (Encoding Encoding, string Name) DetectEncoding(ReadOnlySpan<byte> sample, bool isTruncated)
    {
        if (sample.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]))
            return (new UTF8Encoding(false), "utf-8");
        if (sample.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]))
            return (Encoding.Unicode, "utf-16");
        if (sample.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]))
            return (Encoding.BigEndianUnicode, "utf-16BE");

        // A cut-off sample may end in the middle of a multi-byte character.
        var checkedBytes = isTruncated && sample.Length > 4 ? sample[..^4] : sample;
        try
        {
            new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(checkedBytes);
            return (new UTF8Encoding(false), "utf-8");
        }
        catch (DecoderFallbackException)
        {
            // Older Windows/Excel exports; covers Albanian letters such as ë and ç.
            return (Encoding.GetEncoding(1252), "windows-1252");
        }
    }

    public static char DetectDelimiter(IReadOnlyList<string> lines)
    {
        var best = ',';
        var bestConsistency = 0.0;

        foreach (var candidate in DelimiterCandidates)
        {
            var counts = lines.Select(line => SplitLine(line, candidate).Length).ToList();
            var mode = counts.GroupBy(c => c).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).First();
            if (mode.Key < 2)
                continue;

            var consistency = (double)mode.Count() / counts.Count;
            if (consistency > bestConsistency + 0.01)
            {
                best = candidate;
                bestConsistency = consistency;
            }
        }

        return best;
    }

    public static (string Decimal, string? Thousands) DetectNumberFormat(IEnumerable<string> values)
    {
        int dot = 0, comma = 0;
        bool dotGrouping = false, commaGrouping = false;

        foreach (var raw in values)
        {
            var value = raw.Trim().Trim('"');
            if (value.Length == 0 || !NumberLikeRegex().IsMatch(value))
                continue;

            var dots = value.Count(c => c == '.');
            var commas = value.Count(c => c == ',');

            if (dots > 0 && commas > 0)
            {
                // The last separator is the decimal one: 1.234,56 or 1,234.56.
                if (value.LastIndexOf(',') > value.LastIndexOf('.')) { comma++; dotGrouping = true; }
                else { dot++; commaGrouping = true; }
            }
            else if (dots == 1)
            {
                if (!IsAmbiguousGrouping(value, '.')) dot++;
            }
            else if (commas == 1)
            {
                if (!IsAmbiguousGrouping(value, ',')) comma++;
            }
            else if (dots > 1 && DotGroupingRegex().IsMatch(value))
            {
                comma++;
                dotGrouping = true;
            }
            else if (commas > 1 && CommaGroupingRegex().IsMatch(value))
            {
                dot++;
                commaGrouping = true;
            }
        }

        return comma > dot
            ? (",", dotGrouping ? "." : null)
            : (".", commaGrouping ? "," : null);
    }

    // The first row is a header unless it looks like data: numbers where the rest of the column has numbers.
    public static bool DetectHeader(IReadOnlyList<string?[]> rows)
    {
        if (rows.Count < 2)
            return true;

        var first = rows[0];
        var data = rows.Skip(1).ToList();
        var votes = 0;

        for (var column = 0; column < first.Length; column++)
        {
            var headerCell = first[column]?.Trim() ?? string.Empty;
            if (headerCell.Length == 0)
                continue;

            var columnValues = data
                .Select(r => column < r.Length ? r[column]?.Trim() : null)
                .Where(v => !string.IsNullOrEmpty(v))
                .ToList();
            if (columnValues.Count == 0)
                continue;

            var numericShare = columnValues.Count(v => NumberLikeRegex().IsMatch(v!)) / (double)columnValues.Count;
            if (numericShare >= 0.8)
                votes += NumberLikeRegex().IsMatch(headerCell) ? -1 : 1;
            else if (columnValues.Contains(headerCell))
                votes -= 1;
        }

        return votes >= 0;
    }

    // Splits one line on the delimiter, honouring double-quoted fields.
    public static string[] SplitLine(string line, char delimiter)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == delimiter && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }

    // "1.234" could be 1234 or 1.234; a leading zero ("0.234") is never a thousands group.
    private static bool IsAmbiguousGrouping(string value, char separator)
    {
        var digits = value.TrimStart('+', '-');
        var index = digits.IndexOf(separator);
        return index is >= 1 and <= 3 && digits.Length - index - 1 == 3 && digits[0] != '0';
    }

    [GeneratedRegex(@"^[+-]?[\d.,]*\d[\d.,]*$")]
    private static partial Regex NumberLikeRegex();

    [GeneratedRegex(@"^[+-]?\d{1,3}(\.\d{3})+$")]
    private static partial Regex DotGroupingRegex();

    [GeneratedRegex(@"^[+-]?\d{1,3}(,\d{3})+$")]
    private static partial Regex CommaGroupingRegex();
}
