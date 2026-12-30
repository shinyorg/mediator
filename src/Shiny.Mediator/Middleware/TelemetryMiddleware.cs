using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;

namespace Shiny.Mediator.Middleware;


static class TelemetryMiddlewareExtensions
{
    /// <summary>
    /// Telemetry is on unless a matching <c>Mediator:Telemetry</c> section sets <c>Enabled: false</c>, or (with no
    /// matching section) the handler method carries <see cref="NoTelemetryAttribute"/>.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "GetValue<bool> is safe for trimming")]
    public static bool IsTelemetryEnabled(this IMediatorContext context, IConfiguration? configuration)
    {
        var section = configuration.GetHandlerSection("Telemetry", context.Message, context.MessageHandler);
        if (section != null)
            return section.GetValue("Enabled", true);

        return context.GetHandlerAttribute<NoTelemetryAttribute>() == null;
    }
}


/// <summary>
/// Records a span and the <c>shiny.mediator.request.*</c> metrics for every request execution.
/// Installed by <c>AddTelemetry()</c>.
/// </summary>
[MiddlewareOrder(MediatorTelemetry.MiddlewareOrder)]
public class TelemetryRequestMiddleware<TRequest, TResult>(
    MediatorTelemetry telemetry,
    IConfiguration? configuration = null
) : IRequestMiddleware<TRequest, TResult> where TRequest : IRequest<TResult>
{
    /// <inheritdoc/>
    public async Task<TResult> Process(
        IMediatorContext context,
        RequestHandlerDelegate<TResult> next,
        CancellationToken cancellationToken
    )
    {
        if (!context.IsTelemetryEnabled(configuration))
            return await next().ConfigureAwait(false);

        var execution = telemetry.Start(MediatorTelemetry.RequestOperation, telemetry.Requests, context);
        try
        {
            var result = await next().ConfigureAwait(false);
            execution.Complete();
            return result;
        }
        catch (Exception ex)
        {
            execution.Complete(ex);
            throw;
        }
    }
}


/// <summary>
/// Records a span and the <c>shiny.mediator.command.*</c> metrics for every command execution.
/// Installed by <c>AddTelemetry()</c>.
/// </summary>
[MiddlewareOrder(MediatorTelemetry.MiddlewareOrder)]
public class TelemetryCommandMiddleware<TCommand>(
    MediatorTelemetry telemetry,
    IConfiguration? configuration = null
) : ICommandMiddleware<TCommand> where TCommand : ICommand
{
    /// <inheritdoc/>
    public async Task Process(
        IMediatorContext context,
        CommandHandlerDelegate next,
        CancellationToken cancellationToken
    )
    {
        if (!context.IsTelemetryEnabled(configuration))
        {
            await next().ConfigureAwait(false);
            return;
        }

        var execution = telemetry.Start(MediatorTelemetry.CommandOperation, telemetry.Commands, context);
        try
        {
            await next().ConfigureAwait(false);
            execution.Complete();
        }
        catch (Exception ex)
        {
            execution.Complete(ex);
            throw;
        }
    }
}


/// <summary>
/// Records a span and the <c>shiny.mediator.event.*</c> metrics for every event handler execution - an event with
/// three handlers produces three measurements, each tagged with its handler. Installed by <c>AddTelemetry()</c>.
/// </summary>
[MiddlewareOrder(MediatorTelemetry.MiddlewareOrder)]
public class TelemetryEventMiddleware<TEvent>(
    MediatorTelemetry telemetry,
    IConfiguration? configuration = null
) : IEventMiddleware<TEvent> where TEvent : IEvent
{
    /// <inheritdoc/>
    public async Task Process(
        IMediatorContext context,
        EventHandlerDelegate next,
        CancellationToken cancellationToken
    )
    {
        if (!context.IsTelemetryEnabled(configuration))
        {
            await next().ConfigureAwait(false);
            return;
        }

        var execution = telemetry.Start(MediatorTelemetry.EventOperation, telemetry.Events, context);
        try
        {
            await next().ConfigureAwait(false);
            execution.Complete();
        }
        catch (Exception ex)
        {
            execution.Complete(ex);
            throw;
        }
    }
}


/// <summary>
/// Records a span and the <c>shiny.mediator.stream.*</c> metrics for every stream request. The duration runs from the
/// first <c>MoveNextAsync</c> until the stream completes, throws, or the consumer stops enumerating; each yielded item
/// is counted on <c>shiny.mediator.stream.items</c>. Installed by <c>AddTelemetry()</c>.
/// </summary>
[MiddlewareOrder(MediatorTelemetry.MiddlewareOrder)]
public class TelemetryStreamRequestMiddleware<TRequest, TResult>(
    MediatorTelemetry telemetry,
    IConfiguration? configuration = null
) : IStreamRequestMiddleware<TRequest, TResult> where TRequest : IStreamRequest<TResult>
{
    /// <inheritdoc/>
    public IAsyncEnumerable<TResult> Process(
        IMediatorContext context,
        StreamRequestHandlerDelegate<TResult> next,
        CancellationToken cancellationToken
    )
    {
        if (!context.IsTelemetryEnabled(configuration))
            return next();

        return this.Iterate(context, next, cancellationToken);
    }


    async IAsyncEnumerable<TResult> Iterate(
        IMediatorContext context,
        StreamRequestHandlerDelegate<TResult> next,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var execution = telemetry.Start(MediatorTelemetry.StreamOperation, telemetry.Streams, context);
        IAsyncEnumerator<TResult>? enumerator = null;
        Exception? failure = null;
        try
        {
            var hasNext = true;
            while (hasNext)
            {
                try
                {
                    enumerator ??= next().GetAsyncEnumerator(cancellationToken);
                    hasNext = await enumerator.MoveNextAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    failure = ex;
                    throw;
                }

                if (hasNext)
                {
                    execution.RecordItem(telemetry.StreamItems);
                    yield return enumerator.Current;
                }
            }
        }
        finally
        {
            if (enumerator != null)
                await enumerator.DisposeAsync().ConfigureAwait(false);

            execution.Complete(failure);
        }
    }
}
