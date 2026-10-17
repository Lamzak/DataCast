using System.Diagnostics;
using System.Text.Json;
using DataCast.Application.Common.Interfaces;
using DataCast.Application.Common.Models;
using DataCast.Application.Common.Results;
using DataCast.Application.Features.Agent;
using DataCast.Application.Features.Analyses.Validation;
using DataCast.Infrastructure.AI.Prompts;
using FluentValidation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DataCast.Infrastructure.AI.Agent;

// The planner turns questions into JSON plans; the writer writes questions and reports for people.
internal sealed class AnalysisAgent(
    [FromKeyedServices(LlmRoles.Planner)] IChatClient planner,
    [FromKeyedServices(LlmRoles.Writer)] IChatClient writer,
    IValidator<PlanValidationInput> validator,
    IOptions<LlmOptions> options,
    ILogger<AnalysisAgent> logger) : IAnalysisAgent
{
    private const int MaxPlanAttempts = 2;
    private const int MaxQuestions = 5;

    private static readonly ChatOptions JsonOptions = new() { Temperature = 0.1f, ResponseFormat = ChatResponseFormat.Json };
    private static readonly ChatOptions TextOptions = new() { Temperature = 0.3f };
    private static readonly JsonSerializerOptions ReadOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<IReadOnlyList<SuggestedQuestion>>> SuggestQuestionsAsync(
        string datasetName, DatasetProfile profile, AnalysisSection section, string language, CancellationToken cancellationToken = default)
    {
        var prompt = AgentPrompts.SuggestQuestions(ProfilePromptFormatter.Format(datasetName, profile), section);
        var reply = await AskAsync(writer, Conversation(language, prompt), JsonOptions, cancellationToken);
        if (reply.IsFailure)
            return Result<IReadOnlyList<SuggestedQuestion>>.Failure(reply.Errors);

        try
        {
            var questions = JsonSerializer.Deserialize<QuestionsResponse>(JsonReply.Unwrap(reply.Value.Text), ReadOptions)?.Questions ?? [];
            var usable = questions
                .Where(q => !string.IsNullOrWhiteSpace(q.Question))
                .Select(q => new SuggestedQuestion(q.Question!.Trim(), q.Reason?.Trim() ?? string.Empty))
                .Take(MaxQuestions)
                .ToList();

            return usable.Count > 0 ? usable : AgentErrors.InvalidResponse;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Unreadable question suggestions: {Text}", reply.Value.Text);
            return AgentErrors.InvalidResponse;
        }
    }

    public async Task<Result<AgentPlan>> PlanAsync(
        string datasetName, DatasetProfile profile, string question, string language, CancellationToken cancellationToken = default)
    {
        var messages = Conversation(language, AgentPrompts.Plan(ProfilePromptFormatter.Format(datasetName, profile), question, language));
        var parsedOnce = false;

        for (var attempt = 1; attempt <= MaxPlanAttempts; attempt++)
        {
            var reply = await AskAsync(planner, messages, JsonOptions, cancellationToken);
            if (reply.IsFailure)
                return Result<AgentPlan>.Failure(reply.Errors);

            var (plan, problems, correction, unanswerable) = PlanNormalizer.Normalize(reply.Value.Text, profile);
            if (correction is not null)
                logger.LogInformation("Plan attempt {Attempt} corrected: {Correction}", attempt, correction);

            // Nothing to retry: the data does not contain what the question asks about.
            if (unanswerable is not null)
            {
                logger.LogInformation("Plan attempt {Attempt} refused: {Reason}", attempt, unanswerable);
                return AgentErrors.NotAnswerable(unanswerable);
            }

            if (plan is not null)
            {
                parsedOnce = true;
                plan = plan with { AgentAttempts = attempt, Language = language };

                var validation = await validator.ValidateAsync(new PlanValidationInput(plan, profile), cancellationToken);
                if (validation.IsValid)
                    return new AgentPlan(plan, attempt);

                problems = validation.Errors.Select(e => e.ErrorMessage).ToList();
            }

            logger.LogInformation("Plan attempt {Attempt} rejected ({TaskType} on '{Target}'): {Problems}",
                attempt, plan?.TaskType.ToString() ?? "no plan", plan?.TargetColumn, problems);
            messages.Add(new ChatMessage(ChatRole.Assistant, reply.Value.Text));
            messages.Add(new ChatMessage(ChatRole.User, AgentPrompts.RetryPlan(problems)));
        }

        return parsedOnce ? AgentErrors.PlanRejected : AgentErrors.InvalidResponse;
    }

    public async Task<Result<AnalysisReport>> ExplainAsync(
        string question, AnalysisPlan plan, TrainingResult result, CancellationToken cancellationToken = default)
    {
        var facts = ResultFacts.Format(question, plan, result);
        var stopwatch = Stopwatch.StartNew();
        var prompt = result.Description is null ? AgentPrompts.Explain(facts) : AgentPrompts.Describe(facts);
        var reply = await AskAsync(writer, Conversation(plan.Language, prompt), TextOptions, cancellationToken);
        if (reply.IsFailure)
            return Result<AnalysisReport>.Failure(reply.Errors);

        var text = reply.Value.Text;
        return new AnalysisReport
        {
            Language = plan.Language,
            Text = text,
            Model = options.Value.Writer.Model,
            Seconds = Math.Round(stopwatch.Elapsed.TotalSeconds, 1),
            UnverifiedNumbers = NumberGuard.FindUnverified(text, facts)
        };
    }

    private static List<ChatMessage> Conversation(string language, string prompt) =>
        [new(ChatRole.System, AgentPrompts.System(language)), new(ChatRole.User, prompt)];

    // Network problems, timeouts and missing models become a clear "AI unavailable" error instead of an exception.
    private async Task<Result<ChatResponse>> AskAsync(
        IChatClient client, List<ChatMessage> messages, ChatOptions chatOptions, CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetResponseAsync(messages, chatOptions, cancellationToken);
            return string.IsNullOrWhiteSpace(response.Text) ? AgentErrors.InvalidResponse : response;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "LLM call failed");
            return AgentErrors.Unavailable;
        }
    }

    private sealed record QuestionsResponse(List<QuestionItem>? Questions);

    private sealed record QuestionItem(string? Question, string? Reason);
}
