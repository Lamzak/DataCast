using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DataCast.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace DataCast.Infrastructure.AI;

// Asks each role's Ollama API for its model list (GET /api/tags), which works the same locally and on Ollama Cloud.
internal sealed class AiStatusChecker(IOptions<LlmOptions> options) : IAiStatusChecker
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    public async Task<IReadOnlyList<AiRoleStatus>> CheckAsync(CancellationToken cancellationToken = default)
    {
        var planner = CheckAsync(LlmRoles.Planner, options.Value.Planner, cancellationToken);
        var writer = CheckAsync(LlmRoles.Writer, options.Value.Writer, cancellationToken);
        return await Task.WhenAll(planner, writer);
    }

    private static async Task<AiRoleStatus> CheckAsync(string role, LlmEndpointOptions settings, CancellationToken cancellationToken)
    {
        var hasKey = !string.IsNullOrWhiteSpace(settings.ApiKey);
        AiRoleStatus Status(bool reachable, bool available, string? problem) =>
            new(role, settings.Endpoint, settings.Model, hasKey, reachable, available, problem);

        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(settings.Endpoint), Timeout = Timeout };
            if (hasKey)
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

            using var response = await http.GetAsync("api/tags", cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return Status(true, false, AiStatusProblems.Unauthorized);
            if (!response.IsSuccessStatusCode)
                return Status(false, false, AiStatusProblems.Unreachable);

            var tags = await response.Content.ReadFromJsonAsync<TagsResponse>(cancellationToken);
            var available = tags?.Models.Any(m => IsModel(m.Name, settings.Model) || IsModel(m.Model, settings.Model)) == true;
            return Status(true, available, available ? null : AiStatusProblems.ModelMissing);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            return Status(false, false, AiStatusProblems.Unreachable);
        }
    }

    // "gemma3" and "gemma3:latest" are the same model.
    internal static bool IsModel(string? name, string model) =>
        name is not null && (name.Equals(model, StringComparison.OrdinalIgnoreCase)
                             || name.Equals(model + ":latest", StringComparison.OrdinalIgnoreCase));

    private sealed record TagsResponse(IReadOnlyList<TagModel> Models);

    private sealed record TagModel(string? Name, string? Model);
}
