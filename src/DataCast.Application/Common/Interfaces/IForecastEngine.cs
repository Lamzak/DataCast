using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;

namespace DataCast.Application.Common.Interfaces;

// Univariate forecasting with ML.NET SSA: one value column over time, no extra inputs.
public interface IForecastEngine
{
    Result<TrainedModel> Forecast(
        TabularData data,
        FileFormat format,
        DatasetProfile profile,
        AnalysisPlan plan,
        CancellationToken cancellationToken = default);
}
