using DataCast.Application.Common.Interfaces;
using DataCast.Infrastructure.ML.Description;
using DataCast.Infrastructure.ML.Export;
using DataCast.Infrastructure.ML.Forecasting;
using DataCast.Infrastructure.ML.Profiling;
using DataCast.Infrastructure.ML.Training;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DataCast.Infrastructure.ML;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureMl(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TrainingOptions>(configuration.GetSection(TrainingOptions.SectionName));
        services.AddSingleton<IDatasetProfiler, DatasetProfiler>();
        services.AddSingleton<IMlEngine, MlEngine>();
        services.AddSingleton<IPredictionEngine, PredictionEngine>();
        services.AddSingleton<IForecastEngine, SsaForecastEngine>();
        services.AddSingleton<IPredictionWorkbook, PredictionWorkbook>();
        services.AddSingleton<IDescriptionEngine, DescriptionEngine>();

        return services;
    }
}
