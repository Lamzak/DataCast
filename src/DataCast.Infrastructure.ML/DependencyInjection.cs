using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure.ML;

public static class DependencyInjection
{
    // Profiling, AutoML training and SSA forecasting engines are registered here.
    public static IServiceCollection AddInfrastructureMl(this IServiceCollection services)
    {
        return services;
    }
}
