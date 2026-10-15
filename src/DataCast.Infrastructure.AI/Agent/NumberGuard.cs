using System.Globalization;
using System.Text.RegularExpressions;

namespace DataCast.Infrastructure.AI.Agent;

// Finds numbers in an LLM answer that were not in the facts it was given. Numbers are compared by value, reading
// separators either way, so "81,3" matches 81.3 and "92.906" or "92 906" match 92906, but "81.8" does not match 8.18.
internal static partial class NumberGuard
{
    public static List<string> FindUnverified(string text, string facts)
    {
        var allowed = NumberRegex().Matches(facts).SelectMany(m => Values(m.Value)).ToHashSet();

        return NumberRegex().Matches(text)
            .Select(m => m.Value)
            .Where(n => !Values(n).Any(allowed.Contains) && !IsSmallCount(n))
            .Distinct()
            .ToList();
    }

    // The values a written number can mean: "92.906" is 92.906 or 92906, "1.234,5" is 1234.5.
    internal static IEnumerable<decimal> Values(string number)
    {
        var compact = SpaceRegex().Replace(number, string.Empty);
        var separators = compact.Where(c => c is '.' or ',').ToList();

        if (separators.Count == 0 || compact.Length != number.Length)
        {
            // Space grouping already marks thousands, so a remaining separator is the decimal point.
            yield return Parse(compact.Replace(',', '.'));
            yield break;
        }

        if (separators.Distinct().Count() > 1)
        {
            // Mixed: the last separator is the decimal point.
            var last = compact.LastIndexOfAny(['.', ',']);
            yield return Parse(Digits(compact[..last]) + "." + compact[(last + 1)..]);
            yield break;
        }

        var groups = compact.Split(separators[0]);
        if (groups.Length == 2)
            yield return Parse(groups[0] + "." + groups[1]);
        if (groups.Skip(1).All(g => g.Length == 3))
            yield return Parse(string.Concat(groups));
    }

    private static decimal Parse(string value) =>
        decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result) ? result : -1;

    private static string Digits(string number) => new(number.Where(char.IsDigit).ToArray());

    // List markers and words like "3 factors" are not results.
    private static bool IsSmallCount(string number) => number.All(char.IsDigit) && int.Parse(number) <= 10;

    // Space-grouped thousands ("92 906") or digits with dot/comma separators ("81,3", "92.906").
    [GeneratedRegex(@"\d{1,3}(?:[  ]\d{3})+(?:[.,]\d+)?|\d+(?:[.,]\d+)*")]
    private static partial Regex NumberRegex();

    [GeneratedRegex(@"[  ]")]
    private static partial Regex SpaceRegex();
}
