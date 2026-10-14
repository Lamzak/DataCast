using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.ML.Profiling;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure.ML;

public static class DependencyInjection
{
    // AutoML training and SSA forecasting engines are added here next.
    public static IServiceCollection AddInfrastructureMl(this IServiceCollection services)
    {
        services.AddSingleton<IDatasetProfiler, DatasetProfiler>();

        return services;
    }
}
