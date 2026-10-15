using System.Text.RegularExpressions;

namespace DataCast.Application.Features.Analyses;

// The unit of a column, read from its name or the file's title ("Shitjet (EUR)", "... sipas MWH ..."). Only explicit
// unit words count; no unit is better than a guessed one.
public static partial class UnitRules
{
    private static readonly (Regex Pattern, string Unit)[] Units =
    [
        (EnergyRegex(), ""),
        (new Regex(@"(?<![\p{L}])(EUR|euro|€)(?![\p{L}])", RegexOptions.IgnoreCase), "EUR"),
        (new Regex(@"(?<![\p{L}])(USD|\$)(?![\p{L}])", RegexOptions.IgnoreCase), "USD"),
        (new Regex(@"%|përqind|percent", RegexOptions.IgnoreCase), "%")
    ];

    // The first text that names a unit wins, so pass the column name before the file title.
    public static string? Detect(params string?[] texts)
    {
        foreach (var text in texts.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            foreach (var (pattern, unit) in Units)
            {
                var match = pattern.Match(text!);
                if (!match.Success)
                    continue;

                // Energy keeps its prefix, written the standard way: MWH -> MWh.
                return unit.Length > 0 ? unit : char.ToUpperInvariant(match.Value[0]) == 'K' ? "kWh" : $"{char.ToUpperInvariant(match.Value[0])}Wh";
            }
        }
        return null;
    }

    [GeneratedRegex(@"(?<![\p{L}])[kKmMgGtT]Wh(?![\p{L}])", RegexOptions.IgnoreCase)]
    private static partial Regex EnergyRegex();
}
