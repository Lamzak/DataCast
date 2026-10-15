using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.AI.Agent;
using Microsoft.Extensions.Options;

namespace DataCast.Evaluation;

// Research question, part 1: can the agent turn business questions into the right ML task? Each case has the
// correct task type(s), target and, for forecasts, date column. Writes docs/evaluation/agent-plans/<model>.md.
internal static partial class AgentPlanEvaluation
{
    private const MlTaskType Binary = MlTaskType.BinaryClassification;
    private const MlTaskType Multiclass = MlTaskType.MulticlassClassification;
    private const MlTaskType Regression = MlTaskType.Regression;
    private const MlTaskType Forecast = MlTaskType.Forecasting;

    // Target names are matched case-insensitively and as a prefix, for long Excel headers.
    private sealed record PlanCase(string File, string Question, MlTaskType[] Tasks, string Target, string? DateColumn = null);

    private static readonly PlanCase[] Cases =
    [
        new("classification/telco-customer-churn.csv", "Cilët klientë ka gjasa të largohen?", [Binary], "Churn"),
        new("classification/telco-customer-churn.csv", "Sa do të paguajë një klient në muaj?", [Regression], "MonthlyCharges"),
        new("classification/telco-customer-churn.csv", "Cilën metodë pagese ka gjasa të zgjedhë një klient?", [Multiclass], "PaymentMethod"),
        new("classification/bank-marketing.csv", "Cilët klientë do ta pranojnë depozitën me afat?", [Binary], "y"),
        new("classification/bank-marketing.csv", "Sa do të zgjasë telefonata me klientin?", [Regression], "duration"),
        new("classification/credit-card-default.xls", "Cilët klientë nuk do ta paguajnë kredinë muajin e ardhshëm?", [Binary], "default payment next month"),
        new("classification/credit-card-default.xls", "Sa limit krediti duhet t'i japim një klienti?", [Regression], "LIMIT_BAL"),
        new("regression/california-housing.csv", "Sa kushton një shtëpi në një zonë të caktuar?", [Regression], "median_house_value"),
        new("regression/california-housing.csv", "Sa afër oqeanit ndodhet një zonë?", [Multiclass], "ocean_proximity"),
        new("regression/wine-quality-red.csv", "Çfarë cilësie do të ketë vera?", [Regression, Multiclass], "quality"),
        new("regression/wine-quality-red.csv", "Sa alkool do të ketë vera?", [Regression], "alcohol"),
        new("regression/concrete-strength.xls", "Sa i fortë do të jetë betoni?", [Regression], "Concrete compressive strength"),
        new("forecasting/airline-passengers.csv", "Sa pasagjerë do të kemi në 12 muajt e ardhshëm?", [Forecast], "Passengers", "Month"),
        new("forecasting/monthly-car-sales.csv", "Sa vetura do të shesim vitin e ardhshëm?", [Forecast], "Sales", "Month"),
        new("forecasting/champagne-sales-kosovo-format.csv", "Parashiko shitjet për 6 muajt e ardhshëm.", [Forecast], "Shitjet (EUR)", "Data"),
        new("forecasting/kosovo-trade-monthly.xlsx", "Si do të ecin eksportet e Kosovës vitin e ardhshëm?", [Forecast], "2 Eksportet (FOB)", "Column1"),
        new("forecasting/kosovo-trade-monthly.xlsx", "Sa do të importojë Kosova në tre muajt e ardhshëm?", [Forecast], "3 Importet (CIF)", "Column1"),
        new("forecasting/kosovo-electricity-monthly.xlsx", "Sa energji elektrike do të konsumohet në muajt e ardhshëm?", [Forecast], "Konsumi i energjisë Elektrike", "Period"),
        new("forecasting/daily-female-births.csv", "Sa lindje do të ketë në 30 ditët e ardhshme?", [Forecast], "Births", "Date")
    ];

    public static async Task RunAsync(EvaluationContext context, string model, string endpoint)
    {
        var settings = new LlmEndpointOptions
        {
            Endpoint = endpoint,
            Model = model,
            ApiKey = endpoint.Contains("localhost") ? null : Environment.GetEnvironmentVariable("OLLAMA_API_KEY") ?? context.WriterApiKey
        };
        var client = ChatClientFactory.Create(settings);
        var log = new CapturingLogger<AnalysisAgent>();
        var agent = new AnalysisAgent(client, client, new AnalysisPlanValidator(),
            Options.Create(new LlmOptions { Planner = settings, Writer = settings }), log);

        var rows = new List<string>();
        var notes = new List<string>();
        int run = 0, valid = 0, firstTry = 0, taskRight = 0, targetRight = 0, fullyRight = 0, corrected = 0;
        var seconds = new List<double>();

        foreach (var testCase in Cases)
        {
            if (!context.SampleExists(testCase.File))
            {
                Console.WriteLine($"Skipped: {testCase.File} not downloaded.");
                continue;
            }

            var (_, _, profile) = await context.LoadAsync(testCase.File);
            log.Messages.Clear();
            var stopwatch = Stopwatch.StartNew();
            var result = await agent.PlanAsync(Path.GetFileNameWithoutExtension(testCase.File), profile, testCase.Question, "sq");
            stopwatch.Stop();
            seconds.Add(stopwatch.Elapsed.TotalSeconds);
            run++;

            string task = "-", target = "-", outcome;
            if (result.IsSuccess)
            {
                var plan = result.Value.Plan;
                var isTask = testCase.Tasks.Contains(plan.TaskType);
                var isTarget = plan.TargetColumn.StartsWith(testCase.Target, StringComparison.OrdinalIgnoreCase);
                var isDate = testCase.DateColumn is null || plan.DateColumn == testCase.DateColumn;

                valid++;
                if (result.Value.Attempts == 1) firstTry++;
                if (isTask) taskRight++;
                if (isTarget) targetRight++;
                if (isTask && isTarget && isDate) fullyRight++;

                task = $"{plan.TaskType}{Mark(isTask)}";
                target = $"{plan.TargetColumn}{Mark(isTarget)}";
                outcome = isTask && isTarget && isDate ? $"correct ({result.Value.Attempts} attempt(s))" : $"wrong ({result.Value.Attempts} attempt(s))";
                if (!(isTask && isTarget && isDate))
                    notes.Add($"- **{testCase.Question}**: chose `{plan.TargetColumn}` ({plan.TaskType}). Model's reasoning: \"{plan.Reasoning}\"");
            }
            else
            {
                outcome = $"no plan: {result.FirstError!.Code}";
            }

            if (log.Messages.Any(m => m.Contains(" corrected: ")))
                corrected++;

            // Rejected or corrected attempts, from the agent's own log.
            foreach (var rejection in log.Messages.Where(m => m.StartsWith("Plan attempt")))
                notes.Add($"- **{testCase.Question}**: {rejection}");

            rows.Add($"| {Path.GetFileNameWithoutExtension(testCase.File)} | {testCase.Question} | {string.Join(" / ", testCase.Tasks)}: {testCase.Target} " +
                     $"| {task} | {target} | {outcome} | {stopwatch.Elapsed.TotalSeconds:0} |");
            Console.WriteLine($"{testCase.Question} -> {outcome} ({stopwatch.Elapsed.TotalSeconds:0} s)");
        }

        string Rate(int n) => run == 0 ? "-" : $"{n}/{run} ({100.0 * n / run:0}%)";

        var report = new StringBuilder()
            .AppendLine($"# Agent plan evaluation: `{model}`")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation agent-plans`, {(endpoint.Contains("localhost") ? "local model on CPU" : endpoint)}.")
            .AppendLine("Each business question (in Albanian) goes through the real agent: the model sees only the dataset profile, its JSON plan is")
            .AppendLine("normalized and validated against the profile, with one retry on rejection. When the target column allows only one task type")
            .AppendLine("(e.g. two values means yes/no), the normalizer replaces a mislabelled one. A plan is correct when the task type, the target")
            .AppendLine("column and, for forecasts, the date column match the expected answer.")
            .AppendLine()
            .AppendLine("| Measure | Result |")
            .AppendLine("|---|---|")
            .AppendLine($"| Valid plan (after at most one retry) | {Rate(valid)} |")
            .AppendLine($"| Valid on the first try | {Rate(firstTry)} |")
            .AppendLine($"| Correct task type | {Rate(taskRight)} |")
            .AppendLine($"| Correct target column | {Rate(targetRight)} |")
            .AppendLine($"| Fully correct plan | {Rate(fullyRight)} |")
            .AppendLine($"| Task type corrected from the target column | {Rate(corrected)} |")
            .AppendLine($"| Average time per question | {(seconds.Count == 0 ? 0 : seconds.Average()):0} s |")
            .AppendLine()
            .AppendLine("| Dataset | Question | Expected | Task | Target | Outcome | Seconds |")
            .AppendLine("|---|---|---|---|---|---|---|");
        rows.ForEach(r => report.AppendLine(r));

        if (notes.Count > 0)
        {
            report.AppendLine().AppendLine("## Error analysis").AppendLine();
            notes.ForEach(n => report.AppendLine(n));
        }

        var file = FileNameRegex().Replace(model, "-") + ".md";
        Console.WriteLine($"Wrote {context.WriteReport(Path.Combine("agent-plans", file), report.ToString())}");
    }

    private static string Mark(bool correct) => correct ? string.Empty : " (x)";

    [GeneratedRegex("[^a-zA-Z0-9.-]")]
    private static partial Regex FileNameRegex();
}
