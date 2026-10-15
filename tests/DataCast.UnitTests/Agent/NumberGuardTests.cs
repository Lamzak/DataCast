using DataCast.Infrastructure.AI.Agent;

namespace DataCast.UnitTests.Agent;

public class NumberGuardTests
{
    private const string Facts = "Accuracy: 81.3% (baseline 74.2%). Forecast for 2026-09-01: 92906 (likely range 80930 to 104883).";

    [Theory]
    [InlineData("Saktësia është 81,3%.")]
    [InlineData("Parashikimi për shtator 2026 është 92.906.")]
    [InlineData("Parashikimi është 92 906, ndërmjet 80 930 dhe 104 883.")]
    [InlineData("Accuracy is 81.3%, against 74.2% for the baseline.")]
    [InlineData("Tre faktorë, 3 hapa, 10 ditë.")]
    public void Accepts_numbers_from_the_facts_in_any_notation(string text)
    {
        Assert.Empty(NumberGuard.FindUnverified(text, Facts));
    }

    [Fact]
    public void Flags_invented_numbers()
    {
        Assert.Equal(["85%".TrimEnd('%'), "12"], NumberGuard.FindUnverified("Saktësia 85% dhe 12 muaj.", Facts));
    }

    // gemma3:4b turned a mean error of 8.18 into "81.8% of predictions are correct"; same digits, other value.
    [Fact]
    public void Flags_numbers_with_the_same_digits_but_another_value()
    {
        Assert.Equal(["81.8"], NumberGuard.FindUnverified("Rreth 81.8% e parashikimeve janë të sakta.", "Mean error: 8.18 (baseline 26.7)."));
    }

    [Theory]
    [InlineData("92.906", new[] { 92.906, 92906 })]
    [InlineData("81,3", new[] { 81.3 })]
    [InlineData("1.234.567", new[] { 1234567.0 })]
    [InlineData("1.234,5", new[] { 1234.5 })]
    [InlineData("1,234.5", new[] { 1234.5 })]
    [InlineData("92 906,5", new[] { 92906.5 })]
    public void Reads_separators_either_way(string number, double[] expected)
    {
        Assert.Equal(expected.Select(v => (decimal)v), NumberGuard.Values(number));
    }
}
