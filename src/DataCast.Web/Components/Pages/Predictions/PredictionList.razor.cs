using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Predictions;

// Parashikimet: models that predict each row, and forecasts over time.
public partial class PredictionList
{
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
}
