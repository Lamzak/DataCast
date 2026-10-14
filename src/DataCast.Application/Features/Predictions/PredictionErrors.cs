using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Predictions;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class PredictionErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Prediction.NotFound", "The prediction was not found.");

    public static readonly Error ModelNotReady =
        Error.Validation("Prediction.ModelNotReady", "This analysis has no finished model to predict with.");

    public static readonly Error ForecastNotSupported =
        Error.Validation("Prediction.ForecastNotSupported", "Forecasts already predict the future; new files are only scored by classification and regression models.");

    // The message carries the missing column names; the UI puts them into its translated text.
    public static Error MissingColumns(IEnumerable<string> columns) =>
        Error.Validation("Prediction.MissingColumns", string.Join(", ", columns));
}
