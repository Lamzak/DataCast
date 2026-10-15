using DataCast.Application.Common.Models;

namespace DataCast.Application.Features.Analyses;

// Calendar rules for forecasting: periods, seasons and sensible defaults.
public static class TimeSeriesRules
{
    public const int MaxHorizon = 60;

    // Forecasting methods, stored as TrainingResult.BestTrainer.
    public const string SsaMethod = "SSA";
    public const string SeasonalNaiveMethod = "SeasonalNaive";

    public static readonly TimeFrequency[] Frequencies =
        [TimeFrequency.Daily, TimeFrequency.Weekly, TimeFrequency.Monthly, TimeFrequency.Quarterly, TimeFrequency.Yearly];

    // Periods in one seasonal cycle: a week of days, a year of weeks, months or quarters.
    public static int SeasonLength(TimeFrequency frequency) => frequency switch
    {
        TimeFrequency.Daily => 7,
        TimeFrequency.Weekly => 52,
        TimeFrequency.Monthly => 12,
        TimeFrequency.Quarterly => 4,
        _ => 1
    };

    // SSA needs at least two full seasonal cycles.
    public static int MinPeriods(TimeFrequency frequency) => Math.Max(2 * SeasonLength(frequency), 10);

    public static int SuggestHorizon(TimeFrequency frequency) => frequency switch
    {
        TimeFrequency.Daily => 30,
        TimeFrequency.Weekly => 12,
        TimeFrequency.Quarterly => 4,
        TimeFrequency.Yearly => 3,
        _ => 12
    };

    // Transactions on irregular dates are totalled per month by default.
    public static TimeFrequency SuggestFrequency(DateSummary date) =>
        date.Frequency == TimeFrequency.Irregular ? TimeFrequency.Monthly : date.Frequency;

    public static DateTime PeriodStart(DateTime date, TimeFrequency frequency) => frequency switch
    {
        TimeFrequency.Daily => date.Date,
        TimeFrequency.Weekly => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        TimeFrequency.Monthly => new DateTime(date.Year, date.Month, 1),
        TimeFrequency.Quarterly => new DateTime(date.Year, (date.Month - 1) / 3 * 3 + 1, 1),
        _ => new DateTime(date.Year, 1, 1)
    };

    public static DateTime NextPeriod(DateTime period, TimeFrequency frequency) => frequency switch
    {
        TimeFrequency.Daily => period.AddDays(1),
        TimeFrequency.Weekly => period.AddDays(7),
        TimeFrequency.Monthly => period.AddMonths(1),
        TimeFrequency.Quarterly => period.AddMonths(3),
        _ => period.AddYears(1)
    };

    // Number of periods from the first to the last date, inclusive.
    public static int PeriodCount(DateTime first, DateTime last, TimeFrequency frequency)
    {
        var start = PeriodStart(first, frequency);
        var end = PeriodStart(last, frequency);
        var months = (end.Year - start.Year) * 12 + end.Month - start.Month;

        return frequency switch
        {
            TimeFrequency.Daily => (end - start).Days + 1,
            TimeFrequency.Weekly => (end - start).Days / 7 + 1,
            TimeFrequency.Monthly => months + 1,
            TimeFrequency.Quarterly => months / 3 + 1,
            _ => end.Year - start.Year + 1
        };
    }
}
