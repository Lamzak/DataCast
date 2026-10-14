using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Agent;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class AgentErrors
{
    public static readonly Error Unavailable =
        Error.Failure("Agent.Unavailable", "The AI assistant is not reachable. Check that Ollama is running, or use Advanced mode.");

    public static readonly Error InvalidResponse =
        Error.Failure("Agent.InvalidResponse", "The AI assistant gave an answer that could not be used. Try again or use Advanced mode.");

    public static readonly Error PlanRejected =
        Error.Validation("Agent.PlanRejected", "The AI's plan did not fit this data, even after a retry. Rephrase the question or use Advanced mode.");

    public static readonly Error QuestionRequired =
        Error.Validation("Agent.QuestionRequired", "Write a question about your data.");
}
