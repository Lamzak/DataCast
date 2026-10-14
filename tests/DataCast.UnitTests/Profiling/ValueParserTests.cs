using DataCast.Application.Common.Models;
using DataCast.Infrastructure.ML.Profiling;

namespace DataCast.UnitTests.Profiling;

public class ValueParserTests
{
    private static readonly ValueParser KosovoParser = new(new FileFormat { DecimalSeparator = ",", ThousandsSeparator = "." });
    private static readonly ValueParser InvariantParser = new(new FileFormat());

    [Theory]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("12,5", 12.5)]
    [InlineData("-0,75", -0.75)]
    [InlineData("1.234.567", 1234567)]
    [InlineData("42", 42)]
    public void Parses_kosovo_numbers(string value, double expected)
    {
        Assert.True(KosovoParser.TryParseNumber(value, out var result));
        Assert.Equal(expected, result, 6);
    }

    [Fact]
    public void Does_not_read_dotted_dates_as_numbers()
    {
        Assert.False(KosovoParser.TryParseNumber("01.01.1964", out _));
    }

    [Theory]
    [InlineData("29.85", 29.85)]
    [InlineData("1e3", 1000)]
    public void Parses_invariant_numbers(string value, double expected)
    {
        Assert.True(InvariantParser.TryParseNumber(value, out var result));
        Assert.Equal(expected, result, 6);
    }

    [Theory]
    [InlineData("1,5")]
    [InlineData("abc")]
    public void Rejects_values_in_the_wrong_format(string value)
    {
        Assert.False(InvariantParser.TryParseNumber(value, out _));
    }

    [Theory]
    [InlineData(new[] { "01.01.1964", "01.02.1964", "15.03.1964" }, "dd.MM.yyyy")]
    [InlineData(new[] { "1949-01", "1949-02", "1949-03" }, "yyyy-MM")]
    [InlineData(new[] { "1959-01-01", "1959-01-02" }, "yyyy-MM-dd")]
    [InlineData(new[] { "03/04/2024", "25/04/2024" }, "dd/MM/yyyy")]
    [InlineData(new[] { "04/25/2024", "12/31/2024" }, "MM/dd/yyyy")]
    public void Detects_date_formats(string[] values, string expected)
    {
        Assert.Equal(expected, ValueParser.DetectDateFormat(values));
    }

    [Fact]
    public void Does_not_treat_numbers_as_dates()
    {
        Assert.Null(ValueParser.DetectDateFormat(["2815", "2672", "1964"]));
    }

    [Theory]
    [InlineData(new[] { "Yes", "No" }, true)]
    [InlineData(new[] { "po", "jo" }, true)]
    [InlineData(new[] { "TRUE" }, true)]
    [InlineData(new[] { "yes", "maybe" }, false)]
    [InlineData(new[] { "0", "1" }, false)]
    public void Recognises_boolean_sets(string[] values, bool expected)
    {
        Assert.Equal(expected, ValueParser.IsBooleanSet(values));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("NA")]
    [InlineData("n/a")]
    [InlineData("null")]
    public void Recognises_missing_values(string? value)
    {
        Assert.True(ValueParser.IsMissing(value));
    }
}
