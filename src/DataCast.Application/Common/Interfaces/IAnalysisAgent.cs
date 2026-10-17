using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// The LLM side of DataCast. It only plans and explains: it sees the profile and computed results, never rows,
// and never calculates numbers itself.
public interface IAnalysisAgent
{
    Task<Result<IReadOnlyList<SuggestedQuestion>>> SuggestQuestionsAsync(
        string datasetName, DatasetProfile profile, AnalysisSection section, string language, CancellationToken cancellationToken = default);

    // Validates the plan against the profile and gives the model one retry with the reasons.
    Task<Result<AgentPlan>> PlanAsync(
        string datasetName, DatasetProfile profile, string question, string language, CancellationToken cancellationToken = default);

    Task<Result<AnalysisReport>> ExplainAsync(
        string question, AnalysisPlan plan, TrainingResult result, CancellationToken cancellationToken = default);
}
