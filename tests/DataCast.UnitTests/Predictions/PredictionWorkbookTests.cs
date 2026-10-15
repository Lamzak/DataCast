using ClosedXML.Excel;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Infrastructure.ML.Export;

namespace DataCast.UnitTests.Predictions;

public class PredictionWorkbookTests
{
    [Fact]
    public void Writes_numbers_as_numbers_and_highlights_the_predictions()
    {
        var data = new TabularData(["Kodi", "Shuma", "Qyteti"], [["00123", "1.234,5", "Prishtinë"], ["00124", "", "Prizren"]]);
        var format = new FileFormat { DecimalSeparator = ",", ThousandsSeparator = "." };

        var bytes = new PredictionWorkbook().Write(data, format, ["Parashikimi", "Probabiliteti"], [new RowPrediction("Po", 0.83), new RowPrediction("Jo", 0.1)]);

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        var sheet = workbook.Worksheet(1);
        Assert.Equal(["Kodi", "Shuma", "Qyteti", "Parashikimi", "Probabiliteti"], sheet.Row(1).CellsUsed().Select(c => c.GetString()));
        Assert.Equal("00123", sheet.Cell(2, 1).GetString());
        Assert.Equal(1234.5, sheet.Cell(2, 2).GetDouble());
        Assert.True(sheet.Cell(3, 2).IsEmpty());
        Assert.Equal("Po", sheet.Cell(2, 4).GetString());
        Assert.Equal(0.83, sheet.Cell(2, 5).GetDouble());
        Assert.Equal("0.0%", sheet.Cell(2, 5).Style.NumberFormat.Format);
        Assert.True(sheet.Cell(1, 1).Style.Font.Bold);
        Assert.NotEqual(sheet.Cell(2, 1).Style.Fill.BackgroundColor, sheet.Cell(2, 4).Style.Fill.BackgroundColor);
    }
}
