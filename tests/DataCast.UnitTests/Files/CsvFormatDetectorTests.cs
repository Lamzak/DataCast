using System.Text;
using DataCast.Infrastructure.Files;

namespace DataCast.UnitTests.Files;

public class CsvFormatDetectorTests
{
    [Fact]
    public void Detects_comma_delimiter()
    {
        string[] lines = ["id,name,price", "1,Apple,1.20", "2,Pear,0.95", "3,\"Plum, red\",2.10"];

        Assert.Equal(',', CsvFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Prefers_semicolon_when_commas_are_decimal_separators()
    {
        string[] lines = ["01.01.2024;1.234,56", "01.02.2024;2.345,67", "01.03.2024;3.456,78"];

        Assert.Equal(';', CsvFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Detects_tab_delimiter()
    {
        string[] lines = ["a\tb\tc", "1\t2\t3", "4\t5\t6"];

        Assert.Equal('\t', CsvFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Detects_decimal_comma_with_dot_thousands()
    {
        var (decimalSeparator, thousands) = CsvFormatDetector.DetectNumberFormat(["1.234,56", "12,5", "0,75", "01.01.2024"]);

        Assert.Equal(",", decimalSeparator);
        Assert.Equal(".", thousands);
    }

    [Fact]
    public void Detects_decimal_dot_and_ignores_ambiguous_groups()
    {
        var (decimalSeparator, thousands) = CsvFormatDetector.DetectNumberFormat(["29.85", "1.234", "56.95", "7"]);

        Assert.Equal(".", decimalSeparator);
        Assert.Null(thousands);
    }

    [Fact]
    public void Detects_header_above_numeric_data()
    {
        List<string?[]> rows = [["Month", "Sales"], ["1964-01", "2815"], ["1964-02", "2672"]];

        Assert.True(CsvFormatDetector.DetectHeader(rows));
    }

    [Fact]
    public void Detects_missing_header()
    {
        List<string?[]> rows = [["1", "2.5"], ["2", "3.1"], ["3", "4.0"]];

        Assert.False(CsvFormatDetector.DetectHeader(rows));
    }

    [Fact]
    public void Splits_quoted_fields()
    {
        var fields = CsvFormatDetector.SplitLine("1;\"Prishtinë; Kosovë\";\"say \"\"hi\"\"\"", ';');

        Assert.Equal(["1", "Prishtinë; Kosovë", "say \"hi\""], fields);
    }

    [Fact]
    public void Falls_back_to_windows_1252_for_legacy_exports()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1252).GetBytes("Qyteti;Çmimi\nPrizren;1,50\nGjakovë;2,00");

        var (_, name) = CsvFormatDetector.DetectEncoding(bytes, isTruncated: false);

        Assert.Equal("windows-1252", name);
    }

    [Fact]
    public void Detects_utf8()
    {
        var bytes = Encoding.UTF8.GetBytes("Qyteti;Çmimi\nGjakovë;2,00");

        var (_, name) = CsvFormatDetector.DetectEncoding(bytes, isTruncated: false);

        Assert.Equal("utf-8", name);
    }
}
