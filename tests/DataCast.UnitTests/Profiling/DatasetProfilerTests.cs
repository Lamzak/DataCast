using DataCast.Application.Common.Models;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.ML.Profiling;

namespace DataCast.UnitTests.Profiling;

public class DatasetProfilerTests
{
    private readonly DatasetProfiler _profiler = new();

    [Fact]
    public void Infers_column_types()
    {
        var data = Table(
            ["customerId", "city", "active", "joined", "spend", "note"],
            Enumerable.Range(1, 60).Select(i => new[]
            {
                $"C{i:000}",
                i % 3 == 0 ? "Prishtinë" : "Prizren",
                i % 2 == 0 ? "po" : "jo",
                $"2024-{(i % 12) + 1:00}-01",
                (i * 10.5).ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"free text number {i}"
            }));

        var profile = _profiler.Profile(data, new FileFormat());

        Assert.Equal(ColumnDataType.Text, Column(profile, "customerId").DataType);
        Assert.True(Column(profile, "customerId").IsIdentifier);
        Assert.Equal(ColumnDataType.Categorical, Column(profile, "city").DataType);
        Assert.Equal(ColumnDataType.Boolean, Column(profile, "active").DataType);
        Assert.Equal(ColumnDataType.DateTime, Column(profile, "joined").DataType);
        Assert.Equal(ColumnDataType.Numeric, Column(profile, "spend").DataType);
        Assert.Equal(ColumnDataType.Text, Column(profile, "note").DataType);
        Assert.Null(Column(profile, "note").TopValues);
    }

    [Fact]
    public void Computes_numeric_summary_and_outliers()
    {
        var data = Table(["value"], new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "100" }.Select(v => new[] { v }));

        var numeric = Column(_profiler.Profile(data, new FileFormat()), "value").Numeric!;

        Assert.Equal(1, numeric.Min);
        Assert.Equal(100, numeric.Max);
        Assert.Equal(14.5, numeric.Mean, 6);
        Assert.Equal(5.5, numeric.Median, 6);
        Assert.Equal(1, numeric.OutlierCount);
        Assert.True(numeric.IsInteger);
    }

    [Fact]
    public void Detects_monthly_series_with_a_gap()
    {
        var months = new[] { "2023-01", "2023-02", "2023-03", "2023-05", "2023-06" };
        var data = Table(["month", "sales"], months.Select((m, i) => new[] { m, (100 + i).ToString() }));

        var date = Column(_profiler.Profile(data, new FileFormat()), "month").Date!;

        Assert.Equal(TimeFrequency.Monthly, date.Frequency);
        Assert.Equal(5, date.PeriodCount);
        Assert.Equal(1, date.GapCount);
    }

    [Fact]
    public void Counts_missing_values_and_flags_issues()
    {
        var data = Table(
            ["a", "b", "constant"],
            [["1", "", "x"], ["2", "NA", "x"], ["3", "5", "x"], ["3", "5", "x"]]);

        var profile = _profiler.Profile(data, new FileFormat());

        Assert.Equal(2, Column(profile, "b").MissingCount);
        Assert.Equal(2, profile.MissingCells);
        Assert.Equal(1, profile.DuplicateRows);
        Assert.Contains(profile.Issues, i => i.Type == QualityIssueType.HighMissing && i.Column == "b");
        Assert.Contains(profile.Issues, i => i.Type == QualityIssueType.ConstantColumn && i.Column == "constant");
        Assert.Contains(profile.Issues, i => i.Type == QualityIssueType.DuplicateRows);
        Assert.InRange(profile.QualityScore, 0, 1);
    }

    [Fact]
    public void Finds_strong_correlations()
    {
        var data = Table(["x", "y", "z"], Enumerable.Range(1, 20).Select(i => new[] { $"{i}", $"{i * 2 + 1}", $"{(i % 2 == 0 ? 5 : 7)}" }));

        var profile = _profiler.Profile(data, new FileFormat());

        var top = profile.Correlations[0];
        Assert.Equal(("x", "y"), (top.ColumnA, top.ColumnB));
        Assert.Equal(1, top.Coefficient, 3);
    }

    [Fact]
    public void Clean_data_scores_perfectly()
    {
        var data = Table(["a", "b"], Enumerable.Range(1, 10).Select(i => new[] { $"{i}", $"{i % 3}" }));

        Assert.Equal(1, _profiler.Profile(data, new FileFormat()).QualityScore);
    }

    private static TabularData Table(string[] headers, IEnumerable<string[]> rows) =>
        new(headers, rows.Select(r => (string?[])r).ToList());

    private static ColumnProfile Column(DatasetProfile profile, string name) =>
        profile.Columns.Single(c => c.Name == name);
}
