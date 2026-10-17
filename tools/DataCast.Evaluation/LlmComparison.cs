using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DataCast.Application.Common.Models;
using DataCast.Infrastructure.AI.Agent;
using Microsoft.Extensions.AI;

namespace DataCast.Evaluation;

// Side finding for Chapter 5: the same agent, prompts and safeguards with a local and a cloud model. Each model
// answers the 19 agent-plan questions, suggests questions and explains the churn results, several times because
// LLM output varies between runs. Writes docs/evaluation/llm-comparison.md, the raw results as .json, and a blind
// review sheet of the texts from the same runs. "llm-comparison report" rebuilds the report from the saved files.
internal static partial class LlmComparison
{
    private const string JsonFile = "llm-comparison.json";
    private const string SheetFile = "llm-review/review-sheet.md";
    private const string KeyFile = "llm-review/key.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    internal sealed record ModelRun(
        string Model, string Endpoint, int Run, List<AgentPlanEvaluation.CaseOutcome> Plans,
        List<string> Questions, double QuestionsSeconds, string? Summary, List<string> InventedNumbers, double SummarySeconds);

    public static async Task RunAsync(EvaluationContext context, int runs, IReadOnlyList<(string Model, string Endpoint)> models)
    {
        var (_, _, churnProfile) = await context.LoadAsync(AlbanianLlmEvaluation.Dataset);
        var results = new List<ModelRun>();

        foreach (var (model, endpoint) in models)
        {
            var log = new CapturingLogger<AnalysisAgent>();
            var (agent, client) = context.CreateAgent(model, endpoint, log);

            // A local model is loaded into memory on the first call; keep that out of the timings.
            await client.GetResponseAsync("OK", new ChatOptions { MaxOutputTokens = 5 });

            for (var run = 1; run <= runs; run++)
            {
                Console.WriteLine($"{model}, run {run}/{runs}");
                var plans = new List<AgentPlanEvaluation.CaseOutcome>();
                foreach (var testCase in AgentPlanEvaluation.Cases)
                {
                    if (await AgentPlanEvaluation.EvaluateAsync(context, agent, log, testCase) is { } outcome)
                        plans.Add(outcome);
                }

                var stopwatch = Stopwatch.StartNew();
                var questions = await agent.SuggestQuestionsAsync("telco-customer-churn", churnProfile, AnalysisSection.Predict, "sq");
                var questionsSeconds = stopwatch.Elapsed.TotalSeconds;

                stopwatch.Restart();
                var summary = await agent.ExplainAsync(AlbanianLlmEvaluation.Question, AlbanianLlmEvaluation.ChurnPlan, AlbanianLlmEvaluation.ChurnResult);
                var summarySeconds = stopwatch.Elapsed.TotalSeconds;

                results.Add(new ModelRun(model, endpoint, run, plans,
                    questions.IsSuccess ? questions.Value.Select(q => $"{q.Question} ({q.Reason})").ToList() : [], questionsSeconds,
                    summary.IsSuccess ? summary.Value.Text : null, summary.IsSuccess ? [.. summary.Value.UnverifiedNumbers] : [], summarySeconds));
                Console.WriteLine($"  {plans.Count(p => p.FullyRight)}/{plans.Count} plans fully correct");
            }
        }

        context.WriteReport(JsonFile, JsonSerializer.Serialize(results, JsonOptions));
        WriteReviewSheet(context, models.Select(m => m.Model).ToList(), results);
        await RebuildReportAsync(context);
    }

    // Report from the saved results and the reviewer's scores; no model is called.
    public static async Task RebuildReportAsync(EvaluationContext context)
    {
        var results = JsonSerializer.Deserialize<List<ModelRun>>(await File.ReadAllTextAsync(EvaluationPath(context, JsonFile)), JsonOptions)!;
        var models = results.Select(r => (r.Model, r.Endpoint)).Distinct().ToList();
        var scores = ReviewScores(context);
        Console.WriteLine($"Wrote {context.WriteReport("llm-comparison.md", Report(results.Max(r => r.Run), models, results, scores))}");
    }

    // The texts from every run under neutral labels in a random order, so knowing which model is local or cloud
    // cannot sway the scores. The label-to-model key is kept in a separate file.
    private static void WriteReviewSheet(EvaluationContext context, List<string> models, List<ModelRun> results)
    {
        var labels = models.OrderBy(_ => Random.Shared.Next()).Select((model, i) => (Model: model, Label: ((char)('A' + i)).ToString())).ToList();
        context.WriteReport(KeyFile, JsonSerializer.Serialize(labels.ToDictionary(l => l.Label, l => l.Model), JsonOptions));

        var sheet = new StringBuilder()
            .AppendLine("# Blind review: Albanian output")
            .AppendLine()
            .AppendLine("Texts written by two AI models for DataCast, under neutral labels. Do not open `key.json` before scoring.")
            .AppendLine("Score each model 1-5 over all its texts (5 = as a careful native speaker would write it) by writing the number")
            .AppendLine("after each colon at the bottom. Then run `dotnet run --project tools/DataCast.Evaluation -- llm-comparison report`.")
            .AppendLine()
            .AppendLine("## The results the summaries had to explain")
            .AppendLine()
            .AppendLine("```text")
            .AppendLine(ResultFacts.Format(AlbanianLlmEvaluation.Question, AlbanianLlmEvaluation.ChurnPlan, AlbanianLlmEvaluation.ChurnResult).Trim())
            .AppendLine("```")
            .AppendLine();

        foreach (var run in results.Select(r => r.Run).Distinct())
        {
            foreach (var (model, label) in labels.OrderBy(l => l.Label))
            {
                var result = results.Single(r => r.Model == model && r.Run == run);
                sheet.AppendLine($"## Run {run}, model {label}").AppendLine()
                    .AppendLine("Suggested business questions (question, then the reason):").AppendLine();
                result.Questions.Select((q, i) => $"{i + 1}. {q}").ToList().ForEach(q => sheet.AppendLine(q));
                if (result.Questions.Count == 0)
                    sheet.AppendLine("(no readable answer)");
                sheet.AppendLine().AppendLine("Summary of the results:").AppendLine()
                    .AppendLine($"> {result.Summary ?? "(no summary)"}").AppendLine();
            }
        }

        sheet.AppendLine("## Scores").AppendLine();
        foreach (var (_, label) in labels.OrderBy(l => l.Label))
        {
            foreach (var field in ReviewFields)
                sheet.AppendLine($"Model {label} - {field} (1-5): ").AppendLine();
        }
        sheet.AppendLine("Notes: ");

        Console.WriteLine($"Wrote {context.WriteReport(SheetFile, sheet.ToString())}");
    }
    private static string Report(
        int runs, IReadOnlyList<(string Model, string Endpoint)> models, List<ModelRun> results, Dictionary<(string Model, string Field), string> scores)
    {
        var byModel = models.Select(m => (m.Model, m.Endpoint, Runs: results.Where(r => r.Model == m.Model).ToList())).ToList();
        var questions = byModel[0].Runs[0].Plans.Count(p => p.Case.Answerable);
        var report = new StringBuilder();

        report.AppendLine("# Local vs cloud LLM in the DataCast agent")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation llm-comparison {runs}`. Every model runs inside the real agent")
            .AppendLine("with the same prompts, plan normalizer, validator (one retry) and number guard. It sees only the dataset profile, never rows.")
            .AppendLine($"Each model answered the {questions} Albanian business questions of the agent-plan evaluation, suggested questions for the")
            .AppendLine($"Telco dataset and explained the Telco churn results, {(runs == 1 ? "once" : $"{runs} times")}, because LLM output varies between runs. Values are the")
            .AppendLine("mean over the runs, with the range in brackets. The raw results are in `llm-comparison.json`. Language scores come from a")
            .AppendLine("blind review of the texts from these same runs (`llm-review/review-sheet.md`).")
            .AppendLine();

        report.AppendLine("| Model | Where it runs |").AppendLine("|---|---|");
        foreach (var (model, endpoint, _) in byModel)
            report.AppendLine($"| `{model}` | {Where(endpoint)} |");
        report.AppendLine();

        var header = "| Measure | " + string.Join(" | ", byModel.Select(m => $"`{m.Model}`")) + " |";
        var divider = "|---|" + string.Join("", byModel.Select(_ => "---|"));

        void Row(string name, Func<List<ModelRun>, string> value) =>
            report.AppendLine($"| {name} | {string.Join(" | ", byModel.Select(m => value(m.Runs)))} |");

        report.AppendLine("## Planning: business question to ML task").AppendLine().AppendLine(header).AppendLine(divider);
        Row("Fully correct plan", r => Share(r, p => p.FullyRight));
        Row("Correct task type", r => Share(r, p => p.TaskRight));
        Row("Correct target column", r => Share(r, p => p.TargetRight));
        Row("Valid plan (at most one retry)", r => Share(r, p => p.Valid));
        Row("Valid on the first try", r => Share(r, p => p.FirstTry));
        Row("Questions right in every run", r => $"{Consistent(r)}/{questions}");
        Row("Answerable questions wrongly refused", r => Share(r, p => p.Refused));
        Row("Unanswerable questions refused", r => Share(r, p => p.Refused, answerable: false));
        Row("Time per question", r => Seconds(r.SelectMany(x => x.Plans).Select(p => p.Seconds)));
        report.AppendLine();

        report.AppendLine("## Writing: suggestions and summaries").AppendLine().AppendLine(header).AppendLine(divider);
        Row("Suggested questions readable", r => $"{r.Count(x => x.Questions.Count > 0)}/{r.Count}");
        Row("Time for suggestions", r => Seconds(r.Select(x => x.QuestionsSeconds)));
        Row("Summary written", r => $"{r.Count(x => x.Summary is not null)}/{r.Count}");
        Row("Summaries with an invented number", r => $"{r.Count(x => x.Summary is not null && x.InventedNumbers.Count > 0)}/{r.Count(x => x.Summary is not null)}");
        Row("Time for a summary", r => Seconds(r.Select(x => x.SummarySeconds)));
        foreach (var field in ReviewFields)
            Row($"{field} (blind native speaker review, 1-5)", r => scores.GetValueOrDefault((r[0].Model, field), "pending"));
        report.AppendLine();

        report.AppendLine("## Safeguards: how often the deterministic layer stepped in").AppendLine().AppendLine(header).AppendLine(divider);
        Row("Plans rejected by the validator", r => PerRun(r, x => x.Plans.Sum(p => p.Rejections)));
        Row("Task types corrected from the target column", r => PerRun(r, x => x.Plans.Sum(p => p.Corrections)));
        Row("Invented numbers flagged in summaries", r => PerRun(r, x => x.InventedNumbers.Count));
        report.AppendLine();

        report.AppendLine("## Per question").AppendLine()
            .AppendLine("Runs in which the outcome was right: a fully correct plan, or a refusal for a question the data cannot answer.").AppendLine()
            .AppendLine("| Dataset | Question | " + string.Join(" | ", byModel.Select(m => $"`{m.Model}`")) + " |")
            .AppendLine("|---|---|" + string.Join("", byModel.Select(_ => "---|")));
        foreach (var testCase in byModel[0].Runs[0].Plans.Select(p => p.Case))
        {
            var cells = byModel.Select(m =>
            {
                var right = m.Runs.Count(r => r.Plans.Any(p => p.Case.Question == testCase.Question && p.FullyRight));
                return $"{right}/{m.Runs.Count}";
            });
            report.AppendLine($"| {Path.GetFileNameWithoutExtension(testCase.File)} | {testCase.Question} | {string.Join(" | ", cells)} |");
        }
        report.AppendLine();

        report.AppendLine("## Trade-offs beyond the numbers").AppendLine()
            .AppendLine("| | Local model | Cloud model |")
            .AppendLine("|---|---|---|")
            .AppendLine("| Data leaving the machine | None | Dataset profile: column names and summary statistics (never rows) |")
            .AppendLine("| Internet | Not needed | Needed for every call |")
            .AppendLine("| Hardware | Needs memory and ideally a GPU; slow on a CPU-only laptop | None beyond a browser |")
            .AppendLine("| Cost | Hardware and electricity, then free | Free tier with usage limits; paid beyond it |")
            .AppendLine("| Reproducibility | Fixed model weights | Provider can update or retire a model |")
            .AppendLine("| Access | Download once | Account sign-up (phone verification rejected a Kosovo +383 number) |")
            .AppendLine("| Vendor | Independent | Tied to the provider's terms and catalogue |")
            .AppendLine();

        report.AppendLine("## Limitations").AppendLine()
            .AppendLine("- The comparison mixes two factors: model size (4B vs 31B parameters) and hardware (CPU laptop vs cloud servers).")
            .AppendLine("  Quality differences come mainly from size, speed differences mainly from hardware; a local GPU workstation can run")
            .AppendLine("  open-weight models such as gemma4:31b too.")
            .AppendLine($"- {questions} questions on 9 public datasets and {runs} runs per model: enough to compare these models in this platform,")
            .AppendLine("  not to rank LLMs in general.")
            .AppendLine("- Language quality is judged by one native speaker on one dataset.")
            .AppendLine("- Cloud timings include the network and depend on the provider's load at the time of the run.");

        return report.ToString();
    }

    private static readonly string[] ReviewFields = ["Grammar and spelling", "Natural for a business owner", "Correct ML terms"];

    // "17.3/19 (16-18)": mean count of plans per run that pass, and the range over the runs.
    private static string Share(List<ModelRun> runs, Func<AgentPlanEvaluation.CaseOutcome, bool> passes, bool answerable = true)
    {
        var counts = runs.Select(r => r.Plans.Where(p => p.Case.Answerable == answerable).Count(passes)).ToList();
        var total = runs[0].Plans.Count(p => p.Case.Answerable == answerable);
        if (total == 0)
            return "-";
        var mean = counts.Average();
        var range = counts.Min() == counts.Max() ? "" : $" ({counts.Min()}-{counts.Max()})";
        return $"{F(mean)}/{total}{range}, {100 * mean / total:0}%";
    }

    private static string PerRun(List<ModelRun> runs, Func<ModelRun, int> count)
    {
        var counts = runs.Select(count).ToList();
        return counts.Min() == counts.Max() ? $"{counts[0]} per run" : $"{F(counts.Average())} per run ({counts.Min()}-{counts.Max()})";
    }

    private static int Consistent(List<ModelRun> runs) =>
        runs[0].Plans.Count(p => p.Case.Answerable && runs.All(r => r.Plans.Any(q => q.Case.Question == p.Case.Question && q.FullyRight)));

    private static string Seconds(IEnumerable<double> values)
    {
        var list = values.ToList();
        return $"{list.Average():0.0} s (max {list.Max():0.0} s)";
    }

    private static string F(double value) => value.ToString(value % 1 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture);

    private static string Where(string endpoint) =>
        EvaluationContext.IsLocal(endpoint)
            ? $"Local Ollama in Docker, {Environment.ProcessorCount} logical CPUs, no GPU"
            : $"Ollama Cloud ({endpoint})";

    // "Model A - Grammar and spelling (1-5): 4" lines from the review sheet, mapped back to models with the key.
    private static Dictionary<(string Model, string Field), string> ReviewScores(EvaluationContext context)
    {
        var sheet = EvaluationPath(context, SheetFile);
        var key = EvaluationPath(context, KeyFile);
        if (!File.Exists(sheet) || !File.Exists(key))
            return [];

        var models = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(key))!;
        return ScoreRegex().Matches(File.ReadAllText(sheet))
            .Where(m => m.Groups[3].Value.Length > 0 && models.ContainsKey(m.Groups[1].Value))
            .ToDictionary(m => (models[m.Groups[1].Value], m.Groups[2].Value.Trim()), m => m.Groups[3].Value);
    }

    private static string EvaluationPath(EvaluationContext context, string relativePath) =>
        Path.Combine(context.RepositoryRoot, "docs", "evaluation", relativePath);

    [GeneratedRegex(@"^Model ([A-Z]) - (.+?) \(1-5\):[ \t]*([1-5](?:[.,]\d)?)?", RegexOptions.Multiline)]
    private static partial Regex ScoreRegex();
}