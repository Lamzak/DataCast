using System.Text;
using DataCast.Application.Features.Predictions;

namespace DataCast.UnitTests.Predictions;

public class PredictionCsvWriterTests
{
    [Fact]
    public void Quotes_values_with_delimiters_quotes_and_line_breaks()
    {
        var bytes = PredictionCsvWriter.Write(
            ["Emri", "Shënim", "Parashikimi"],
            [["Arta", "po; jo", "Po"], ["Blerim", "thotë \"mirë\"", null], ["Drita", "rreshti\nri", "Jo"]],
            ";");

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        Assert.Equal(
            "Emri;Shënim;Parashikimi" + Environment.NewLine +
            "Arta;\"po; jo\";Po" + Environment.NewLine +
            "Blerim;\"thotë \"\"mirë\"\"\";" + Environment.NewLine +
            "Drita;\"rreshti\nri\";Jo" + Environment.NewLine,
            Encoding.UTF8.GetString(bytes[3..]));
    }
}
