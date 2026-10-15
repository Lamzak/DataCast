using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Profiling;

namespace DataCast.Infrastructure.ML.Description;

// Questions about the data as it is, computed in C#: per period (DateColumn), per group (GroupBy) or for the whole
// column. Numbers are summed or averaged; categories are counted, or compared across groups by the share of one value.
internal sealed class DescriptionEngine : IDescriptionEngine
{
    public Result<TrainedModel> Describe(TabularData data, FileFormat format, DatasetProfile profile, AnalysisPlan plan)
    {
        var target = profile.Columns.Single(c => c.Name == plan.TargetColumn);
        var targetIndex = IndexOf(data, plan.TargetColumn);
        var parser = new ValueParser(format);
        var keyOf = KeyReader(data, profile, plan);

        var output = target.DataType == ColumnDataType.Numeric
            ? DescribeNumbers(data, plan, targetIndex, parser, keyOf)
            : DescribeCategories(data, plan, targetIndex, keyOf, target.DistinctCount);
        if (output is null || output.RowsUsed == 0)
            return AnalysisErrors.NoUsableRows;

        var result = new TrainingResult
        {
            TaskType = MlTaskType.Description,
            BestTrainer = nameof(MlTaskType.Description),
            TrainRows = output.RowsUsed,
            Unit = target.DataType == ColumnDataType.Numeric ? UnitRules.Detect(plan.TargetColumn, data.Title) : null,
            Source = data.Title,
            Description = output with
            {
                DateColumn = plan.DateColumn,
                Frequency = plan.DateColumn is null ? null : Frequency(plan),
                GroupBy = plan.DateColumn is null ? plan.GroupBy : null
            }
        };

        // Nothing is trained, so there is no model file.
        return new TrainedModel(result, []);
    }

    private static DescriptionOutput? DescribeNumbers(
        TabularData data, AnalysisPlan plan, int targetIndex, ValueParser parser, Func<string?[], Key?> keyOf)
    {
        var rows = new List<(Key? Key, double Value)>();
        foreach (var row in data.Rows)
        {
            if (ValueParser.IsMissing(row[targetIndex]) || !parser.TryParseNumber(row[targetIndex]!, out var value))
                continue;

            var key = keyOf(row);
            if (key is null && (plan.DateColumn is not null || plan.GroupBy is not null))
                continue;
            rows.Add((key, value));
        }
        if (rows.Count == 0)
            return null;

        var all = rows.Select(r => r.Value).Order().ToList();
        var statistics = new ColumnStatistics(all.Count, all.Sum(), all.Average(), Median(all), all[0], all[^1]);
        var measure = plan.Aggregation == SeriesAggregation.Mean ? DescriptionMeasure.Mean : DescriptionMeasure.Sum;
        double Aggregate(IEnumerable<double> values) => measure == DescriptionMeasure.Mean ? values.Average() : values.Sum();

        var values = rows.Where(r => r.Key is not null)
            .GroupBy(r => r.Key!)
            .Select(g => new DescribedValue(g.Key.Label, Aggregate(g.Select(r => r.Value)), g.Count(), g.Key.Period))
            .ToList();

        return new DescriptionOutput
        {
            Measure = measure,
            Statistics = statistics,
            Values = Order(values, plan),
            Years = plan.DateColumn is null ? [] : Years(values, plan, measure),
            RowsUsed = rows.Count
        };
    }

    private static DescriptionOutput? DescribeCategories(
        TabularData data, AnalysisPlan plan, int targetIndex, Func<string?[], Key?> keyOf, int distinctCount)
    {
        var rows = data.Rows
            .Where(r => !ValueParser.IsMissing(r[targetIndex]))
            .Select(r => (Key: keyOf(r), Value: r[targetIndex]!.Trim()))
            .ToList();
        if (rows.Count == 0)
            return null;

        // Whole column: how often each value occurs.
        if (plan.DateColumn is null && plan.GroupBy is null)
        {
            var counts = rows.GroupBy(r => r.Value)
                .Select(g => new DescribedValue(g.Key, g.Count(), g.Count()))
                .OrderByDescending(v => v.Value)
                .ToList();
            return new DescriptionOutput { Measure = DescriptionMeasure.Count, Values = counts, RowsUsed = rows.Count };
        }

        // Across groups or periods: the share of one value, the rarer one for yes/no columns (e.g. Churn = Yes).
        var overall = rows.GroupBy(r => r.Value).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        var focus = distinctCount == 2 && overall.Count == 2 ? overall[^1] : overall[0];
        var keyed = rows.Where(r => r.Key is not null).ToList();
        var shares = keyed.GroupBy(r => r.Key!)
            .Select(g => new DescribedValue(g.Key.Label, g.Count(r => r.Value == focus) / (double)g.Count(), g.Count(), g.Key.Period))
            .ToList();

        return new DescriptionOutput
        {
            Measure = DescriptionMeasure.Share,
            FocusValue = focus,
            Values = Order(shares, plan),
            RowsUsed = keyed.Count
        };
    }

    // Periods stay in time order (for the chart); groups and values are ranked, largest first.
    private static List<DescribedValue> Order(List<DescribedValue> values, AnalysisPlan plan) =>
        plan.DateColumn is not null
            ? values.OrderBy(v => v.Period).ToList()
            : values.OrderByDescending(v => v.Value).ToList();

    // The same measure per calendar year, from the period values; Rows counts the periods, so partial years show.
    private static List<DescribedValue> Years(List<DescribedValue> periods, AnalysisPlan plan, DescriptionMeasure measure)
    {
        if (Frequency(plan) == TimeFrequency.Yearly)
            return [];

        return periods.GroupBy(p => p.Period!.Value.Year)
            .OrderBy(g => g.Key)
            .Select(g => new DescribedValue(
                g.Key.ToString(),
                measure == DescriptionMeasure.Mean ? g.Average(p => p.Value) : g.Sum(p => p.Value),
                g.Count(),
                new DateTime(g.Key, 1, 1)))
            .ToList();
    }

    // The period of a row (DateColumn), its group (GroupBy) or null when the row has neither or it is missing.
    private static Func<string?[], Key?> KeyReader(TabularData data, DatasetProfile profile, AnalysisPlan plan)
    {
        if (plan.DateColumn is { } dateColumn)
        {
            var index = IndexOf(data, dateColumn);
            var dateFormat = profile.Columns.Single(c => c.Name == dateColumn).Date!.Format;
            var frequency = Frequency(plan);
            return row =>
            {
                if (ValueParser.IsMissing(row[index]) || !ValueParser.TryParseDate(row[index]!, dateFormat, out var date))
                    return null;
                var period = TimeSeriesRules.PeriodStart(date, frequency);
                return new Key(period.ToString("yyyy-MM-dd"), period);
            };
        }

        if (plan.GroupBy is { } groupBy)
        {
            var index = IndexOf(data, groupBy);
            return row => ValueParser.IsMissing(row[index]) ? null : new Key(row[index]!.Trim(), null);
        }

        return _ => null;
    }

    private static TimeFrequency Frequency(AnalysisPlan plan) => plan.Frequency ?? TimeFrequency.Monthly;

    private static double Median(List<double> sorted) =>
        sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;

    private static int IndexOf(TabularData data, string column) =>
        data.Headers.Select((name, index) => (name, index)).Single(h => h.name == column).index;

    private sealed record Key(string Label, DateTime? Period);
}
