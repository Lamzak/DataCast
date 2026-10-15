using DataCast.Application.Common.Models;
using DataCast.Application.Features.Predictions.Commands.Predict;

namespace DataCast.UnitTests.Predictions;

public class PredictCommandTests
{
    // Uploading a DataCast result again: its prediction columns are replaced, not added a second time.
    [Fact]
    public void Drops_previous_result_columns_but_keeps_model_inputs()
    {
        var data = new TabularData(["tenure", "Contract", "Parashikimi", "Gjasat që Churn = Yes"],
            [["1", "Month-to-month", "Yes", "0.797"], ["34", "One year", "No", "0.043"]]) { Title = "Klientët" };

        var cleaned = PredictCommandHandler.WithoutColumns(data, ["Parashikimi", "Gjasat që Churn = Yes"], ["tenure", "Contract"]);

        Assert.Equal(["tenure", "Contract"], cleaned.Headers);
        Assert.Equal(["34", "One year"], cleaned.Rows[1]);
        Assert.Equal("Klientët", cleaned.Title);
    }

    [Fact]
    public void Keeps_a_column_the_model_reads_even_with_the_same_name()
    {
        var data = new TabularData(["Parashikimi", "x"], [["a", "1"]]);

        Assert.Same(data, PredictCommandHandler.WithoutColumns(data, ["Parashikimi"], ["Parashikimi", "x"]));
    }
}
