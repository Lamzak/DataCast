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

    private static readonly DatasetProfile SalesProfile = new()
    {
        RowCount = 60,
        Columns =
        [
            new ColumnProfile
            {
                Name = "month", DataType = ColumnDataType.DateTime, DistinctCount = 60,
                Date = new DateSummary(new DateTime(2020, 1, 1), new DateTime(2024, 12, 1), "yyyy-MM", TimeFrequency.Monthly, 60, 0)
            },
            new ColumnProfile { Name = "sales", DataType = ColumnDataType.Numeric, DistinctCount = 60 },
            new ColumnProfile { Name = "region", DataType = ColumnDataType.Categorical, DistinctCount = 3 }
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

    [Fact]
    public void Accepts_a_monthly_forecast_without_features()
    {
        var result = _validator.Validate(new PlanValidationInput(Forecast("sales", "month", TimeFrequency.Monthly, 12), SalesProfile));

        Assert.True(result.IsValid, string.Join(", ", result.Errors.Select(e => e.ErrorCode)));
    }

    [Theory]
    [InlineData("region", "month", TimeFrequency.Monthly, 12, "Analysis.TargetNotNumeric")]
    [InlineData("sales", "region", TimeFrequency.Monthly, 12, "Analysis.DateColumnInvalid")]
    [InlineData("sales", "month", TimeFrequency.Irregular, 12, "Analysis.FrequencyInvalid")]
    [InlineData("sales", "month", TimeFrequency.Monthly, 0, "Analysis.HorizonInvalid")]
    [InlineData("sales", "month", TimeFrequency.Yearly, 3, "Analysis.NotEnoughHistory")]
    public void Rejects_invalid_forecasts(string target, string date, TimeFrequency frequency, int horizon, string code)
    {
        var result = _validator.Validate(new PlanValidationInput(Forecast(target, date, frequency, horizon), SalesProfile));

        Assert.Equal(code, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public void Suggests_forecasting_for_amounts_with_a_date_column()
    {
        Assert.Equal(MlTaskType.Forecasting, AnalysisPlanRules.SuggestTaskType(SalesProfile.Columns[1], SalesProfile));
        Assert.Equal(MlTaskType.Regression, AnalysisPlanRules.SuggestTaskType(Profile.Columns[2], Profile));
    }

    private static AnalysisPlan Forecast(string target, string date, TimeFrequency frequency, int horizon) => new()
    {
        TaskType = MlTaskType.Forecasting,
        TargetColumn = target,
        DateColumn = date,
        Frequency = frequency,
        Horizon = horizon
    };

    private FluentValidation.Results.ValidationResult Validate(MlTaskType task, string target, string[] features) =>
        _validator.Validate(new PlanValidationInput(
            new AnalysisPlan { TaskType = task, TargetColumn = target, FeatureColumns = features }, Profile));
}
