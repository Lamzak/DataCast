namespace DataCast.Infrastructure.ML.Training;

public sealed class TrainingOptions
{
    public const string SectionName = "Training";

    // AutoML time budget per analysis.
    public int MaxTrainingSeconds { get; set; } = 60;

    // Share of rows held out for the final evaluation.
    public double TestFraction { get; set; } = 0.2;

    // Permutation importance runs on at most this many test rows.
    public int MaxImportanceRows { get; set; } = 5000;

    public int Seed { get; set; } = 42;
}
