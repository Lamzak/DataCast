using System.Diagnostics;
using System.Text;
using DataCast.Domain.Enums;
using DataCast.Infrastructure.AI.Agent;

namespace DataCast.Evaluation;

// Research question, part 1: can the agent turn business questions into the right ML task? Each case has the
// correct task type(s), target and, for forecasts, date column. Writes docs/evaluation/agent-plans/<model>.md.
internal static class AgentPlanEvaluation
{
    private const MlTaskType Binary = MlTaskType.BinaryClassification;
    private const MlTaskType Multiclass = MlTaskType.MulticlassClassification;
    private const MlTaskType Regression = MlTaskType.Regression;
    private const MlTaskType Forecast = MlTaskType.Forecasting;

    // Target names are matched case-insensitively and as a prefix, for long Excel headers.
    internal sealed record PlanCase(string File, string Question, MlTaskType[] Tasks, string Target, string? DateColumn = null);

    internal static readonly PlanCase[] Cases =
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
    // How one question went for one model; a plan is fully right when task, target and (for forecasts) date match.
    internal sealed record CaseOutcome(
        PlanCase Case, bool Valid, bool FirstTry, bool TaskRight, bool TargetRight, bool FullyRight,
        int Corrections, int Rejections, double Seconds, string Task, string Target, string Outcome, List<string> Notes);

    public static async Task RunAsync(EvaluationContext context, string model, string endpoint)
    {
        var log = new CapturingLogger<AnalysisAgent>();
        var (agent, _) = context.CreateAgent(model, endpoint, log);

        var outcomes = new List<CaseOutcome>();
        foreach (var testCase in Cases)
        {
            if (await EvaluateAsync(context, agent, log, testCase) is not { } outcome)
                continue;
            outcomes.Add(outcome);
            Console.WriteLine($"{testCase.Question} -> {outcome.Outcome} ({outcome.Seconds:0} s)");
        }

        var run = outcomes.Count;
        string Rate(Func<CaseOutcome, bool> counted)
        {
            var n = outcomes.Count(counted);
            return run == 0 ? "-" : $"{n}/{run} ({100.0 * n / run:0}%)";
        }

        var report = new StringBuilder()
            .AppendLine($"# Agent plan evaluation: `{model}`")
            .AppendLine()
            .AppendLine($"Generated {DateTime.Now:yyyy-MM-dd} by `tools/DataCast.Evaluation agent-plans`, {(EvaluationContext.IsLocal(endpoint) ? "local model on CPU" : endpoint)}.")
            .AppendLine("Each business question (in Albanian) goes through the real agent: the model sees only the dataset profile, its JSON plan is")
            .AppendLine("normalized and validated against the profile, with one retry on rejection. When the target column allows only one task type")
            .AppendLine("(e.g. two values means yes/no), the normalizer replaces a mislabelled one. A plan is correct when the task type, the target")
            .AppendLine("column and, for forecasts, the date column match the expected answer.")
            .AppendLine()
            .AppendLine("| Measure | Result |")
            .AppendLine("|---|---|")
            .AppendLine($"| Valid plan (after at most one retry) | {Rate(o => o.Valid)} |")
            .AppendLine($"| Valid on the first try | {Rate(o => o.FirstTry)} |")
            .AppendLine($"| Correct task type | {Rate(o => o.TaskRight)} |")
            .AppendLine($"| Correct target column | {Rate(o => o.TargetRight)} |")
            .AppendLine($"| Fully correct plan | {Rate(o => o.FullyRight)} |")
            .AppendLine($"| Task type corrected from the target column | {Rate(o => o.Corrections > 0)} |")
            .AppendLine($"| Average time per question | {(run == 0 ? 0 : outcomes.Average(o => o.Seconds)):0} s |")
            .AppendLine()
            .AppendLine("| Dataset | Question | Expected | Task | Target | Outcome | Seconds |")
            .AppendLine("|---|---|---|---|---|---|---|");
        foreach (var o in outcomes)
        {
            report.AppendLine($"| {Path.GetFileNameWithoutExtension(o.Case.File)} | {o.Case.Question} | {string.Join(" / ", o.Case.Tasks)}: {o.Case.Target} " +
                              $"| {o.Task} | {o.Target} | {o.Outcome} | {o.Seconds:0} |");
        }

        var notes = outcomes.SelectMany(o => o.Notes).ToList();
        if (notes.Count > 0)
        {
            report.AppendLine().AppendLine("## Error analysis").AppendLine();
            notes.ForEach(n => report.AppendLine(n));
        }

        var file = EvaluationContext.FileName(model) + ".md";
        Console.WriteLine($"Wrote {context.WriteReport(Path.Combine("agent-plans", file), report.ToString())}");
    }

    // Runs one question through the agent; null when the sample file is not downloaded.
    internal static async Task<CaseOutcome?> EvaluateAsync(
        EvaluationContext context, AnalysisAgent agent, CapturingLogger<AnalysisAgent> log, PlanCase testCase)
    {
        if (!context.SampleExists(testCase.File))
        {
            Console.WriteLine($"Skipped: {testCase.File} not downloaded.");
            return null;
        }

        var (_, _, profile) = await context.LoadAsync(testCase.File);
        log.Messages.Clear();
        var stopwatch = Stopwatch.StartNew();
        var result = await agent.PlanAsync(Path.GetFileNameWithoutExtension(testCase.File), profile, testCase.Question, "sq");
        stopwatch.Stop();

        // Rejected or corrected attempts, from the agent's own log.
        var attempts = log.Messages.Where(m => m.StartsWith("Plan attempt")).ToList();
        var notes = attempts.Select(m => $"- **{testCase.Question}**: {m}").ToList();
        var corrections = attempts.Count(m => m.Contains(" corrected: "));
        var rejections = attempts.Count(m => m.Contains(" rejected "));

        if (result.IsFailure)
        {
            return new CaseOutcome(testCase, false, false, false, false, false, corrections, rejections,
                stopwatch.Elapsed.TotalSeconds, "-", "-", $"no plan: {result.FirstError!.Code}", notes);
        }

        var plan = result.Value.Plan;
        var isTask = testCase.Tasks.Contains(plan.TaskType);
        var isTarget = plan.TargetColumn.StartsWith(testCase.Target, StringComparison.OrdinalIgnoreCase);
        var isFully = isTask && isTarget && (testCase.DateColumn is null || plan.DateColumn == testCase.DateColumn);
        if (!isFully)
            notes.Insert(0, $"- **{testCase.Question}**: chose `{plan.TargetColumn}` ({plan.TaskType}). Model's reasoning: \"{plan.Reasoning}\"");

        return new CaseOutcome(testCase, true, result.Value.Attempts == 1, isTask, isTarget, isFully, corrections, rejections,
            stopwatch.Elapsed.TotalSeconds, $"{plan.TaskType}{Mark(isTask)}", $"{plan.TargetColumn}{Mark(isTarget)}",
            $"{(isFully ? "correct" : "wrong")} ({result.Value.Attempts} attempt(s))", notes);
    }

    private static string Mark(bool correct) => correct ? string.Empty : " (x)";
}