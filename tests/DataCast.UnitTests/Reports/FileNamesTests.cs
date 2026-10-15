using DataCast.Application.Common;

namespace DataCast.UnitTests.Reports;

public class FileNamesTests
{
    [Theory]
    [InlineData("Konsumi i energjisë Elektrike", "Konsumi-i-energjise-Elektrike")]
    [InlineData("Shitjet: 2024/25", "Shitjet-2024-25")]
    [InlineData("  ", "")]
    [InlineData("Prodhimi Bruto nga Termocentralet dhe Hidrocentralet", "Prodhimi-Bruto-nga-Termocentra")]
    public void Keeps_letters_and_digits_only(string text, string expected) =>
        Assert.Equal(expected, FileNames.Part(text));

    [Fact]
    public void Joins_parts_with_the_local_time_to_the_minute()
    {
        var utc = new DateTime(2026, 10, 15, 19, 9, 30, DateTimeKind.Utc);

        var name = FileNames.Build(".pdf", utc, "DataCast", "kosovo-electricity-monthly", null, "Konsumi i energjisë");

        Assert.Equal($"DataCast-kosovo-electricity-monthly-Konsumi-i-energjise-{utc.ToLocalTime():yyyy-MM-dd-HHmm}.pdf", name);
    }
}
