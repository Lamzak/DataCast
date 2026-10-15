namespace DataCast.Application.Common;

// Download names that say what is inside and stay distinct per analysis, e.g.
// "DataCast-kosovo-electricity-monthly-Konsumi-i-energjise-2026-10-15-2109.pdf".
public static class FileNames
{
    private const int MaxPartLength = 30;

    // Letters and digits kept (accents dropped for older file systems), everything else becomes one dash.
    public static string Part(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var plain = new string(text.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-')
            .ToArray());
        var collapsed = string.Join('-', plain.Split('-', StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= MaxPartLength ? collapsed : collapsed[..MaxPartLength].TrimEnd('-');
    }

    // Parts joined with dashes, empty ones skipped, then the local time to the minute.
    public static string Build(string extension, DateTime utc, params string?[] parts) =>
        string.Join('-', parts.Select(Part).Where(p => p.Length > 0).Append($"{utc.ToLocalTime():yyyy-MM-dd-HHmm}")) + extension;
}
