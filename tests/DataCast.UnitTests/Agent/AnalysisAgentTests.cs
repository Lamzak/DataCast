using DataCast.Application.Common.Models;
using DataCast.Application.Features.Agent;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.AI.Agent;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.UnitTests.Agent;

public class AnalysisAgentTests
{
    private static readonly DatasetProfile ChurnProfile = new()
    {
        RowCount = 100,
        Columns =
        [
            new ColumnProfile { Name = "customerID", DataType = ColumnDataType.Text, DistinctCount = 100, IsIdentifier = true },
            new ColumnProfile { Name = "tenure", DataType = ColumnDataType.Numeric, DistinctCount = 60 },
            new ColumnProfile { Name = "Contract", DataType = ColumnDataType.Categorical, DistinctCount = 3 },
            new ColumnProfile { Name = "Churn", DataType = ColumnDataType.Boolean, DistinctCount = 2 }
        ]
    };

    private static readonly DatasetProfile SalesProfile = new()
    {
        RowCount = 60,
        Columns =
        [
            new ColumnProfile
            {
                Name = "Month", DataType = ColumnDataType.DateTime, DistinctCount = 60,
                Date = new DateSummary(new DateTime(2020, 1, 1), new DateTime(2024, 12, 1), "yyyy-MM", TimeFrequency.Monthly, 60, 0)
            },
            new ColumnProfile { Name = "Sales", DataType = ColumnDataType.Numeric, DistinctCount = 60 }
        ]
    };

    [Fact]
    public async Task Plans_on_the_first_try_and_cleans_up_the_answer()
    {
        var planner = new FakeChatClient(
            """{"taskType": "binaryclassification", "targetColumn": "churn", "featureColumns": ["customerID", "tenure", "Contract"], "reasoning": "Arsye."}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "Kush largohet?", "sq", Ct);

        var plan = result.Value.Plan;
        Assert.Equal(1, result.Value.Attempts);
        Assert.Equal((MlTaskType.BinaryClassification, "Churn"), (plan.TaskType, plan.TargetColumn));
        Assert.Equal(["tenure", "Contract"], plan.FeatureColumns);
        Assert.Equal(("sq", 1), (plan.Language, plan.AgentAttempts));
    }

    [Fact]
    public async Task Retries_once_with_the_validation_problems()
    {
        var planner = new FakeChatClient(
            """{"taskType": "Regression", "targetColumn": "customerID", "featureColumns": ["tenure"]}""",
            """{"taskType": "BinaryClassification", "targetColumn": "Churn", "featureColumns": ["tenure"]}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "Kush largohet?", "sq", Ct);

        Assert.Equal(2, result.Value.Attempts);
        var retry = planner.Calls[1];
        Assert.Equal(4, retry.Count);
        Assert.Contains("identifier", retry[^1].Text);
    }

    [Theory]
    [InlineData("Regression", "Churn", MlTaskType.BinaryClassification)]
    [InlineData("MulticlassClassification", "Churn", MlTaskType.BinaryClassification)]
    [InlineData("BinaryClassification", "Contract", MlTaskType.MulticlassClassification)]
    [InlineData("Regression", "Contract", MlTaskType.MulticlassClassification)]
    [InlineData("BinaryClassification", "tenure", MlTaskType.Regression)]
    [InlineData("Forecasting", "Churn", MlTaskType.BinaryClassification)]
    public async Task Corrects_a_task_type_the_target_column_does_not_allow(string asked, string target, MlTaskType expected)
    {
        var planner = new FakeChatClient($$"""{"taskType": "{{asked}}", "targetColumn": "{{target}}", "featureColumns": []}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "?", "sq", Ct);

        Assert.Equal(1, result.Value.Attempts);
        Assert.Equal(expected, result.Value.Plan.TaskType);
    }

    // gemma4 copied the quotes the profile puts around column names.
    [Fact]
    public async Task Matches_column_names_written_with_quotes()
    {
        var planner = new FakeChatClient("""{"taskType": "Regression", "targetColumn": "\"tenure\"", "featureColumns": ["“Contract”"]}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "?", "sq", Ct);

        Assert.Equal("tenure", result.Value.Plan.TargetColumn);
        Assert.Equal(["Contract"], result.Value.Plan.FeatureColumns);
    }

    [Fact]
    public async Task Keeps_a_task_type_the_target_column_allows()
    {
        // tenure has 60 values: both a number and a category fit, so the model's choice stands.
        var planner = new FakeChatClient("""{"taskType": "MulticlassClassification", "targetColumn": "tenure", "featureColumns": []}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "?", "sq", Ct);

        Assert.Equal(MlTaskType.MulticlassClassification, result.Value.Plan.TaskType);
    }

    [Fact]
    public async Task Gives_up_after_two_rejected_plans()
    {
        const string wrong = """{"taskType": "Regression", "targetColumn": "customerID", "featureColumns": ["tenure"]}""";

        var result = await Agent(new FakeChatClient(wrong, wrong)).PlanAsync("telco", ChurnProfile, "?", "en", Ct);

        Assert.Equal(AgentErrors.PlanRejected.Code, result.FirstError!.Code);
    }

    [Fact]
    public async Task Reports_unreadable_answers()
    {
        var result = await Agent(new FakeChatClient("not json", "still not json")).PlanAsync("telco", ChurnProfile, "?", "en", Ct);

        Assert.Equal(AgentErrors.InvalidResponse.Code, result.FirstError!.Code);
    }

    [Fact]
    public async Task Fills_forecast_defaults_from_the_profile()
    {
        var planner = new FakeChatClient(
            """{"taskType": "Forecasting", "targetColumn": "Sales", "featureColumns": [], "dateColumn": null, "frequency": null, "horizon": "6 months"}""");

        var plan = (await Agent(planner).PlanAsync("sales", SalesProfile, "Sa do shesim?", "sq", Ct)).Value.Plan;

        Assert.Equal(("Month", TimeFrequency.Monthly, 6, SeriesAggregation.Sum), (plan.DateColumn, plan.Frequency, plan.Horizon, plan.Aggregation));
    }

    [Fact]
    public async Task Turns_an_unreachable_model_into_a_clear_error()
    {
        var planner = new FakeChatClient { Throw = new HttpRequestException("Connection refused") };

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "?", "en", Ct);

        Assert.Equal(AgentErrors.Unavailable.Code, result.FirstError!.Code);
    }

    [Fact]
    public async Task Suggests_questions_with_the_writer()
    {
        var writer = new FakeChatClient(
            """{"questions": [{"question": "Cilët klientë largohen?", "reason": "Për t'i mbajtur."}, {"question": " ", "reason": ""}]}""");

        var result = await Agent(new FakeChatClient(), writer).SuggestQuestionsAsync("telco", ChurnProfile, AnalysisSection.Predict, "sq", Ct);

        Assert.Equal("Cilët klientë largohen?", Assert.Single(result.Value).Question);
    }

    // gemma4 on Ollama Cloud fences its JSON even in JSON mode.
    [Fact]
    public async Task Reads_questions_inside_a_code_fence()
    {
        var writer = new FakeChatClient(
            """
            ```json
            {"questions": [{"question": "Cilët klientë largohen?", "reason": "Për t'i mbajtur."}]}
            ```
            """);

        var result = await Agent(new FakeChatClient(), writer).SuggestQuestionsAsync("telco", ChurnProfile, AnalysisSection.Predict, "sq", Ct);

        Assert.Equal("Cilët klientë largohen?", Assert.Single(result.Value).Question);
    }

    [Fact]
    public async Task Flags_numbers_the_writer_invented()
    {
        var writer = new FakeChatClient("Modeli ka saktësi 81,3%, krahasuar me 74,2%. Rreth 77% e klientëve qëndrojnë. 3 faktorë kryesorë.");
        var result = new TrainingResult
        {
            TaskType = MlTaskType.BinaryClassification,
            PositiveClass = "Yes",
            TestRows = 1409,
            Metrics = [new MetricValue("Accuracy", 0.813)],
            BaselineMetrics = [new MetricValue("Accuracy", 0.742)],
            FeatureImportance = [new FeatureImportance("Contract", 0.4)]
        };
        var plan = new AnalysisPlan { TaskType = MlTaskType.BinaryClassification, TargetColumn = "Churn", Language = "sq" };

        var report = await Agent(new FakeChatClient(), writer).ExplainAsync("Kush largohet?", plan, result, Ct);

        Assert.Equal(["77"], report.Value.UnverifiedNumbers);
        Assert.Equal(("sq", "writer-model"), (report.Value.Language, report.Value.Model));
    }

    // "Which month had the lowest sales?" came back as a regression of sales on the date: a meaningless model with
    // "Data 100% important". Dates are never inputs, so with nothing else to learn from it is a forecast.
    [Fact]
    public async Task Turns_a_regression_on_the_date_alone_into_a_forecast()
    {
        var planner = new FakeChatClient("""{"taskType": "Regression", "targetColumn": "Sales", "featureColumns": ["Month"]}""");

        var result = await Agent(planner).PlanAsync("sales", SalesProfile, "?", "sq", Ct);

        Assert.Equal(MlTaskType.Forecasting, result.Value.Plan.TaskType);
        Assert.Equal("Month", result.Value.Plan.DateColumn);
    }

    // "Which month had the lowest sales?" is about the data as it is: a Description by period, nothing predicted.
    [Fact]
    public async Task Plans_a_description_by_period()
    {
        var planner = new FakeChatClient(
            """{"taskType": "Description", "targetColumn": "sales", "dateColumn": "month", "groupBy": "Contract", "aggregation": "sum"}""");

        var result = await Agent(planner).PlanAsync("sales", SalesProfile, "Cili muaj kishte shitjet më të ulëta?", "sq", Ct);

        var plan = result.Value.Plan;
        Assert.Equal((MlTaskType.Description, "Sales", "Month", TimeFrequency.Monthly), (plan.TaskType, plan.TargetColumn, plan.DateColumn, plan.Frequency));
        Assert.Null(plan.GroupBy);
        Assert.Empty(plan.FeatureColumns);
    }

    [Fact]
    public async Task Rejects_a_description_grouped_by_an_identifier()
    {
        const string byId = """{"taskType": "Description", "targetColumn": "tenure", "groupBy": "customerID", "aggregation": "Mean"}""";

        var result = await Agent(new FakeChatClient(byId, byId)).PlanAsync("telco", ChurnProfile, "?", "sq", Ct);

        Assert.Equal(AgentErrors.PlanRejected.Code, result.FirstError!.Code);
    }

    // The writer gets the periods already ranked and the change between complete years, both computed in C#.
    [Fact]
    public void States_description_rankings_and_yearly_change()
    {
        var result = new TrainingResult
        {
            TaskType = MlTaskType.Description,
            Description = new DescriptionOutput
            {
                Measure = DescriptionMeasure.Sum,
                DateColumn = "Data",
                Frequency = TimeFrequency.Monthly,
                RowsUsed = 4,
                Values =
                [
                    new("1964-01-01", 300, 1, new DateTime(1964, 1, 1)), new("1964-02-01", 100, 1, new DateTime(1964, 2, 1)),
                    new("1965-01-01", 500, 1, new DateTime(1965, 1, 1)), new("1965-02-01", 200, 1, new DateTime(1965, 2, 1))
                ],
                Years = [new("1964", 400, 2, new DateTime(1964, 1, 1)), new("1965", 700, 2, new DateTime(1965, 1, 1))]
            }
        };
        var plan = new AnalysisPlan { TaskType = MlTaskType.Description, TargetColumn = "Shitjet" };

        var facts = ResultFacts.Format("Cili muaj kishte shitjet më të ulëta?", plan, result);

        Assert.Contains("From highest to lowest (4 in total): 1. janar 1965 (500), 2. janar 1964 (300), 3. shkurt 1965 (200), 4. shkurt 1964 (100).", facts);
        Assert.Contains("Change from 1964 to 1965 (complete years only): 75%.", facts);
        Assert.DoesNotContain("Answer to the question", facts);

        var asked = plan with { DateColumn = "Data", Frequency = TimeFrequency.Monthly, Highlight = Extreme.Lowest, HighlightCount = 1, Language = "en" };
        Assert.Contains("Answer to the question (the lowest 1): February 1964 (100). These are marked on the chart.",
            ResultFacts.Format("Which month had the lowest sales?", asked, result));
    }

    // "Which month was highest" marks one period; a count above three is a range and marks nothing.
    [Theory]
    [InlineData("\"Highest\"", "1", Extreme.Highest, 1)]
    [InlineData("\"lowest\"", "\"3 months\"", Extreme.Lowest, 3)]
    [InlineData("\"Highest\"", "5", null, null)]
    [InlineData("null", "null", null, null)]
    public async Task Reads_what_the_question_singles_out(string highlight, string count, Extreme? extreme, int? expectedCount)
    {
        var planner = new FakeChatClient(
            $$"""{"taskType": "Description", "targetColumn": "Sales", "dateColumn": "Month", "highlight": {{highlight}}, "highlightCount": {{count}}}""");

        var plan = (await Agent(planner).PlanAsync("sales", SalesProfile, "?", "sq", Ct)).Value.Plan;

        Assert.Equal((extreme, expectedCount), (plan.Highlight, plan.HighlightCount));
    }

    [Fact]
    public async Task Marks_nothing_without_a_breakdown()
    {
        var planner = new FakeChatClient("""{"taskType": "Description", "targetColumn": "Sales", "highlight": "Highest", "highlightCount": 1}""");

        var plan = (await Agent(planner).PlanAsync("sales", SalesProfile, "?", "sq", Ct)).Value.Plan;

        Assert.Null(plan.Highlight);
    }

    // "The 3 highest months of 2026" limits the marks to 2026, and the forecast is extended to reach the end of it.
    [Fact]
    public async Task Limits_the_marks_to_the_period_the_question_asks_about()
    {
        var planner = new FakeChatClient(
            """{"taskType": "Forecasting", "targetColumn": "Sales", "dateColumn": "Month", "horizon": 6, "highlight": "Highest", "highlightCount": 3, "highlightFrom": "2026-01-01", "highlightTo": "2026-12-31"}""");

        var plan = (await Agent(planner).PlanAsync("sales", SalesProfile, "?", "sq", Ct)).Value.Plan;

        Assert.Equal((new DateTime(2026, 1, 1), new DateTime(2026, 12, 31)), (plan.HighlightFrom!.Value, plan.HighlightTo!.Value));
        Assert.Equal(24, plan.Horizon);
    }

    // Small models write a year or a month instead of full dates; a reversed window is ignored.
    [Theory]
    [InlineData("\"2026\"", "\"2026\"", "2026-01-01", "2026-12-31")]
    [InlineData("\"2026-03\"", "\"2026-03\"", "2026-03-01", "2026-03-31")]
    [InlineData("\"2026-12-31\"", "\"2026-01-01\"", null, null)]
    [InlineData("null", "null", null, null)]
    public async Task Reads_the_period_in_several_forms(string from, string to, string? expectedFrom, string? expectedTo)
    {
        var planner = new FakeChatClient(
            $$"""{"taskType": "Description", "targetColumn": "Sales", "dateColumn": "Month", "highlight": "Lowest", "highlightCount": 1, "highlightFrom": {{from}}, "highlightTo": {{to}}}""");

        var plan = (await Agent(planner).PlanAsync("sales", SalesProfile, "?", "sq", Ct)).Value.Plan;

        Assert.Equal((Date(expectedFrom), Date(expectedTo)), (plan.HighlightFrom, plan.HighlightTo));
    }

    // Asked for the top months of 2027, the answer must not reach into December 2026 or January 2028.
    [Fact]
    public void Answers_only_from_the_period_asked_about()
    {
        double[] values = [500, 900, 700, 300, 650, 200, 200, 200, 200, 200, 200, 200, 200, 600, 950];
        var result = new TrainingResult
        {
            TaskType = MlTaskType.Forecasting,
            Forecast = new ForecastOutput
            {
                Frequency = TimeFrequency.Monthly,
                Forecast = values.Select((v, i) => new ForecastPoint(new DateTime(2026, 11, 1).AddMonths(i), v, v - 10, v + 10)).ToList()
            }
        };
        var plan = new AnalysisPlan
        {
            TaskType = MlTaskType.Forecasting, TargetColumn = "Konsumi", Highlight = Extreme.Highest, HighlightCount = 3,
            HighlightFrom = new DateTime(2027, 1, 1), HighlightTo = new DateTime(2027, 12, 31)
        };

        var facts = ResultFacts.Format("Cilët tre muaj të vitit 2027 do të kenë konsumin më të lartë?", plan, result);

        Assert.Contains("Answer to the question (the highest 3 from janar 2027 to dhjetor 2027): janar 2027 (700), mars 2027 (650), dhjetor 2027 (600).", facts);
    }

    private static DateTime? Date(string? value) => value is null ? null : DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    // A question about electricity asked of the trade data: the model refuses instead of picking another column.
    [Fact]
    public async Task Stops_when_the_data_cannot_answer_the_question()
    {
        var planner = new FakeChatClient("""{"answerable": false, "reason": "Të dhënat nuk kanë konsum të energjisë."}""");

        var result = await Agent(planner).PlanAsync("telco", ChurnProfile, "Sa energji do të konsumohet?", "sq", Ct);

        Assert.Equal(AgentErrors.NotAnswerableCode, result.FirstError!.Code);
        Assert.Equal("Të dhënat nuk kanë konsum të energjisë.", result.FirstError.Message);
        Assert.Single(planner.Calls);
    }

    // The writer used to see only the first forecast periods and the last, and called the last one the highest.
    [Fact]
    public void States_the_highest_and_lowest_forecast()
    {
        double[] values = [88352, 98432, 94144, 101972, 104784, 100530];
        var result = new TrainingResult
        {
            TaskType = MlTaskType.Forecasting,
            Forecast = new ForecastOutput
            {
                Frequency = TimeFrequency.Monthly,
                Forecast = values.Select((v, i) => new ForecastPoint(new DateTime(2027, 3, 1).AddMonths(i), v, v - 100, v + 100)).ToList()
            }
        };
        var plan = new AnalysisPlan { TaskType = MlTaskType.Forecasting, TargetColumn = "Eksportet" };

        var facts = ResultFacts.Format("Cili muaj ka vlerën më të lartë?", plan, result);

        Assert.Contains("Highest forecast: korrik 2027 with 104784.", facts);
        Assert.Contains("Lowest forecast: mars 2027 with 88352.", facts);
        Assert.Contains("from highest to lowest: 1. korrik 2027 (104784), 2. qershor 2027 (101972), 3. gusht 2027 (100530),", facts);
        Assert.Equal(6, facts.Split("Forecast for ").Length - 1);

        var asked = plan with { Highlight = Extreme.Highest, HighlightCount = 2 };
        Assert.Contains("Answer to the question (the highest 2): korrik 2027 (104784), qershor 2027 (101972).",
            ResultFacts.Format("Cilët dy muaj do të kenë vlerën më të lartë?", asked, result));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AnalysisAgent Agent(IChatClient planner, IChatClient? writer = null) =>
        new(planner, writer ?? new FakeChatClient(), new AnalysisPlanValidator(),
            Options.Create(new LlmOptions { Writer = new LlmEndpointOptions { Model = "writer-model" } }),
            NullLogger<AnalysisAgent>.Instance);
}
