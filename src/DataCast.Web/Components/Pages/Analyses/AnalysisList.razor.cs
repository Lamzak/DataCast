using DataCast.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace DataCast.Web.Components.Pages.Analyses;

// Analizat: what happened, computed straight from the data.
public partial class AnalysisList
{
    [Inject] private IStringLocalizer<SharedResource> L { get; set; } = null!;
}
