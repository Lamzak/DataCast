using Microsoft.AspNetCore.Components;

namespace DataCast.Web.Components.Pages.Predictions;

// A new prediction: a model that predicts each row, or a forecast over time.
public partial class PredictionNew
{
    [SupplyParameterFromQuery] public Guid? DatasetId { get; set; }
    [SupplyParameterFromQuery] public string? Question { get; set; }
}
