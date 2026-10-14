namespace DataCast.Application.Common.Interfaces;

// Whether each LLM role can be reached and has its model, for the settings page.
public interface IAiStatusChecker
{
    Task<IReadOnlyList<AiRoleStatus>> CheckAsync(CancellationToken cancellationToken = default);
}

// Role is "planner" or "writer". The API key itself is never returned, only whether one is set.
public sealed record AiRoleStatus(
    string Role,
    string Endpoint,
    string Model,
    bool HasApiKey,
    bool Reachable,
    bool ModelAvailable,
    string? Problem);

// Problem codes; the UI translates them as AiStatus_{code}.
public static class AiStatusProblems
{
    public const string Unreachable = "Unreachable";
    public const string Unauthorized = "Unauthorized";
    public const string ModelMissing = "ModelMissing";
}
