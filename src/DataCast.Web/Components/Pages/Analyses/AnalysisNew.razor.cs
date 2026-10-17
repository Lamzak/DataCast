using Microsoft.AspNetCore.Components;

namespace DataCast.Web.Components.Pages.Analyses;

// A new description: "what happened", computed straight from the data.
public partial class AnalysisNew
{
    [SupplyParameterFromQuery] public Guid? DatasetId { get; set; }
    [SupplyParameterFromQuery] public string? Question { get; set; }
}
