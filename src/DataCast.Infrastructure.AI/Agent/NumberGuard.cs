using System.Text.RegularExpressions;

namespace DataCast.Infrastructure.AI.Agent;

// Finds numbers in an LLM answer that were not in the facts it was given. Numbers are compared by their digits,
// so "81,3" matches 81.3 and "92.906" or "92 906" match 92906, whichever separators the language uses.
internal static partial class NumberGuard
{
    public static List<string> FindUnverified(string text, string facts)
    {
        var allowed = NumberRegex().Matches(facts).Select(m => Digits(m.Value)).ToHashSet();

        return NumberRegex().Matches(text)
            .Select(m => m.Value)
            .Where(n => !allowed.Contains(Digits(n)) && !IsSmallCount(n))
            .Distinct()
            .ToList();
    }

    private static string Digits(string number) => new(number.Where(char.IsDigit).ToArray());

    // List markers and words like "3 factors" are not results.
    private static bool IsSmallCount(string number) => number.All(char.IsDigit) && int.Parse(number) <= 10;

    // Space-grouped thousands ("92 906") or digits with dot/comma separators ("81,3", "92.906").
    [GeneratedRegex(@"\d{1,3}(?:[  ]\d{3})+(?:[.,]\d+)?|\d+(?:[.,]\d+)*")]
    private static partial Regex NumberRegex();
}
