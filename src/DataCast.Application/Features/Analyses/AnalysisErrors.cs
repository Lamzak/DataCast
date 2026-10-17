using DataCast.Application.Common.Results;

namespace DataCast.Application.Features.Analyses;

// Codes double as resource keys in the UI ("Error_" + code with dots replaced).
public static class AnalysisErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Analysis.NotFound", "The analysis was not found.");

    public static readonly Error QuestionTooLong =
        Error.Validation("Analysis.QuestionTooLong", "The question can be at most 1000 characters.");

    public static readonly Error DateColumnInvalid =
        Error.Validation("Analysis.DateColumnInvalid", "Choose a date column for the forecast.");

    public static readonly Error FrequencyInvalid =
        Error.Validation("Analysis.FrequencyInvalid", "Choose daily, weekly, monthly, quarterly or yearly periods.");

    public static readonly Error HorizonInvalid =
        Error.Validation("Analysis.HorizonInvalid", "Forecast between 1 and 60 periods ahead.");

    public static readonly Error NotEnoughHistory =
        Error.Validation("Analysis.NotEnoughHistory", "Forecasting needs at least two full seasonal cycles of history, e.g. 24 months for monthly data.");

    public static readonly Error TargetNotFound =
        Error.Validation("Analysis.TargetNotFound", "The column to predict does not exist in the dataset.");

    public static readonly Error TargetUnusable =
        Error.Validation("Analysis.TargetUnusable", "The column to predict is an identifier or has only one value.");

    public static readonly Error TargetNotNumeric =
        Error.Validation("Analysis.TargetNotNumeric", "Predicting an amount needs a numeric column.");

    public static readonly Error TargetNotBinary =
        Error.Validation("Analysis.TargetNotBinary", "A yes/no prediction needs a column with exactly two values.");

    public static readonly Error TargetNotMulticlass =
        Error.Validation("Analysis.TargetNotMulticlass", "A category prediction needs a column with 3 to 100 values.");

    public static readonly Error NoFeatures =
        Error.Validation("Analysis.NoFeatures", "Choose at least one column to learn from.");

    public static readonly Error FeatureNotFound =
        Error.Validation("Analysis.FeatureNotFound", "A selected column does not exist in the dataset.");

    public static readonly Error TargetInFeatures =
        Error.Validation("Analysis.TargetInFeatures", "The column to predict cannot also be used to learn from.");

    public static readonly Error TooFewRows =
        Error.Validation("Analysis.TooFewRows", "At least 30 rows are needed to train a model.");

    public static readonly Error NoUsableRows =
        Error.Failure("Analysis.NoUsableRows", "Too few rows have a value in the column to predict.");

    public static readonly Error TrainingTimedOut =
        Error.Failure("Analysis.TrainingTimedOut", "The training time ran out before the first model finished. Try again with fewer columns.");

    public static readonly Error GroupByInvalid =
        Error.Validation("Analysis.GroupByInvalid", "Choose a column with a few categories to compare by.");

    public static readonly Error HighlightInvalid =
        Error.Validation("Analysis.HighlightInvalid", "Only one to three periods or groups can be marked, in a breakdown or a forecast.");

    public static readonly Error StillRunning =
        Error.Validation("Analysis.StillRunning", "The analysis is still running. Delete it once it has finished.");

    public static readonly Error TrainingFailed =
        Error.Unexpected("Analysis.TrainingFailed", "Training failed. Please try again or choose other columns.");
}
