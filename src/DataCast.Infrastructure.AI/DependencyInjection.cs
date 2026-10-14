using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.AI.Agent;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure.AI;

public static class DependencyInjection
{
    // Chat clients are keyed by role: [FromKeyedServices(LlmRoles.Planner)] or [FromKeyedServices(LlmRoles.Writer)].
    public static IServiceCollection AddInfrastructureAi(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(LlmOptions.SectionName);
        var options = section.Get<LlmOptions>() ?? new LlmOptions();
        services.Configure<LlmOptions>(section);

        services.AddKeyedChatClient(LlmRoles.Planner, ChatClientFactory.Create(options.Planner)).UseLogging();
        services.AddKeyedChatClient(LlmRoles.Writer, ChatClientFactory.Create(options.Writer)).UseLogging();
        services.AddScoped<IAnalysisAgent, AnalysisAgent>();
        services.AddSingleton<IAiStatusChecker, AiStatusChecker>();

        return services;
    }
}
