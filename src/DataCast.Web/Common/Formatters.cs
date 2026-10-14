namespace DataCast.Web.Common;

// Display formatting in the current UI culture.
public static class Formatters
{
    public static string FileSize(long bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{bytes / 1024d / 1024d:0.#} MB",
        >= 1024 => $"{bytes / 1024d:0} KB",
        _ => $"{bytes} B"
    };

    // Culture's short date with a 24-hour time, e.g. "14.10.2026 12:11".
    public static string DateTime(DateTime utc)
    {
        var local = utc.ToLocalTime();
        return $"{local:d} {local:HH:mm}";
    }

    // Large values without decimals, small ones with up to two.
    public static string Number(double value) =>
        Math.Abs(value) >= 1000 ? value.ToString("N0") : value.ToString("0.##");
}
