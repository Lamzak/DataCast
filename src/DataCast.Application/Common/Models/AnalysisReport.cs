namespace DataCast.Application.Common.Models;

// The writer model's plain-language summary of a finished analysis, stored as jsonb in Analysis.Report.
public sealed record AnalysisReport
{
    public string Language { get; init; } = "sq";
    public string Text { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public double Seconds { get; init; }

    // Numbers in the text that were not in the facts the model was given; should always be empty.
    public IReadOnlyList<string> UnverifiedNumbers { get; init; } = [];
}

public sealed record SuggestedQuestion(string Question, string Reason);

// A plan proposed by the agent, already normalized and validated against the profile.
public sealed record AgentPlan(AnalysisPlan Plan, int Attempts);
