using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;

namespace DataCast.Infrastructure.ML.Profiling;

// Deterministic data profiling: column types, statistics, correlations and a quality score.
internal sealed class DatasetProfiler : IDatasetProfiler
{
    private const double TypeThreshold = 0.95;
    private const int MaxCategories = 50;
    private const double CategoryRatio = 0.05;
    private const int MinRowsForIdentifier = 20;
    private const int TopValueCount = 10;
    private const int MaxCorrelations = 15;
    private const int MaxCorrelationColumns = 50;
    private const double HighMissingRatio = 0.2;
    private const double OutlierIssueRatio = 0.01;

    public DatasetProfile Profile(TabularData data, FileFormat format)
    {
        var parser = new ValueParser(format);
        var columns = new List<ColumnProfile>(data.ColumnCount);
        var numericColumns = new List<(string Name, double?[] Values)>();

        for (var c = 0; c < data.ColumnCount; c++)
        {
            var (profile, numbers) = ProfileColumn(data, c, parser);
            columns.Add(profile);

            if (numbers is not null && !profile.IsIdentifier && !profile.IsConstant)
                numericColumns.Add((profile.Name, numbers));
        }

        var missingCells = columns.Sum(c => c.MissingCount);
        var duplicateRows = CountDuplicateRows(data);

        return new DatasetProfile
        {
            RowCount = data.RowCount,
            ColumnCount = data.ColumnCount,
            MissingCells = missingCells,
            DuplicateRows = duplicateRows,
            QualityScore = ComputeQualityScore(columns, data, missingCells, duplicateRows),
            Columns = columns,
            Correlations = ComputeCorrelations(numericColumns),
            Issues = FindIssues(columns, data.RowCount, duplicateRows)
        };
    }

    private static (ColumnProfile Profile, double?[]? Numbers) ProfileColumn(TabularData data, int column, ValueParser parser)
    {
        var name = data.Headers[column];
        var values = new List<(int Row, string Value)>(data.RowCount);
        var missing = 0;

        for (var r = 0; r < data.RowCount; r++)
        {
            var cell = column < data.Rows[r].Length ? data.Rows[r][column] : null;
            if (ValueParser.IsMissing(cell))
                missing++;
            else
                values.Add((r, cell!.Trim()));
        }

        var distinct = values.Select(v => v.Value).Distinct(StringComparer.Ordinal).ToList();
        var baseProfile = new ColumnProfile
        {
            Name = name,
            Ordinal = column,
            DataType = ColumnDataType.Text,
            MissingCount = missing,
            MissingRatio = data.RowCount == 0 ? 0 : (double)missing / data.RowCount,
            DistinctCount = distinct.Count,
            IsConstant = distinct.Count == 1
        };

        if (values.Count == 0)
            return (baseProfile, null);

        if (ValueParser.IsBooleanSet(distinct))
            return (baseProfile with { DataType = ColumnDataType.Boolean, TopValues = TopValues(values) }, null);

        var numbers = new double?[data.RowCount];
        var parsedNumbers = new List<double>(values.Count);
        foreach (var (row, value) in values)
        {
            if (parser.TryParseNumber(value, out var number))
            {
                numbers[row] = number;
                parsedNumbers.Add(number);
            }
        }

        if (parsedNumbers.Count >= TypeThreshold * values.Count)
        {
            var summary = SummarizeNumbers(parsedNumbers);
            var isIdentifier = summary.IsInteger
                               && distinct.Count == values.Count
                               && values.Count >= MinRowsForIdentifier
                               && LooksLikeIdName(name);

            return (baseProfile with
            {
                DataType = ColumnDataType.Numeric,
                InvalidCount = values.Count - parsedNumbers.Count,
                IsIdentifier = isIdentifier,
                Numeric = summary
            }, numbers);
        }

        var dateFormat = ValueParser.DetectDateFormat(distinct);
        if (dateFormat is not null)
        {
            var dates = new List<DateTime>(values.Count);
            foreach (var (_, value) in values)
            {
                if (ValueParser.TryParseDate(value, dateFormat, out var date))
                    dates.Add(date);
            }

            return (baseProfile with
            {
                DataType = ColumnDataType.DateTime,
                InvalidCount = values.Count - dates.Count,
                Date = SummarizeDates(dates, dateFormat)
            }, null);
        }

        var isCategorical = distinct.Count <= MaxCategories || distinct.Count <= CategoryRatio * values.Count;
        if (isCategorical)
            return (baseProfile with { DataType = ColumnDataType.Categorical, TopValues = TopValues(values) }, null);

        // Free text: no top values, since they could expose personal data.
        var isTextIdentifier = distinct.Count == values.Count && values.Count >= MinRowsForIdentifier;
        return (baseProfile with { IsIdentifier = isTextIdentifier }, null);
    }

    private static NumericSummary SummarizeNumbers(List<double> values)
    {
        var sorted = values.ToArray();
        Array.Sort(sorted);

        var mean = sorted.Average();
        var variance = sorted.Length > 1 ? sorted.Sum(v => (v - mean) * (v - mean)) / (sorted.Length - 1) : 0;
        var q1 = Quantile(sorted, 0.25);
        var q3 = Quantile(sorted, 0.75);
        var iqr = q3 - q1;

        // A zero IQR would flag every non-median value, so no outliers are reported then.
        var outliers = iqr > 0
            ? sorted.Count(v => v < q1 - 1.5 * iqr || v > q3 + 1.5 * iqr)
            : 0;

        return new NumericSummary(
            Min: sorted[0],
            Max: sorted[^1],
            Mean: mean,
            StdDev: Math.Sqrt(variance),
            Median: Quantile(sorted, 0.5),
            Q1: q1,
            Q3: q3,
            OutlierCount: outliers,
            IsInteger: sorted.All(v => v == Math.Floor(v)));
    }

    // Linear interpolation between closest ranks.
    private static double Quantile(double[] sorted, double p)
    {
        var position = (sorted.Length - 1) * p;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);
    }

    private static DateSummary SummarizeDates(List<DateTime> dates, string format)
    {
        var days = dates.Select(d => d.Date).Distinct().Order().ToList();
        var frequency = DetectFrequency(days);
        var min = dates.Min();
        var max = dates.Max();

        return new DateSummary(min, max, format, frequency, days.Count, CountGaps(days, frequency));
    }

    private static TimeFrequency DetectFrequency(List<DateTime> days)
    {
        if (days.Count < 3)
            return TimeFrequency.Irregular;

        var gaps = days.Zip(days.Skip(1), (a, b) => (b - a).TotalDays).Order().ToList();
        var median = gaps[gaps.Count / 2];

        return median switch
        {
            >= 0.9 and <= 1.5 => TimeFrequency.Daily,
            >= 6 and <= 8 => TimeFrequency.Weekly,
            >= 28 and <= 31 => TimeFrequency.Monthly,
            >= 89 and <= 92 => TimeFrequency.Quarterly,
            >= 365 and <= 366 => TimeFrequency.Yearly,
            _ => TimeFrequency.Irregular
        };
    }

    // Missing periods between the first and last date; SSA needs regular steps, so gaps get filled later.
    private static int CountGaps(List<DateTime> days, TimeFrequency frequency)
    {
        if (frequency == TimeFrequency.Irregular || days.Count == 0)
            return 0;

        var first = days[0];
        var last = days[^1];
        var months = (last.Year - first.Year) * 12 + last.Month - first.Month;

        var (expected, present) = frequency switch
        {
            TimeFrequency.Daily => ((last - first).Days + 1, days.Count),
            TimeFrequency.Weekly => ((last - first).Days / 7 + 1, days.Select(d => (d - first).Days / 7).Distinct().Count()),
            TimeFrequency.Monthly => (months + 1, days.Select(d => d.Year * 12 + d.Month).Distinct().Count()),
            TimeFrequency.Quarterly => (months / 3 + 1, days.Select(d => d.Year * 4 + (d.Month - 1) / 3).Distinct().Count()),
            _ => (last.Year - first.Year + 1, days.Select(d => d.Year).Distinct().Count())
        };

        return Math.Max(0, expected - present);
    }

    private static List<ValueCount> TopValues(List<(int Row, string Value)> values) =>
        values
            .GroupBy(v => v.Value, StringComparer.Ordinal)
            .Select(g => new ValueCount(g.Key, g.Count()))
            .OrderByDescending(v => v.Count)
            .ThenBy(v => v.Value, StringComparer.Ordinal)
            .Take(TopValueCount)
            .ToList();

    // "id", "customer_id", "customerID", "Client Id".
    private static bool LooksLikeIdName(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Equals("id", StringComparison.OrdinalIgnoreCase))
            return true;
        if (trimmed.EndsWith("_id", StringComparison.OrdinalIgnoreCase)
            || trimmed.EndsWith(" id", StringComparison.OrdinalIgnoreCase)
            || trimmed.EndsWith("-id", StringComparison.OrdinalIgnoreCase))
            return true;
        return trimmed.Length > 2
               && (trimmed.EndsWith("ID", StringComparison.Ordinal) || trimmed.EndsWith("Id", StringComparison.Ordinal))
               && char.IsLower(trimmed[^3]);
    }

    private static int CountDuplicateRows(TabularData data)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = 0;
        foreach (var row in data.Rows)
        {
            if (!seen.Add(string.Join('\u001F', row.Select(v => v?.Trim()))))
                duplicates++;
        }

        return duplicates;
    }

    private static List<CorrelationPair> ComputeCorrelations(List<(string Name, double?[] Values)> columns)
    {
        var candidates = columns.Take(MaxCorrelationColumns).ToList();
        var pairs = new List<CorrelationPair>();

        for (var i = 0; i < candidates.Count; i++)
        {
            for (var j = i + 1; j < candidates.Count; j++)
            {
                var r = Pearson(candidates[i].Values, candidates[j].Values);
                if (r is not null)
                    pairs.Add(new CorrelationPair(candidates[i].Name, candidates[j].Name, Math.Round(r.Value, 3)));
            }
        }

        return pairs.OrderByDescending(p => Math.Abs(p.Coefficient)).Take(MaxCorrelations).ToList();
    }

    // Pearson correlation over rows where both values are present.
    private static double? Pearson(double?[] a, double?[] b)
    {
        double sumA = 0, sumB = 0, sumAB = 0, sumA2 = 0, sumB2 = 0;
        var n = 0;

        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] is not { } x || b[i] is not { } y)
                continue;
            n++;
            sumA += x;
            sumB += y;
            sumAB += x * y;
            sumA2 += x * x;
            sumB2 += y * y;
        }

        if (n < 3)
            return null;

        var denominator = Math.Sqrt(n * sumA2 - sumA * sumA) * Math.Sqrt(n * sumB2 - sumB * sumB);
        if (denominator == 0 || !double.IsFinite(denominator))
            return null;

        var r = (n * sumAB - sumA * sumB) / denominator;
        return double.IsFinite(r) ? Math.Clamp(r, -1, 1) : null;
    }

    private static List<QualityIssue> FindIssues(List<ColumnProfile> columns, int rowCount, int duplicateRows)
    {
        var issues = new List<QualityIssue>();

        foreach (var column in columns)
        {
            if (column.MissingRatio >= HighMissingRatio)
                issues.Add(new QualityIssue(QualityIssueType.HighMissing, column.Name, Math.Round(column.MissingRatio, 3)));
            if (column.IsConstant)
                issues.Add(new QualityIssue(QualityIssueType.ConstantColumn, column.Name, 1));
            if (column.IsIdentifier)
                issues.Add(new QualityIssue(QualityIssueType.IdentifierColumn, column.Name, column.DistinctCount));
            if (column.InvalidCount > 0)
                issues.Add(new QualityIssue(QualityIssueType.InvalidValues, column.Name, column.InvalidCount));

            var present = rowCount - column.MissingCount;
            if (column.Numeric is { OutlierCount: > 0 } numeric && numeric.OutlierCount >= OutlierIssueRatio * present)
                issues.Add(new QualityIssue(QualityIssueType.Outliers, column.Name, numeric.OutlierCount));
        }

        if (duplicateRows > 0)
            issues.Add(new QualityIssue(QualityIssueType.DuplicateRows, null, duplicateRows));

        return issues;
    }

    // 40% completeness, 20% validity, 20% unique rows, 20% healthy columns (not constant, under half missing).
    private static double ComputeQualityScore(List<ColumnProfile> columns, TabularData data, int missingCells, int duplicateRows)
    {
        if (data.RowCount == 0 || data.ColumnCount == 0)
            return 0;

        var totalCells = (double)data.RowCount * data.ColumnCount;
        var presentCells = totalCells - missingCells;
        var invalidCells = columns.Sum(c => c.InvalidCount);
        var problemColumns = columns.Count(c => c.IsConstant || c.MissingRatio > 0.5);

        var completeness = presentCells / totalCells;
        var validity = presentCells == 0 ? 0 : 1 - invalidCells / presentCells;
        var uniqueness = 1 - (double)duplicateRows / data.RowCount;
        var columnHealth = 1 - (double)problemColumns / data.ColumnCount;

        return Math.Round(0.4 * completeness + 0.2 * validity + 0.2 * uniqueness + 0.2 * columnHealth, 3);
    }
}
