using System.Text;
using System.Text.RegularExpressions;

namespace DataCast.Infrastructure.Files;

internal sealed record TableLayout(int SkipRows, bool HasHeader, bool Transpose);

// Heuristics for CSV and Excel exports, including Kosovo/Albania style files (';' separator,
// '1.234,56' numbers) and statistical office tables (title rows, periods across the columns).
internal static partial class TableFormatDetector
{
    private const int MaxTitleLength = 300;

    private const int MaxStackedHeaderRows = 5;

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

    // The title rows above the table: rows with a single filled cell, joined. Null when there are none.
    public static string? Title(IReadOnlyList<string?[]> rows, int skipRows)
    {
        var titles = rows.Take(skipRows)
            .Select(r => r.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim()).ToList())
            .Where(cells => cells.Count == 1)
            .Select(cells => cells[0])
            .ToList();
        if (titles.Count == 0)
            return null;

        var title = string.Join(" · ", titles);
        return title.Length <= MaxTitleLength ? title : title[..MaxTitleLength];
    }

    // Finds where the table starts: skips title rows (much narrower than the table) and stacked
    // header rows (keeps the last), and spots wide tables whose header row is a list of periods.
    // Rows must already exclude completely empty ones.
    public static TableLayout DetectLayout(IReadOnlyList<string?[]> rows)
    {
        if (rows.Count == 0)
            return new TableLayout(0, true, false);

        rows = TrimFooter(rows);
        var minWidth = MinTableWidth(rows);
        var start = minWidth is null ? 0 : Math.Max(0, rows.ToList().FindIndex(r => NonEmptyCount(r) >= minWidth));

        var numericColumns = NumericColumns(rows, start);
        if (numericColumns.Count == 0)
            return new TableLayout(start, DetectHeader(rows.Skip(start).ToList()), false);

        var header = start;
        while (header + 1 < rows.Count
               && header - start < MaxStackedHeaderRows
               && IsHeaderLike(rows[header], numericColumns)
               && IsHeaderLike(rows[header + 1], numericColumns))
        {
            header++;
        }

        var hasHeader = IsHeaderLike(rows[header], numericColumns);
        return new TableLayout(header, hasHeader, hasHeader && LooksLikePeriods(rows[header]));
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

    public static bool IsEmptyRow(string?[] row) => row.All(string.IsNullOrWhiteSpace);

    // Drops notes under the table (source, units, contact), which fill only one or two cells.
    public static List<string?[]> TrimFooter(IReadOnlyList<string?[]> rows)
    {
        var minWidth = MinTableWidth(rows);
        var end = rows.Count;
        if (minWidth is not null)
        {
            while (end > 0 && NonEmptyCount(rows[end - 1]) < minWidth)
                end--;
        }

        return rows.Take(end).ToList();
    }

    // Half the most common width among rows with at least two values; null for single-column data.
    private static int? MinTableWidth(IReadOnlyList<string?[]> rows)
    {
        var widths = rows.Select(NonEmptyCount).Where(w => w >= 2).ToList();
        if (widths.Count == 0)
            return null;

        var typical = widths.GroupBy(w => w).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).First().Key;
        return Math.Max(2, (int)Math.Ceiling(typical * 0.5));
    }

    private static int NonEmptyCount(string?[] row) => row.Count(c => !string.IsNullOrWhiteSpace(c));

    // Columns where at least 80% of the values below the candidate header are numbers.
    // A few rows under the start are left out (keeping at least three) so stacked header rows do not dilute the share.
    private static List<int> NumericColumns(IReadOnlyList<string?[]> rows, int start)
    {
        var below = rows.Skip(start + 1).ToList();
        var body = below.Skip(Math.Min(MaxStackedHeaderRows, Math.Max(0, below.Count - 3))).ToList();
        var width = rows.Max(r => r.Length);
        var columns = new List<int>();

        for (var column = 0; column < width; column++)
        {
            var values = body
                .Select(r => column < r.Length ? r[column]?.Trim() : null)
                .Where(v => !string.IsNullOrEmpty(v))
                .ToList();

            if (values.Count > 0 && values.Count(v => NumberLikeRegex().IsMatch(v!)) >= 0.8 * values.Count)
                columns.Add(column);
        }

        return columns;
    }

    // Text where the data has numbers, or a run of years such as 2015, 2016, 2017.
    private static bool IsHeaderLike(string?[] row, List<int> numericColumns)
    {
        var cells = numericColumns
            .Select(c => c < row.Length ? row[c]?.Trim() : null)
            .Where(v => !string.IsNullOrEmpty(v))
            .ToList();

        // Header rows often leave the corner cell above the labels empty.
        if (cells.Count < 0.6 * numericColumns.Count)
            return false;

        var textCells = cells.Count(v => !NumberLikeRegex().IsMatch(v!));
        return textCells >= 0.8 * cells.Count || IsYearSequence(cells!);
    }

    private static bool IsYearSequence(List<string> cells)
    {
        if (cells.Count < 3 || !cells.All(c => YearRegex().IsMatch(c)))
            return false;

        var years = cells.Select(int.Parse).ToList();
        return years.Zip(years.Skip(1)).All(p => Math.Abs(p.Second - p.First) == 1);
    }

    private static bool LooksLikePeriods(string?[] headerRow)
    {
        var cells = headerRow.Skip(1).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim()).ToList();
        return cells.Count >= 3 && cells.Count(c => PeriodRegex().IsMatch(c)) >= 0.8 * cells.Count;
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

    [GeneratedRegex(@"^(19|20)\d{2}$")]
    private static partial Regex YearRegex();

    // 2026M07, 2026Q1, 2024-01, 2024-01-31, 2024, 01.02.2024.
    [GeneratedRegex(@"^(\d{4}(M\d{1,2}|Q[1-4]|[-/.]\d{1,2}([-/.]\d{1,2})?)?|\d{1,2}[./-]\d{1,2}[./-]\d{4})$")]
    private static partial Regex PeriodRegex();
}
