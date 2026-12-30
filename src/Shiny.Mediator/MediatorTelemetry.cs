using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shiny.Mediator;


/// <summary>
/// The metrics instruments and tracing helpers used by the telemetry middleware installed with
/// <c>AddTelemetry()</c>. Instruments live on a <see cref="System.Diagnostics.Metrics.Meter"/> named
/// <see cref="MeterName"/> created from the registered <see cref="IMeterFactory"/>; spans go to
/// <see cref="MediatorActivitySource.Value"/>.
/// </summary>
public sealed class MediatorTelemetry
{
    /// <summary>
    /// The name of the mediator <see cref="System.Diagnostics.Metrics.Meter"/> - subscribe to it with
    /// <c>metrics.AddMeter(MediatorTelemetry.MeterName)</c> in OpenTelemetry. Same as <see cref="MediatorActivitySource.Name"/>.
    /// </summary>
    public const string MeterName = MediatorActivitySource.Name;

    /// <summary>
    /// The <see cref="MiddlewareOrderAttribute"/> order of the telemetry middleware. It runs first (outermost), so the
    /// measured duration covers every other middleware and the handler.
    /// </summary>
    public const int MiddlewareOrder = -1000;

    /// <summary>Tag holding the full type name of the contract (request, command, event or stream request).</summary>
    public const string ContractTag = "shiny.mediator.contract";

    /// <summary>Tag holding the full type name of the handler that ran the contract.</summary>
    public const string HandlerTag = "shiny.mediator.handler";

    /// <summary>Span tag holding the operation: <c>request</c>, <c>command</c>, <c>event</c> or <c>stream</c>.</summary>
    public const string OperationTag = "shiny.mediator.operation";

    /// <summary>Span tag holding <see cref="IMediatorContext.Id"/> of the execution.</summary>
    public const string ContextIdTag = "shiny.mediator.context_id";

    /// <summary>Tag holding the full type name of the exception that failed the execution (OpenTelemetry <c>error.type</c>).</summary>
    public const string ErrorTypeTag = "error.type";

    /// <summary>Operation name for requests.</summary>
    public const string RequestOperation = "request";

    /// <summary>Operation name for commands.</summary>
    public const string CommandOperation = "command";

    /// <summary>Operation name for events.</summary>
    public const string EventOperation = "event";

    /// <summary>Operation name for stream requests.</summary>
    public const string StreamOperation = "stream";

    // OpenTelemetry's recommended boundaries for second-based durations (as used by http.server.request.duration)
    static readonly double[] DurationBuckets = [0.005, 0.01, 0.025, 0.05, 0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10];


    /// <summary>
    /// Creates the mediator meter and its instruments from <paramref name="meterFactory"/>.
    /// </summary>
    public MediatorTelemetry(IMeterFactory meterFactory)
    {
        this.Meter = meterFactory.Create(new MeterOptions(MeterName));
        this.Requests = this.CreateInstruments(RequestOperation, "request");
        this.Commands = this.CreateInstruments(CommandOperation, "command");
        this.Events = this.CreateInstruments(EventOperation, "event handler");
        this.Streams = this.CreateInstruments(StreamOperation, "stream request");
        this.StreamItems = this.Meter.CreateCounter<long>(
            "shiny.mediator.stream.items",
            "{item}",
            "Number of items yielded by stream requests"
        );
    }


    /// <summary>
    /// The meter holding every mediator instrument.
    /// </summary>
    public Meter Meter { get; }

    internal OperationInstruments Requests { get; }
    internal OperationInstruments Commands { get; }
    internal OperationInstruments Events { get; }
    internal OperationInstruments Streams { get; }
    internal Counter<long> StreamItems { get; }


    internal TelemetryExecution Start(string operation, OperationInstruments instruments, IMediatorContext context)
        => new(operation, instruments, context);


    OperationInstruments CreateInstruments(string operation, string description) => new(
        this.Meter.CreateHistogram<double>(
            $"shiny.mediator.{operation}.duration",
            "s",
            $"Duration of mediator {description} executions",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = DurationBuckets }
        ),
        this.Meter.CreateCounter<long>(
            $"shiny.mediator.{operation}.executions",
            "{execution}",
            $"Number of mediator {description} executions"
        ),
        this.Meter.CreateCounter<long>(
            $"shiny.mediator.{operation}.failures",
            "{execution}",
            $"Number of mediator {description} executions that threw"
        )
    );
}


sealed record OperationInstruments(
    Histogram<double> Duration,
    Counter<long> Executions,
    Counter<long> Failures
);


/// <summary>
/// One measured execution: owns the stopwatch, the metric tags and the span. The root context's span (started by
/// <see cref="IMediator"/>) is enriched rather than duplicated; nested and per-handler executions get a child span.
/// </summary>
sealed class TelemetryExecution
{
    readonly OperationInstruments instruments;
    readonly Activity? activity;
    readonly bool ownsActivity;
    readonly long startTimestamp;
    TagList tags;


    public TelemetryExecution(string operation, OperationInstruments instruments, IMediatorContext context)
    {
        this.instruments = instruments;

        var contractType = context.Message.GetType();
        var contract = contractType.FullName ?? contractType.Name;
        var handler = context.MessageHandler?.GetType().FullName;

        this.tags = new TagList { { MediatorTelemetry.ContractTag, contract } };
        if (handler != null)
            this.tags.Add(MediatorTelemetry.HandlerTag, handler);

        var displayName = operation + " " + contractType.Name;

        // a root context's activity was started by IMediator for exactly this execution - name and tag that one
        // instead of emitting a second span. Child contexts share their parent's activity, so they get their own.
        var rootActivity = context.Parent == null ? context.Activity : null;
        if (rootActivity is { IsStopped: false })
        {
            this.activity = rootActivity;
            this.activity.DisplayName = displayName;
        }
        else
        {
            this.activity = Activity.Current == null && context.Activity != null
                ? MediatorActivitySource.Value.StartActivity(displayName, ActivityKind.Internal, context.Activity.Context)
                : MediatorActivitySource.Value.StartActivity(displayName, ActivityKind.Internal);
            this.ownsActivity = true;
        }

        if (this.activity is { IsAllDataRequested: true })
        {
            this.activity.SetTag(MediatorTelemetry.OperationTag, operation);
            this.activity.SetTag(MediatorTelemetry.ContractTag, contract);
            this.activity.SetTag(MediatorTelemetry.ContextIdTag, context.Id.ToString());
            if (handler != null)
                this.activity.SetTag(MediatorTelemetry.HandlerTag, handler);
        }
        this.startTimestamp = Stopwatch.GetTimestamp();
    }


    public void RecordItem(Counter<long> counter) => counter.Add(1, this.tags);


    public void Complete(Exception? exception = null)
    {
        var elapsed = Stopwatch.GetElapsedTime(this.startTimestamp).TotalSeconds;

        if (exception != null)
        {
            var exceptionType = exception.GetType();
            var errorType = exceptionType.FullName ?? exceptionType.Name;
            this.tags.Add(MediatorTelemetry.ErrorTypeTag, errorType);
            this.instruments.Failures.Add(1, this.tags);

            if (this.activity != null)
            {
                this.activity.SetTag(MediatorTelemetry.ErrorTypeTag, errorType);
                this.activity.AddException(exception);
                this.activity.SetStatus(ActivityStatusCode.Error, exception.Message);
            }
        }
        this.instruments.Executions.Add(1, this.tags);
        this.instruments.Duration.Record(elapsed, this.tags);

        if (this.ownsActivity)
            this.activity?.Dispose();
    }
}
