using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;

namespace DataCast.UnitTests.Analyses;

public class TimeSeriesRulesTests
{
    [Theory]
    [InlineData("2024-05-17", TimeFrequency.Daily, "2024-05-17")]
    [InlineData("2024-05-17", TimeFrequency.Weekly, "2024-05-13")]
    [InlineData("2024-05-17", TimeFrequency.Monthly, "2024-05-01")]
    [InlineData("2024-05-17", TimeFrequency.Quarterly, "2024-04-01")]
    [InlineData("2024-05-17", TimeFrequency.Yearly, "2024-01-01")]
    public void Finds_the_start_of_a_period(string date, TimeFrequency frequency, string expected)
    {
        Assert.Equal(DateTime.Parse(expected), TimeSeriesRules.PeriodStart(DateTime.Parse(date), frequency));
    }

    [Theory]
    [InlineData("2022-01-01", "2026-07-01", TimeFrequency.Monthly, 55)]
    [InlineData("2022-01-15", "2022-12-31", TimeFrequency.Quarterly, 4)]
    [InlineData("1959-01-01", "1959-12-31", TimeFrequency.Daily, 365)]
    [InlineData("2020-03-01", "2024-01-01", TimeFrequency.Yearly, 5)]
    public void Counts_periods_inclusively(string first, string last, TimeFrequency frequency, int expected)
    {
        Assert.Equal(expected, TimeSeriesRules.PeriodCount(DateTime.Parse(first), DateTime.Parse(last), frequency));
    }

    [Fact]
    public void Monthly_series_need_two_years()
    {
        Assert.Equal(24, TimeSeriesRules.MinPeriods(TimeFrequency.Monthly));
        Assert.Equal(12, TimeSeriesRules.SuggestHorizon(TimeFrequency.Monthly));
    }
}
