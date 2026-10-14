using System.Globalization;
using System.Text.RegularExpressions;
using DataCast.Application.Common.Models;

namespace DataCast.Infrastructure.ML.Profiling;

// Parses raw cell text using the dataset's detected format. Shared by profiling and training.
public sealed class ValueParser
{
    private const double FormatMatchThreshold = 0.95;
    private const int DateSampleSize = 200;

    private static readonly HashSet<string> MissingTokens =
        new(StringComparer.OrdinalIgnoreCase) { "", "na", "n/a", "nan", "null", "none", "-", "?", "#n/a" };

    // "po/jo" is Albanian yes/no.
    private static readonly (string True, string False)[] BooleanPairs =
        [("true", "false"), ("yes", "no"), ("y", "n"), ("t", "f"), ("po", "jo")];

    // Day-first formats come before month-first ones, so ambiguous dates read the European way.
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM", "yyyy/MM/dd",
        "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yyyy HH:mm", "dd.MM.yyyy HH:mm:ss",
        "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm", "dd-MM-yyyy",
        "MM/dd/yyyy", "M/d/yyyy", "MM/dd/yyyy HH:mm",
        // Statistical office periods (PxWeb/ASKdata): 2026M08, 2010M1.
        "yyyy'M'M"
    ];

    private readonly NumberFormatInfo _numberFormat;
    private readonly string? _thousandsSeparator;
    private readonly Regex? _groupingRegex;

    public ValueParser(FileFormat format)
    {
        _numberFormat = new NumberFormatInfo
        {
            NumberDecimalSeparator = format.DecimalSeparator,
            NumberGroupSeparator = format.DecimalSeparator == "," ? "." : ","
        };

        if (!string.IsNullOrEmpty(format.ThousandsSeparator))
        {
            _thousandsSeparator = format.ThousandsSeparator;
            var t = Regex.Escape(format.ThousandsSeparator);
            var d = Regex.Escape(format.DecimalSeparator);
            _groupingRegex = new Regex($@"^[+-]?\d{{1,3}}({t}\d{{3}})+({d}\d+)?$", RegexOptions.Compiled);
        }
    }

    public static bool IsMissing(string? value) => value is null || MissingTokens.Contains(value.Trim());

    public bool TryParseNumber(string value, out double result)
    {
        result = 0;
        var text = value.Trim().Replace(" ", string.Empty);

        // Strip thousands separators only when they form real 3-digit groups, so "01.01.1964" stays a date.
        if (_thousandsSeparator is not null && text.Contains(_thousandsSeparator))
        {
            if (!_groupingRegex!.IsMatch(text))
                return false;
            text = text.Replace(_thousandsSeparator, string.Empty);
        }

        const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        return double.TryParse(text, styles, _numberFormat, out result) && double.IsFinite(result);
    }

    public static bool TryParseDate(string value, string format, out DateTime result) =>
        DateTime.TryParseExact(value.Trim(), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);

    // Returns the first format that parses at least 95% of a sample, or null.
    public static string? DetectDateFormat(IReadOnlyList<string> values)
    {
        if (values.Count == 0)
            return null;

        var sample = values.Count <= DateSampleSize
            ? values
            : values.Where((_, i) => i % (values.Count / DateSampleSize) == 0).Take(DateSampleSize).ToList();

        foreach (var format in DateFormats)
        {
            var parsed = sample.Count(v => TryParseDate(v, format, out _));
            if (parsed >= FormatMatchThreshold * sample.Count)
                return format;
        }

        return null;
    }

    // True when the distinct values form one known pair, e.g. {"Yes", "No"} or {"po"}.
    public static bool IsBooleanSet(IEnumerable<string> distinctValues)
    {
        var set = distinctValues.Select(v => v.Trim().ToLowerInvariant()).ToHashSet();
        return set.Count is 1 or 2
               && BooleanPairs.Any(p => set.All(v => v == p.True || v == p.False));
    }
}
