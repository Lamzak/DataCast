using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OllamaSharp;

namespace DataCast.Infrastructure.AI;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureAi(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(LlmOptions.SectionName).Get<LlmOptions>() ?? new LlmOptions();

        // IChatClient keeps the provider swappable; a cloud provider is added here later.
        IChatClient client = options.Provider switch
        {
            "Ollama" => new OllamaApiClient(new Uri(options.Endpoint), options.Model),
            _ => throw new InvalidOperationException($"LLM provider '{options.Provider}' is not supported.")
        };

        services.AddChatClient(client).UseLogging();

        return services;
    }
}
