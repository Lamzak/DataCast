using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Domain.Enums;

namespace DataCast.UnitTests.Analyses;

public class AnalysisPlanValidatorTests
{
    private static readonly DatasetProfile Profile = new()
    {
        RowCount = 100,
        Columns =
        [
            new ColumnProfile { Name = "id", DataType = ColumnDataType.Text, DistinctCount = 100, IsIdentifier = true },
            new ColumnProfile { Name = "churn", DataType = ColumnDataType.Boolean, DistinctCount = 2 },
            new ColumnProfile { Name = "spend", DataType = ColumnDataType.Numeric, DistinctCount = 80 },
            new ColumnProfile { Name = "plan", DataType = ColumnDataType.Categorical, DistinctCount = 4 },
            new ColumnProfile { Name = "country", DataType = ColumnDataType.Categorical, DistinctCount = 1, IsConstant = true }
        ]
    };

    private readonly AnalysisPlanValidator _validator = new();

    [Theory]
    [InlineData(MlTaskType.BinaryClassification, "churn")]
    [InlineData(MlTaskType.Regression, "spend")]
    [InlineData(MlTaskType.MulticlassClassification, "plan")]
    public void Accepts_matching_task_and_target(MlTaskType task, string target)
    {
        var result = Validate(task, target, AnalysisPlanRules.SuggestFeatures(Profile, target).ToArray());

        Assert.True(result.IsValid, string.Join(", ", result.Errors.Select(e => e.ErrorCode)));
    }

    [Theory]
    [InlineData(MlTaskType.Regression, "plan", "Analysis.TargetNotNumeric")]
    [InlineData(MlTaskType.BinaryClassification, "plan", "Analysis.TargetNotBinary")]
    [InlineData(MlTaskType.MulticlassClassification, "churn", "Analysis.TargetNotMulticlass")]
    [InlineData(MlTaskType.BinaryClassification, "missing", "Analysis.TargetNotFound")]
    [InlineData(MlTaskType.BinaryClassification, "id", "Analysis.TargetUnusable")]
    [InlineData(MlTaskType.MulticlassClassification, "country", "Analysis.TargetUnusable")]
    [InlineData(MlTaskType.Forecasting, "spend", "Analysis.ForecastingNotSupported")]
    public void Rejects_mismatched_plans_with_one_clear_error(MlTaskType task, string target, string code)
    {
        var result = Validate(task, target, ["spend"]);

        Assert.Equal(code, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public void Rejects_target_used_as_feature()
    {
        var result = Validate(MlTaskType.Regression, "spend", ["spend", "plan"]);

        Assert.Equal("Analysis.TargetInFeatures", Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public void Rejects_unknown_features_and_empty_feature_lists()
    {
        Assert.Equal("Analysis.FeatureNotFound", Assert.Single(Validate(MlTaskType.Regression, "spend", ["nope"]).Errors).ErrorCode);
        Assert.Equal("Analysis.NoFeatures", Assert.Single(Validate(MlTaskType.Regression, "spend", []).Errors).ErrorCode);
    }

    [Fact]
    public void Suggests_task_types_and_features()
    {
        Assert.Equal(MlTaskType.BinaryClassification, AnalysisPlanRules.SuggestTaskType(Profile.Columns[1]));
        Assert.Equal(MlTaskType.Regression, AnalysisPlanRules.SuggestTaskType(Profile.Columns[2]));
        Assert.Equal(MlTaskType.MulticlassClassification, AnalysisPlanRules.SuggestTaskType(Profile.Columns[3]));
        Assert.Null(AnalysisPlanRules.SuggestTaskType(Profile.Columns[0]));
        Assert.Equal(["spend", "plan"], AnalysisPlanRules.SuggestFeatures(Profile, "churn"));
    }

    private FluentValidation.Results.ValidationResult Validate(MlTaskType task, string target, string[] features) =>
        _validator.Validate(new PlanValidationInput(
            new AnalysisPlan { TaskType = task, TargetColumn = target, FeatureColumns = features }, Profile));
}
