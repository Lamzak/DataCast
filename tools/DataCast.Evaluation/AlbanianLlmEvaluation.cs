using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Serialization;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Infrastructure.AI;
using DataCast.Infrastructure.AI.Prompts;
using Microsoft.Extensions.AI;

namespace DataCast.Evaluation;

// Week-1 check from the plan: can a local model write good Albanian for DataCast? Runs three agent tasks on the
// Telco profile and writes docs/evaluation/albanian-llm/<model>.md for a native speaker to judge, with two automatic
// checks: the JSON plan must pass AnalysisPlanValidator, and the report may only use numbers it was given.
internal static partial class AlbanianLlmEvaluation
{
    private const string Dataset = "classification/telco-customer-churn.csv";
    private const string Question = "Cilët klientë ka gjasa të largohen?";

    // Results of the Telco churn analysis run in the app on 2026-10-14 (1,409 held-out test rows).
    private const string ChurnFacts = """
        Question: which customers are likely to leave (Churn = Yes).
        Accuracy: 81.3% (the simple baseline that always says "No" gets 74.2%).
        AUC: 0.85 (0.5 = chance, 1 = perfect).
        Recall: 55.5% of the customers who really left were found by the model.
        Most important factors: Contract 40%, tenure (months as a customer) 19%, InternetService 14%, TechSupport 6%.
        Tested on 1409 customers the model had not seen.
        """;

    public static async Task RunAsync(EvaluationContext context, string model, string endpoint)
    {
        if (!context.SampleExists(Dataset))
        {
            Console.WriteLine($"{Dataset} not downloaded (run data/samples/download.ps1).");
            return;
        }

        var (_, _, profile) = await context.LoadAsync(Dataset);
        var profileText = ProfilePromptFormatter.Format("telco-customer-churn", profile);

        // Ollama Cloud needs a key: OLLAMA_API_KEY, or the web app's user secret Llm:Writer:ApiKey.
        var client = ChatClientFactory.Create(new LlmEndpointOptions
        {
            Endpoint = endpoint,
            Model = model,
            ApiKey = endpoint.Contains("localhost") ? null : Environment.GetEnvironmentVariable("OLLAMA_API_KEY") ?? context.WriterApiKey
        });
        var where = endpoint.Contains("localhost") ? $"locally on {Environment.ProcessorCount} logical CPUs, no GPU" : $"on {endpoint}";

        var report = new StringBuilder()
            .AppendLine($"# Albanian output test: `{model}`")
            .AppendLine()
            .AppendLine($"Run {DateTime.Now:yyyy-MM-dd HH:mm} by `tools/DataCast.Evaluation albanian-llm`, {where}.")
            .AppendLine("The model only sees the dataset profile (names, types, summary statistics), never rows.")
            .AppendLine();

        var warmUp = await TimedAsync(client, "Reply with: OK", json: false);
        report.AppendLine($"Model load and first reply: {warmUp.Seconds:0.0} s.").AppendLine();
        Console.WriteLine($"Loaded {model} in {warmUp.Seconds:0.0} s");

        // 1. Business questions from the profile.
        var questions = await TimedAsync(client, AgentPrompts.SuggestQuestions(profileText), json: false);
        AppendTask(report, "1. Suggested business questions", questions);

        // 2. Plan for a business question, checked by the same validator the app uses.
        var plan = await TimedAsync(client, AgentPrompts.Plan(profileText, Question), json: true);
        AppendTask(report, $"2. Plan for \"{Question}\"", plan);
        report.AppendLine(PlanCheck(plan.Text, profile)).AppendLine();

        // 3. Plain-language explanation of real results; every number must come from the facts.
        var explanation = await TimedAsync(client, AgentPrompts.Explain(ChurnFacts), json: false);
        AppendTask(report, "3. Explanation of the churn results", explanation);
        report.AppendLine(NumberCheck(explanation.Text, ChurnFacts)).AppendLine();

        report.AppendLine("## Native speaker review").AppendLine()
            .AppendLine("Grammar and spelling (1-5): ").AppendLine()
            .AppendLine("Natural for a business owner (1-5): ").AppendLine()
            .AppendLine("Correct ML terms (1-5): ").AppendLine()
            .AppendLine("Notes: ");

        var file = Regex.Replace(model, "[^a-zA-Z0-9.-]", "-") + ".md";
        Console.WriteLine($"Wrote {context.WriteReport(Path.Combine("albanian-llm", file), report.ToString())}");
    }

    private sealed record Reply(string Text, double Seconds, long? OutputTokens);

    private static async Task<Reply> TimedAsync(IChatClient client, string prompt, bool json)
    {
        var options = new ChatOptions
        {
            Temperature = 0.2f,
            ResponseFormat = json ? ChatResponseFormat.Json : ChatResponseFormat.Text
        };

        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetResponseAsync(
            [new ChatMessage(ChatRole.System, AgentPrompts.System("sq")), new ChatMessage(ChatRole.User, prompt)],
            options);
        stopwatch.Stop();

        return new Reply(response.Text.Trim(), stopwatch.Elapsed.TotalSeconds, response.Usage?.OutputTokenCount);
    }

    private static void AppendTask(StringBuilder report, string title, Reply reply)
    {
        var speed = reply.OutputTokens is > 0 ? $", {reply.OutputTokens / reply.Seconds:0.0} tokens/s" : string.Empty;
        report.AppendLine($"## {title}").AppendLine()
            .AppendLine($"Time: {reply.Seconds:0.0} s{speed}.").AppendLine()
            .AppendLine("```text").AppendLine(reply.Text).AppendLine("```").AppendLine();
        Console.WriteLine($"{title}: {reply.Seconds:0.0} s{speed}");
    }

    private static string PlanCheck(string json, DatasetProfile profile)
    {
        AnalysisPlan? plan;
        try
        {
            plan = JsonDefaults.Deserialize<AnalysisPlan>(json.Trim().Trim('`').Replace("json\n", string.Empty));
        }
        catch (JsonException ex)
        {
            return $"**Plan check: invalid JSON** ({ex.Message.Split('.')[0]}).";
        }

        if (plan is null)
            return "**Plan check: empty.**";

        var validation = new AnalysisPlanValidator().Validate(new PlanValidationInput(plan, profile));
        var errors = validation.IsValid ? "valid" : "rejected: " + string.Join(", ", validation.Errors.Select(e => e.ErrorCode));
        return $"**Plan check:** {errors}. Task `{plan.TaskType}`, target `{plan.TargetColumn}`, " +
               $"{plan.FeatureColumns.Count} features, identifier excluded: {!plan.FeatureColumns.Contains("customerID")}.";
    }

    // Numbers in the answer that do not appear in the facts (list markers 1 to 6 are allowed).
    private static string NumberCheck(string text, string facts)
    {
        var allowed = Numbers(facts).ToHashSet();
        var invented = Numbers(text).Where(n => !allowed.Contains(n) && !IsListMarker(n)).Distinct().ToList();
        return invented.Count == 0
            ? "**Number check:** every number comes from the given results."
            : $"**Number check:** {invented.Count} number(s) not in the given results: {string.Join(", ", invented.Select(n => n.ToString(CultureInfo.InvariantCulture)))}.";
    }

    private static bool IsListMarker(double n) => n is >= 1 and <= 6 && n == Math.Floor(n);

    // "81,3" and "81.3" are the same number; thousands separators are not used in the facts.
    private static IEnumerable<double> Numbers(string text) =>
        NumberRegex().Matches(text).Select(m => double.Parse(m.Value.Replace(',', '.'), CultureInfo.InvariantCulture));

    [GeneratedRegex(@"\d+(?:[.,]\d+)?")]
    private static partial Regex NumberRegex();
}
