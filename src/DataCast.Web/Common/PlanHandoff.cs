using DataCast.Application.Common.Models;

namespace DataCast.Web.Common;

// Carries a plan to the other section's form when the user edits a plan that belongs there.
public sealed class PlanHandoff
{
    private (Guid DatasetId, string Question, AnalysisPlan Plan)? _pending;

    public void Set(Guid datasetId, string question, AnalysisPlan plan) => _pending = (datasetId, question, plan);

    public (Guid DatasetId, string Question, AnalysisPlan Plan)? Take()
    {
        var pending = _pending;
        _pending = null;
        return pending;
    }
}
