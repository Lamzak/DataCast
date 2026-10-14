using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using DataCast.Application.Common.Models;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.AI.Agent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DataCast.Evaluation;

// Week-1 check from the plan: can a model write good Albanian for DataCast? Runs the real agent (the same prompts,
// plan validation with retry, and number guard as the app) on the Telco profile and writes
// docs/evaluation/albanian-llm/<model>.md for a native speaker to judge.
internal static partial class AlbanianLlmEvaluation
{
    private const string Dataset = "classification/telco-customer-churn.csv";
    private const string Question = "Cilët klientë ka gjasa të largohen?";

    // Results of the Telco churn analysis run in the app on 2026-10-14 (1,409 held-out test rows).
    private static readonly TrainingResult ChurnResult = new()
    {
        TaskType = MlTaskType.BinaryClassification,
        PositiveClass = "Yes",
        TestRows = 1409,
        Metrics =
        [
            new MetricValue("Accuracy", 0.813), new MetricValue("AreaUnderRocCurve", 0.85),
            new MetricValue("F1Score", 0.606), new MetricValue("PositiveRecall", 0.555)
        ],
        BaselineMetrics = [new MetricValue("Accuracy", 0.742)],
        FeatureImportance =
        [
            new FeatureImportance("Contract", 0.40), new FeatureImportance("tenure", 0.19),
            new FeatureImportance("InternetService", 0.14), new FeatureImportance("TechSupport", 0.06)
        ]
    };

    public static async Task RunAsync(EvaluationContext context, string model, string endpoint)
    {
        if (!context.SampleExists(Dataset))
        {
            Console.WriteLine($"{Dataset} not downloaded (run data/samples/download.ps1).");
            return;
        }

        var (_, _, profile) = await context.LoadAsync(Dataset);

        // Ollama Cloud needs a key: OLLAMA_API_KEY, or the web app's user secret Llm:Writer:ApiKey.
        var settings = new LlmEndpointOptions
        {
            Endpoint = endpoint,
            Model = model,
            ApiKey = endpoint.Contains("localhost") ? null : Environment.GetEnvironmentVariable("OLLAMA_API_KEY") ?? context.WriterApiKey
        };
        var client = ChatClientFactory.Create(settings);
        var agent = new AnalysisAgent(client, client, new AnalysisPlanValidator(),
            Options.Create(new LlmOptions { Planner = settings, Writer = settings }), NullLogger<AnalysisAgent>.Instance);

        var where = endpoint.Contains("localhost") ? $"locally on {Environment.ProcessorCount} logical CPUs, no GPU" : $"on {endpoint}";
        var report = new StringBuilder()
            .AppendLine($"# Albanian output test: `{model}`")
            .AppendLine()
            .AppendLine($"Run {DateTime.Now:yyyy-MM-dd HH:mm} by `tools/DataCast.Evaluation albanian-llm`, {where}.")
            .AppendLine("The real DataCast agent is used: the model only sees the dataset profile (names, types, summary statistics),")
            .AppendLine("never rows; plans go through the app's validator with one retry; summaries are checked for invented numbers.")
            .AppendLine();

        // 1. Business questions from the profile.
        var stopwatch = Stopwatch.StartNew();
        var questions = await agent.SuggestQuestionsAsync("telco-customer-churn", profile, "sq");
        var body = questions.IsSuccess
            ? string.Join(Environment.NewLine, questions.Value.Select((q, i) => $"{i + 1}. {q.Question}{Environment.NewLine}   {q.Reason}"))
            : $"Failed: {questions.FirstError!.Code}";
        AppendTask(report, "1. Suggested business questions", stopwatch.Elapsed.TotalSeconds, body);

        // 2. Plan for a business question.
        stopwatch.Restart();
        var plan = await agent.PlanAsync("telco-customer-churn", profile, Question, "sq");
        body = plan.IsSuccess
            ? $"Task: {plan.Value.Plan.TaskType}{Environment.NewLine}Target: {plan.Value.Plan.TargetColumn}{Environment.NewLine}" +
              $"Features: {string.Join(", ", plan.Value.Plan.FeatureColumns)}{Environment.NewLine}Reasoning: {plan.Value.Plan.Reasoning}"
            : $"Failed: {plan.FirstError!.Code}";
        AppendTask(report, $"2. Plan for \"{Question}\"", stopwatch.Elapsed.TotalSeconds, body);
        report.AppendLine(plan.IsSuccess
            ? $"**Plan check:** valid after {plan.Value.Attempts} attempt(s); identifier excluded: {!plan.Value.Plan.FeatureColumns.Contains("customerID")}."
            : "**Plan check:** no valid plan.").AppendLine();

        // 3. Plain-language explanation of real results.
        stopwatch.Restart();
        var churnPlan = new AnalysisPlan { TaskType = MlTaskType.BinaryClassification, TargetColumn = "Churn", Language = "sq" };
        var explanation = await agent.ExplainAsync(Question, churnPlan, ChurnResult);
        AppendTask(report, "3. Explanation of the churn results", stopwatch.Elapsed.TotalSeconds,
            explanation.IsSuccess ? explanation.Value.Text : $"Failed: {explanation.FirstError!.Code}");
        if (explanation.IsSuccess)
        {
            report.AppendLine(explanation.Value.UnverifiedNumbers.Count == 0
                ? "**Number check:** every number comes from the given results."
                : $"**Number check:** not in the given results: {string.Join(", ", explanation.Value.UnverifiedNumbers)}.").AppendLine();
        }

        report.AppendLine("## Native speaker review").AppendLine()
            .AppendLine("Grammar and spelling (1-5): ").AppendLine()
            .AppendLine("Natural for a business owner (1-5): ").AppendLine()
            .AppendLine("Correct ML terms (1-5): ").AppendLine()
            .AppendLine("Notes: ");

        var file = FileNameRegex().Replace(model, "-") + ".md";
        Console.WriteLine($"Wrote {context.WriteReport(Path.Combine("albanian-llm", file), report.ToString())}");
    }

    private static void AppendTask(StringBuilder report, string title, double seconds, string body)
    {
        report.AppendLine($"## {title}").AppendLine()
            .AppendLine($"Time: {seconds:0.0} s.").AppendLine()
            .AppendLine("```text").AppendLine(body).AppendLine("```").AppendLine();
        Console.WriteLine($"{title}: {seconds:0.0} s");
    }

    [GeneratedRegex("[^a-zA-Z0-9.-]")]
    private static partial Regex FileNameRegex();
}
