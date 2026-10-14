using System.Diagnostics;
using DataCast.Application.Common.Results;
using Mediator;
using Microsoft.Extensions.Logging;

namespace DataCast.Application.Common.Behaviors;

public sealed class LoggingBehavior<TMessage, TResponse>(ILogger<LoggingBehavior<TMessage, TResponse>> logger)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : Result
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TMessage).Name;
        var stopwatch = Stopwatch.StartNew();

        var response = await next(message, cancellationToken);
        stopwatch.Stop();

        if (response.IsFailure)
        {
            logger.LogWarning("{Message} failed in {ElapsedMs} ms: {@Errors}",
                name, stopwatch.ElapsedMilliseconds, response.Errors);
        }
        else
        {
            logger.LogInformation("{Message} handled in {ElapsedMs} ms", name, stopwatch.ElapsedMilliseconds);
        }

        return response;
    }
}
