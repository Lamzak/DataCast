using System.Globalization;
using ClosedXML.Excel;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Infrastructure.ML.Profiling;

namespace DataCast.Infrastructure.ML.Export;

// An Excel file instead of CSV, so it opens correctly whatever the computer's list separator: numbers are real
// numbers (read with the upload's own number format), the header is bold and filterable, and the added
// prediction columns are highlighted.
internal sealed class PredictionWorkbook : IPredictionWorkbook
{
    private const int RowsMeasuredForWidth = 200;
    private const double MaxColumnWidth = 40;
    private static readonly XLColor PredictionFill = XLColor.FromHtml("#EEF2FF");

    public byte[] Write(TabularData data, FileFormat format, IReadOnlyList<string> addedHeaders, IReadOnlyList<RowPrediction> scored)
    {
        var parser = new ValueParser(format);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("DataCast");

        var headers = data.Headers.Concat(addedHeaders).ToList();
        for (var c = 0; c < headers.Count; c++)
            sheet.Cell(1, c + 1).Value = headers[c];

        for (var r = 0; r < data.RowCount; r++)
        {
            var row = data.Rows[r];
            for (var c = 0; c < row.Length; c++)
                sheet.Cell(r + 2, c + 1).Value = CellValue(row[c], parser);

            // Predicted amounts come from the model in invariant format ("37206.17"), not the upload's ("37.206,17").
            var first = data.ColumnCount + 1;
            sheet.Cell(r + 2, first).Value = double.TryParse(scored[r].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount)
                ? amount
                : scored[r].Value;
            if (addedHeaders.Count > 1 && scored[r].Probability is { } probability)
                sheet.Cell(r + 2, first + 1).Value = probability;
        }

        var header = sheet.Row(1);
        header.Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, data.RowCount + 1, headers.Count).SetAutoFilter();

        var added = sheet.Range(1, data.ColumnCount + 1, data.RowCount + 1, headers.Count);
        added.Style.Fill.BackgroundColor = PredictionFill;
        if (addedHeaders.Count > 1)
            sheet.Column(headers.Count).Style.NumberFormat.Format = "0.0%";

        foreach (var column in sheet.ColumnsUsed())
        {
            column.AdjustToContents(1, RowsMeasuredForWidth + 1);
            column.Width = Math.Min(column.Width, MaxColumnWidth);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    // Numbers become numbers; everything else stays text, including codes with leading zeros like "00123".
    private static XLCellValue CellValue(string? text, ValueParser parser)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Blank.Value;

        var trimmed = text.Trim();
        var leadingZero = trimmed.Length > 1 && trimmed[0] == '0' && char.IsDigit(trimmed[1]);
        return !leadingZero && parser.TryParseNumber(trimmed, out var number) ? number : trimmed;
    }
}
