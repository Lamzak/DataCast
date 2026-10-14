namespace DataCast.Infrastructure.AI;

// Two roles: the planner returns validated JSON plans, the writer writes questions and reports for people.
// Both point at an Ollama API: local (http://localhost:11434) or Ollama Cloud (https://ollama.com with an API key).
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public LlmEndpointOptions Planner { get; set; } = new();
    public LlmEndpointOptions Writer { get; set; } = new();
}

public sealed class LlmEndpointOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "gemma3:4b";

    // Only for Ollama Cloud; keep it in user secrets, never in appsettings.
    public string? ApiKey { get; set; }

    // CPU-only machines need minutes for one answer.
    public int TimeoutMinutes { get; set; } = 15;
}

public static class LlmRoles
{
    public const string Planner = "planner";
    public const string Writer = "writer";
}
