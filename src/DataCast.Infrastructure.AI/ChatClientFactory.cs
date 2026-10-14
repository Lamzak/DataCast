using System.Net.Http.Headers;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace DataCast.Infrastructure.AI;

public static class ChatClientFactory
{
    // The same Ollama client serves local models and Ollama Cloud; the cloud only adds a bearer token.
    public static IChatClient Create(LlmEndpointOptions options)
    {
        var http = new HttpClient
        {
            BaseAddress = new Uri(options.Endpoint),
            Timeout = TimeSpan.FromMinutes(options.TimeoutMinutes)
        };

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        return new OllamaApiClient(http, options.Model);
    }
}
