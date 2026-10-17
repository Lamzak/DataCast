using System.Linq.Expressions;
using DataCast.Domain.Entities;
using DataCast.Domain.Enums;

namespace DataCast.Application.Common.Models;

// The two halves of the app: Describe ("what happened", computed from the data) and Predict ("what will happen",
// a trained model or a forecast). The task type decides where an analysis belongs.
public enum AnalysisSection
{
    Describe,
    Predict
}

public static class AnalysisSections
{
    public static AnalysisSection Of(MlTaskType task) =>
        task == MlTaskType.Description ? AnalysisSection.Describe : AnalysisSection.Predict;

    public static IReadOnlyList<MlTaskType> TaskTypes(AnalysisSection section) => section == AnalysisSection.Describe
        ? [MlTaskType.Description]
        : [MlTaskType.Forecasting, MlTaskType.BinaryClassification, MlTaskType.MulticlassClassification, MlTaskType.Regression];

    public static Expression<Func<Analysis, bool>> In(AnalysisSection section) => section == AnalysisSection.Describe
        ? a => a.TaskType == MlTaskType.Description
        : a => a.TaskType != MlTaskType.Description;
}
