using DataCast.Evaluation;

// Thesis evaluation tool (Chapter 5). Reports are written to docs/evaluation.
//   dotnet run --project tools/DataCast.Evaluation -- forecasting
//   dotnet run --project tools/DataCast.Evaluation -- prediction [seconds per case]
//   dotnet run --project tools/DataCast.Evaluation -- albanian-llm [model] [endpoint]
//   dotnet run --project tools/DataCast.Evaluation -- agent-plans [model] [endpoint]
//   dotnet run --project tools/DataCast.Evaluation -- llm-comparison [runs] [model@endpoint ...]
//   dotnet run --project tools/DataCast.Evaluation -- llm-comparison report   (rebuild from saved results and review scores)
var context = new EvaluationContext();

switch (args.FirstOrDefault() ?? "forecasting")
{
    case "forecasting":
        await ForecastingEvaluation.RunAsync(context);
        break;
    case "albanian-llm":
        await AlbanianLlmEvaluation.RunAsync(
            context,
            model: args.ElementAtOrDefault(1) ?? "gemma3:4b",
            endpoint: args.ElementAtOrDefault(2) ?? "http://localhost:11434");
        break;
    case "prediction":
        await PredictionEvaluation.RunAsync(context, seconds: int.TryParse(args.ElementAtOrDefault(1), out var s) ? s : 60);
        break;
    case "agent-plans":
        await AgentPlanEvaluation.RunAsync(
            context,
            model: args.ElementAtOrDefault(1) ?? "gemma3:4b",
            endpoint: args.ElementAtOrDefault(2) ?? "http://localhost:11434");
        break;
    case "llm-comparison" when args.ElementAtOrDefault(1) == "report":
        await LlmComparison.RebuildReportAsync(context);
        break;
    case "llm-comparison":
        // Defaults: the local planner model against the cloud writer model.
        var models = args.Skip(2).Select(a => a.Split('@', 2)).Select(p => (Model: p[0], Endpoint: p[1])).ToList();
        if (models.Count == 0)
            models = [("gemma3:4b", "http://localhost:11434"), ("gemma4:31b", "https://ollama.com")];
        await LlmComparison.RunAsync(context, runs: int.TryParse(args.ElementAtOrDefault(1), out var r) ? r : 3, models);
        break;
    default:
        Console.WriteLine("Commands: forecasting | prediction [seconds] | albanian-llm [model] [endpoint] | agent-plans [model] [endpoint] | llm-comparison [runs] [model@endpoint ...]");
        return 1;
}

return 0;
