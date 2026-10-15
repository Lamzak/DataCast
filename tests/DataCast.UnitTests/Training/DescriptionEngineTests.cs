using System.Globalization;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Description;
using DataCast.Infrastructure.ML.Profiling;

namespace DataCast.UnitTests.Training;

public class DescriptionEngineTests
{
    private readonly DescriptionEngine _engine = new();
    private readonly DatasetProfiler _profiler = new();

    // "Which month had the lowest sales?": totals per month, kept in time order, plus totals per year.
    [Fact]
    public void Totals_a_numeric_column_per_month_and_year()
    {
        // Two sales a month for two years; month m sells 10 * m twice, so July 2024 is 140 and January 30.
        var rows = new List<string?[]>();
        for (var month = 0; month < 24; month++)
        {
            var date = new DateTime(2023, 1, 1).AddMonths(month);
            var amount = 10 * (date.Month + (date.Year == 2024 ? 1 : 0));
            rows.Add([date.ToString("yyyy-MM-dd"), amount.ToString(CultureInfo.InvariantCulture)]);
            rows.Add([date.ToString("yyyy-MM-dd"), amount.ToString(CultureInfo.InvariantCulture)]);
        }

        var output = Describe(new TabularData(["date", "sales"], rows), new AnalysisPlan
        {
            TaskType = MlTaskType.Description, TargetColumn = "sales", DateColumn = "date", Frequency = TimeFrequency.Monthly
        });

        Assert.Equal(DescriptionMeasure.Sum, output.Measure);
        Assert.Equal(24, output.Values.Count);
        Assert.Equal(new DateTime(2023, 1, 1), output.Values[0].Period);
        Assert.Equal(20, output.Values.MinBy(v => v.Value)!.Value);
        Assert.Equal(new DateTime(2023, 1, 1), output.Values.MinBy(v => v.Value)!.Period);
        Assert.Equal(["2023", "2024"], output.Years.Select(y => y.Label));
        Assert.Equal(2 * 10 * Enumerable.Range(1, 12).Sum(), output.Years[0].Value);
        Assert.Equal(12, output.Years[0].Rows);
        Assert.Equal(48, output.Statistics!.Count);
    }

    // "Average house price by distance to the ocean": means per group, largest first.
    [Fact]
    public void Averages_a_numeric_column_per_group()
    {
        var data = new TabularData(["price", "area"],
            [["100", "inland"], ["200", "inland"], ["500", "ocean"], ["700", "ocean"], ["", "ocean"], ["300", null]]);

        var output = Describe(data, new AnalysisPlan
        {
            TaskType = MlTaskType.Description, TargetColumn = "price", GroupBy = "area", Aggregation = SeriesAggregation.Mean
        });

        Assert.Equal([("ocean", 600.0, 2), ("inland", 150.0, 2)], output.Values.Select(v => (v.Label, v.Value, v.Rows)));
        // Rows without a price or without an area are left out of both the groups and the statistics.
        Assert.Equal(4, output.RowsUsed);
        Assert.Equal(4, output.Statistics!.Count);
    }

    // "Which payment method is most common?": counts per value, most common first.
    [Fact]
    public void Counts_the_values_of_a_category()
    {
        var data = new TabularData(["method"], [["card"], ["cash"], ["card"], ["bank"], ["card"], ["cash"]]);

        var output = Describe(data, new AnalysisPlan { TaskType = MlTaskType.Description, TargetColumn = "method" });

        Assert.Equal(DescriptionMeasure.Count, output.Measure);
        Assert.Equal([("card", 3.0), ("cash", 2.0), ("bank", 1.0)], output.Values.Select(v => (v.Label, v.Value)));
    }

    // "Which contract type has the most churn?": the share of the rarer value of a yes/no column per group.
    [Fact]
    public void Compares_the_share_of_the_rarer_value_across_groups()
    {
        var data = new TabularData(["churn", "contract"],
            [["Yes", "monthly"], ["Yes", "monthly"], ["No", "monthly"], ["No", "yearly"], ["No", "yearly"], ["Yes", "yearly"], ["No", "yearly"], ["No", "two-year"]]);

        var output = Describe(data, new AnalysisPlan { TaskType = MlTaskType.Description, TargetColumn = "churn", GroupBy = "contract" });

        Assert.Equal(DescriptionMeasure.Share, output.Measure);
        Assert.Equal("Yes", output.FocusValue);
        Assert.Equal(["monthly", "yearly", "two-year"], output.Values.Select(v => v.Label));
        Assert.Equal(2 / 3.0, output.Values[0].Value, 6);
        Assert.Equal(0.25, output.Values[1].Value, 6);
    }

    private DescriptionOutput Describe(TabularData data, AnalysisPlan plan)
    {
        var format = new FileFormat();
        var result = _engine.Describe(data, format, _profiler.Profile(data, format), plan);

        Assert.True(result.IsSuccess, result.IsFailure ? result.FirstError!.Code : null);
        Assert.Empty(result.Value.ModelZip);
        Assert.Equal(MlTaskType.Description, result.Value.Result.TaskType);
        return result.Value.Result.Description!;
    }
}
