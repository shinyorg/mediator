using System.Runtime.CompilerServices;

namespace Shiny.Mediator.Tests.Telemetry;


public record TelemetryRequest(bool Fail) : IRequest<string>;
public class TelemetryRequestHandler : IRequestHandler<TelemetryRequest, string>
{
    public const string Boom = "telemetry boom";

    public async Task<string> Handle(TelemetryRequest request, IMediatorContext context, CancellationToken cancellationToken)
    {
        await Task.Yield();
        if (request.Fail)
            throw new InvalidOperationException(Boom);

        return "ok";
    }
}


public record TelemetryCommand : ICommand;
public class TelemetryCommandHandler : ICommandHandler<TelemetryCommand>
{
    public Task Handle(TelemetryCommand command, IMediatorContext context, CancellationToken cancellationToken)
        => Task.CompletedTask;
}


public record TelemetrySlowCommand : ICommand;
public class TelemetrySlowCommandHandler : ICommandHandler<TelemetrySlowCommand>
{
    public const int DelayMs = 100;

    public Task Handle(TelemetrySlowCommand command, IMediatorContext context, CancellationToken cancellationToken)
        => Task.Delay(DelayMs, cancellationToken);
}


public record TelemetryIgnoredCommand : ICommand;
public partial class TelemetryIgnoredCommandHandler : ICommandHandler<TelemetryIgnoredCommand>
{
    [NoTelemetry]
    public Task Handle(TelemetryIgnoredCommand command, IMediatorContext context, CancellationToken cancellationToken)
        => Task.CompletedTask;
}


public record TelemetryNestingRequest : IRequest<bool>;
public class TelemetryNestingRequestHandler : IRequestHandler<TelemetryNestingRequest, bool>
{
    public async Task<bool> Handle(TelemetryNestingRequest request, IMediatorContext context, CancellationToken cancellationToken)
    {
        await context.Send(new TelemetryCommand(), cancellationToken);
        return true;
    }
}


public record TelemetryEvent : IEvent;
public class TelemetryEventHandler1 : IEventHandler<TelemetryEvent>
{
    public Task Handle(TelemetryEvent @event, IMediatorContext context, CancellationToken cancellationToken) => Task.CompletedTask;
}
public class TelemetryEventHandler2 : IEventHandler<TelemetryEvent>
{
    public Task Handle(TelemetryEvent @event, IMediatorContext context, CancellationToken cancellationToken) => Task.CompletedTask;
}


public record TelemetryStreamRequest(int Count) : IStreamRequest<int>;
public class TelemetryStreamHandler : IStreamRequestHandler<TelemetryStreamRequest, int>
{
    public async IAsyncEnumerable<int> Handle(
        TelemetryStreamRequest request,
        IMediatorContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        for (var i = 0; i < request.Count; i++)
        {
            await Task.Yield();
            yield return i;
        }
    }
}
