using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure.AI;

public static class DependencyInjection
{
    // Resolve with [FromKeyedServices(LlmRoles.Planner)] or [FromKeyedServices(LlmRoles.Writer)].
    public static IServiceCollection AddInfrastructureAi(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(LlmOptions.SectionName).Get<LlmOptions>() ?? new LlmOptions();

        services.AddKeyedChatClient(LlmRoles.Planner, ChatClientFactory.Create(options.Planner)).UseLogging();
        services.AddKeyedChatClient(LlmRoles.Writer, ChatClientFactory.Create(options.Writer)).UseLogging();

        return services;
    }
}
