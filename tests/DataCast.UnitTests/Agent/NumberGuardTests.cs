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
}
