using System.Text;
using DataCast.Infrastructure.Files;

namespace DataCast.UnitTests.Files;

public class TableFormatDetectorTests
{
    [Fact]
    public void Detects_comma_delimiter()
    {
        string[] lines = ["id,name,price", "1,Apple,1.20", "2,Pear,0.95", "3,\"Plum, red\",2.10"];

        Assert.Equal(',', TableFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Prefers_semicolon_when_commas_are_decimal_separators()
    {
        string[] lines = ["01.01.2024;1.234,56", "01.02.2024;2.345,67", "01.03.2024;3.456,78"];

        Assert.Equal(';', TableFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Detects_tab_delimiter()
    {
        string[] lines = ["a\tb\tc", "1\t2\t3", "4\t5\t6"];

        Assert.Equal('\t', TableFormatDetector.DetectDelimiter(lines));
    }

    [Fact]
    public void Detects_decimal_comma_with_dot_thousands()
    {
        var (decimalSeparator, thousands) = TableFormatDetector.DetectNumberFormat(["1.234,56", "12,5", "0,75", "01.01.2024"]);

        Assert.Equal(",", decimalSeparator);
        Assert.Equal(".", thousands);
    }

    [Fact]
    public void Detects_decimal_dot_and_ignores_ambiguous_groups()
    {
        var (decimalSeparator, thousands) = TableFormatDetector.DetectNumberFormat(["29.85", "1.234", "56.95", "7"]);

        Assert.Equal(".", decimalSeparator);
        Assert.Null(thousands);
    }

    [Fact]
    public void Detects_header_above_numeric_data()
    {
        List<string?[]> rows = [["Month", "Sales"], ["1964-01", "2815"], ["1964-02", "2672"]];

        Assert.True(TableFormatDetector.DetectHeader(rows));
    }

    [Fact]
    public void Detects_missing_header()
    {
        List<string?[]> rows = [["1", "2.5"], ["2", "3.1"], ["3", "4.0"]];

        Assert.False(TableFormatDetector.DetectHeader(rows));
    }

    [Fact]
    public void Plain_table_has_header_and_no_skipped_rows()
    {
        List<string?[]> rows = [["city", "sales"], ["Prizren", "10"], ["Peja", "12"], ["Gjilan", "9"]];

        Assert.Equal(new TableLayout(0, true, false), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Skips_title_rows_above_the_table()
    {
        List<string?[]> rows =
        [
            ["Qarkullimi i mallrave sipas muajit", null, null],
            [null, "Eksportet", "Importet"],
            ["2026M08", "100530", "668516"],
            ["2026M07", "104784", "720479"],
            ["2026M06", "101972", "680315"]
        ];

        Assert.Equal(new TableLayout(1, true, false), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Keeps_the_last_of_stacked_header_rows()
    {
        List<string?[]> rows =
        [
            [null, "X1", "X2", "Y"],
            ["ID", "LIMIT_BAL", "AGE", "default"],
            ["1", "20000", "24", "1"],
            ["2", "120000", "26", "0"],
            ["3", "90000", "34", "0"]
        ];

        Assert.Equal(new TableLayout(1, true, false), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Rotates_tables_with_periods_across_the_columns()
    {
        List<string?[]> rows =
        [
            ["Prodhimi sipas MWH dhe muajit", null, null, null],
            [null, "2026M07", "2026M06", "2026M05"],
            ["Termocentralet", "386.257", "371.835", "178.476"],
            ["Hidrocentralet", "14.12", "32.832", "49.224"]
        ];

        Assert.Equal(new TableLayout(1, true, true), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Treats_a_run_of_years_as_a_header()
    {
        List<string?[]> rows = [["Komuna", "2021", "2022", "2023"], ["Prishtinë", "10", "11", "12"], ["Prizren", "7", "8", "9"]];

        Assert.Equal(new TableLayout(0, true, true), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Numeric_first_row_means_no_header()
    {
        List<string?[]> rows = [["1", "2.5"], ["2", "3.1"], ["3", "4.0"]];

        Assert.Equal(new TableLayout(0, false, false), TableFormatDetector.DetectLayout(rows));
    }

    [Fact]
    public void Splits_quoted_fields()
    {
        var fields = TableFormatDetector.SplitLine("1;\"Prishtinë; Kosovë\";\"say \"\"hi\"\"\"", ';');

        Assert.Equal(["1", "Prishtinë; Kosovë", "say \"hi\""], fields);
    }

    [Fact]
    public void Falls_back_to_windows_1252_for_legacy_exports()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1252).GetBytes("Qyteti;Çmimi\nPrizren;1,50\nGjakovë;2,00");

        var (_, name) = TableFormatDetector.DetectEncoding(bytes, isTruncated: false);

        Assert.Equal("windows-1252", name);
    }

    [Fact]
    public void Detects_utf8()
    {
        var bytes = Encoding.UTF8.GetBytes("Qyteti;Çmimi\nGjakovë;2,00");

        var (_, name) = TableFormatDetector.DetectEncoding(bytes, isTruncated: false);

        Assert.Equal("utf-8", name);
    }

    // ASK exports put the topic and unit in a title row above the table; stacked header rows are not titles.
    [Fact]
    public void Reads_the_title_rows_above_the_table()
    {
        List<string?[]> rows =
        [
            ["Prodhimi dhe konsumi i energjisë elektrike sipas MWH dhe Viti/muaji", null, null],
            [null, "Amvisnia", "Industri"],
            ["2026M07", "350", "80"]
        ];

        Assert.Equal("Prodhimi dhe konsumi i energjisë elektrike sipas MWH dhe Viti/muaji", TableFormatDetector.Title(rows, skipRows: 1));
        Assert.Null(TableFormatDetector.Title(rows, skipRows: 0));
    }
}