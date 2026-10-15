namespace DataCast.Domain.Enums;

public enum MlTaskType
{
    BinaryClassification = 0,
    MulticlassClassification = 1,
    Regression = 2,
    Forecasting = 3,

    // No model: answers questions about the data as it is (lowest month, average per group, most common value).
    Description = 4
}
