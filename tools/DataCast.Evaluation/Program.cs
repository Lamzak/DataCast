using DataCast.Evaluation;

// Thesis evaluation tool (Chapter 5). Reports are written to docs/evaluation.
//   dotnet run --project tools/DataCast.Evaluation -- forecasting
//   dotnet run --project tools/DataCast.Evaluation -- prediction [seconds per case]
//   dotnet run --project tools/DataCast.Evaluation -- albanian-llm [model] [endpoint]
//   dotnet run --project tools/DataCast.Evaluation -- agent-plans [model] [endpoint]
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
    default:
        Console.WriteLine("Commands: forecasting | prediction [seconds] | albanian-llm [model] [endpoint] | agent-plans [model] [endpoint]");
        return 1;
}

return 0;
