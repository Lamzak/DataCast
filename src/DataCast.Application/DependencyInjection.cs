using DataCast.Application.Common.Behaviors;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Datasets;
using DataCast.Application.Features.Predictions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Scoped so behaviors can take scoped validators.
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.Assemblies = [typeof(DependencyInjection)];
            options.PipelineBehaviors = [typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)];
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<DatasetProfileReader>();
        services.AddScoped<AnalysisFiles>();
        services.AddScoped<PredictionScorer>();

        return services;
    }
}
