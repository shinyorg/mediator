using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Configuration;
using Shiny.Mediator.Tests.Telemetry;
using Xunit.Abstractions;

namespace Shiny.Mediator.Tests;


public class TelemetryTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Request_RecordsMetrics_AndEnrichesTheRootSpan()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryRequestHandler>());
        using var _ = capture;

        var (_, result) = await sp.GetRequiredService<IMediator>().Request(new TelemetryRequest(false));
        result.ShouldBe("ok");

        var contract = typeof(TelemetryRequest).FullName!;
        var handler = typeof(TelemetryRequestHandler).FullName!;

        var duration = capture.Single("shiny.mediator.request.duration");
        duration.Value.ShouldBeGreaterThan(0);
        duration.Tags[MediatorTelemetry.ContractTag].ShouldBe(contract);
        duration.Tags[MediatorTelemetry.HandlerTag].ShouldBe(handler);
        duration.Tags.ContainsKey(MediatorTelemetry.ErrorTypeTag).ShouldBeFalse();
        capture.Single("shiny.mediator.request.executions").Value.ShouldBe(1);
        capture.For("shiny.mediator.request.failures").ShouldBeEmpty();

        // the root span IMediator started is named and tagged - no second span for the same execution
        var trace = capture.TraceOf(contract);
        trace.Count.ShouldBe(1);
        var span = trace[0];
        span.DisplayName.ShouldBe("request TelemetryRequest");
        span.Parent.ShouldBeNull();
        span.GetTagItem(MediatorTelemetry.OperationTag).ShouldBe("request");
        span.GetTagItem(MediatorTelemetry.HandlerTag).ShouldBe(handler);
        span.Status.ShouldBe(ActivityStatusCode.Unset);
    }


    [Fact]
    public async Task Request_Failure_RecordsFailure_AndExceptionOnSpan()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryRequestHandler>());
        using var _ = capture;

        await Should.ThrowAsync<InvalidOperationException>(
            () => sp.GetRequiredService<IMediator>().Request(new TelemetryRequest(true))
        );

        var errorType = typeof(InvalidOperationException).FullName!;
        var failure = capture.Single("shiny.mediator.request.failures");
        failure.Value.ShouldBe(1);
        failure.Tags[MediatorTelemetry.ErrorTypeTag].ShouldBe(errorType);
        capture.Single("shiny.mediator.request.duration").Tags[MediatorTelemetry.ErrorTypeTag].ShouldBe(errorType);
        capture.Single("shiny.mediator.request.executions").Value.ShouldBe(1);

        var span = capture.TraceOf(typeof(TelemetryRequest).FullName!).Single(x => x.GetTagItem(MediatorTelemetry.ContractTag) != null);
        span.Status.ShouldBe(ActivityStatusCode.Error);
        span.StatusDescription.ShouldBe(TelemetryRequestHandler.Boom);
        span.GetTagItem(MediatorTelemetry.ErrorTypeTag).ShouldBe(errorType);
        var exceptionEvent = span.Events.Single(x => x.Name == "exception");
        exceptionEvent.Tags.Single(x => x.Key == "exception.type").Value.ShouldBe(errorType);
    }


    [Fact]
    public async Task Command_RecordsMetrics_AndSpan()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryCommandHandler>());
        using var _ = capture;

        await sp.GetRequiredService<IMediator>().Send(new TelemetryCommand());

        var duration = capture.Single("shiny.mediator.command.duration");
        duration.Tags[MediatorTelemetry.HandlerTag].ShouldBe(typeof(TelemetryCommandHandler).FullName);
        capture.Single("shiny.mediator.command.executions").Value.ShouldBe(1);

        var span = capture.TraceOf(typeof(TelemetryCommand).FullName!).Single();
        span.DisplayName.ShouldBe("command TelemetryCommand");
        span.GetTagItem(MediatorTelemetry.OperationTag).ShouldBe("command");
    }


    [Fact]
    public async Task Event_RecordsOneMeasurementAndChildSpan_PerHandler()
    {
        var (sp, capture) = Build(s =>
        {
            s.AddSingletonAsImplementedInterfaces<TelemetryEventHandler1>();
            s.AddSingletonAsImplementedInterfaces<TelemetryEventHandler2>();
        });
        using var _ = capture;

        await sp.GetRequiredService<IMediator>().Publish(new TelemetryEvent());

        var durations = capture.For("shiny.mediator.event.duration");
        durations.Count.ShouldBe(2);
        durations
            .Select(x => x.Tags[MediatorTelemetry.HandlerTag])
            .OrderBy(x => x)
            .ShouldBe([typeof(TelemetryEventHandler1).FullName, typeof(TelemetryEventHandler2).FullName]);
        capture.For("shiny.mediator.event.executions").Sum(x => x.Value).ShouldBe(2);

        // handlers run in child contexts, so each gets its own span under the publish span
        var trace = capture.TraceOf(typeof(TelemetryEvent).FullName!);
        var root = trace.Single(x => x.Parent == null);
        var handlerSpans = trace.Where(x => x.Parent != null).ToList();
        handlerSpans.Count.ShouldBe(2);
        handlerSpans.ShouldAllBe(x => x.ParentSpanId == root.SpanId);
        handlerSpans.ShouldAllBe(x => x.DisplayName == "event TelemetryEvent");
    }


    [Fact]
    public async Task Stream_RecordsItems_AndOneDuration()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryStreamHandler>());
        using var _ = capture;

        var items = new List<int>();
        await foreach (var item in sp.GetRequiredService<IMediator>().Request(new TelemetryStreamRequest(3)))
            items.Add(item.Result);

        items.Count.ShouldBe(3);
        capture.For("shiny.mediator.stream.items").Sum(x => x.Value).ShouldBe(3);
        capture.Single("shiny.mediator.stream.duration").Value.ShouldBeGreaterThan(0);
        capture.Single("shiny.mediator.stream.executions").Value.ShouldBe(1);
        capture.For("shiny.mediator.stream.failures").ShouldBeEmpty();

        var span = capture.TraceOf(typeof(TelemetryStreamRequest).FullName!).Single();
        span.DisplayName.ShouldBe("stream TelemetryStreamRequest");
    }


    [Fact]
    public async Task NestedCall_GetsChildSpan_OfTheOuterExecution()
    {
        var (sp, capture) = Build(s =>
        {
            s.AddSingletonAsImplementedInterfaces<TelemetryNestingRequestHandler>();
            s.AddSingletonAsImplementedInterfaces<TelemetryCommandHandler>();
        });
        using var _ = capture;

        await sp.GetRequiredService<IMediator>().Request(new TelemetryNestingRequest());

        var trace = capture.TraceOf(typeof(TelemetryNestingRequest).FullName!);
        var outer = trace.Single(x => x.DisplayName == "request TelemetryNestingRequest");
        var inner = trace.Single(x => x.DisplayName == "command TelemetryCommand");
        inner.ParentSpanId.ShouldBe(outer.SpanId);
        capture.Single("shiny.mediator.command.executions").Value.ShouldBe(1);
        capture.Single("shiny.mediator.request.executions").Value.ShouldBe(1);
    }


    [Fact]
    public async Task NoTelemetryAttribute_SkipsMetricsAndSpanEnrichment()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryIgnoredCommandHandler>());
        using var _ = capture;

        await sp.GetRequiredService<IMediator>().Send(new TelemetryIgnoredCommand());

        capture.Measurements.ShouldBeEmpty();
        capture.TraceOf(typeof(TelemetryIgnoredCommand).FullName!).ShouldBeEmpty();
    }


    [Fact]
    public async Task Configuration_CanDisable_AndOverrideTheAttribute()
    {
        var (sp, capture) = Build(
            s =>
            {
                s.AddSingletonAsImplementedInterfaces<TelemetryCommandHandler>();
                s.AddSingletonAsImplementedInterfaces<TelemetryIgnoredCommandHandler>();
            },
            new Dictionary<string, string?>
            {
                [$"Mediator:Telemetry:{typeof(TelemetryCommand).FullName}:Enabled"] = "false",
                [$"Mediator:Telemetry:{typeof(TelemetryIgnoredCommand).FullName}:Enabled"] = "true"
            }
        );
        using var _ = capture;

        var mediator = sp.GetRequiredService<IMediator>();
        await mediator.Send(new TelemetryCommand());
        await mediator.Send(new TelemetryIgnoredCommand());

        var executions = capture.For("shiny.mediator.command.executions");
        executions.Count.ShouldBe(1);
        executions[0].Tags[MediatorTelemetry.ContractTag].ShouldBe(typeof(TelemetryIgnoredCommand).FullName);
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RootSpan_CoversTheWholeHandler(bool addTelemetry)
    {
        // the executors used to dispose the root activity as the first middleware/handler returned its task
        var (sp, capture) = Build(
            s => s.AddSingletonAsImplementedInterfaces<TelemetrySlowCommandHandler>(),
            addTelemetry: addTelemetry
        );
        using var _ = capture;

        var context = await sp.GetRequiredService<IMediator>().Send(new TelemetrySlowCommand());

        var root = capture.Activities.Single(x => x.TraceId == context.Activity!.TraceId && x.Parent == null);
        root.Duration.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(TelemetrySlowCommandHandler.DelayMs - 10));
    }


    [Fact]
    public async Task ContextStartActivity_StartsARealChildSpan()
    {
        var (sp, capture) = Build(s => s.AddSingletonAsImplementedInterfaces<TelemetryCommandHandler>());
        using var _ = capture;

        var context = await sp.GetRequiredService<IMediator>().Send(new TelemetryCommand());
        using (var child = context.StartActivity("custom"))
        {
            child.ShouldNotBeNull();
            child.ShouldNotBeSameAs(context.Activity);
            child.ParentSpanId.ShouldBe(context.Activity!.SpanId);
            child.GetTagItem("operation_id").ShouldBe(context.Id);
        }
    }


    (IServiceProvider Services, TelemetryCapture Capture) Build(
        Action<IServiceCollection> register,
        Dictionary<string, string?>? config = null,
        bool addTelemetry = true
    )
    {
        var services = new ServiceCollection();
        services.AddXUnitLogging(output);
        services.AddConfiguration(x =>
        {
            if (config != null)
                x.AddInMemoryCollection(config);
        });
        services.AddShinyMediator(x =>
        {
            if (addTelemetry)
                x.AddTelemetry();
        }, false);
        services.AddMetrics();
        register(services);

        var sp = services.BuildServiceProvider();
        return (sp, new TelemetryCapture(sp.GetRequiredService<IMeterFactory>()));
    }
}


record Measurement(string Instrument, double Value, Dictionary<string, object?> Tags);


/// <summary>
/// Collects measurements from the mediator meter of one service provider (meters are scoped to their
/// <see cref="IMeterFactory"/>, so parallel tests don't see each other) and every stopped mediator activity.
/// </summary>
sealed class TelemetryCapture : IDisposable
{
    readonly MeterListener meterListener;
    readonly ActivityListener activityListener;

    public ConcurrentQueue<Measurement> Measurements { get; } = new();
    public ConcurrentQueue<Activity> Activities { get; } = new();


    public TelemetryCapture(IMeterFactory meterFactory)
    {
        this.meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Scope == meterFactory && instrument.Meter.Name == MediatorTelemetry.MeterName)
                    listener.EnableMeasurementEvents(instrument);
            }
        };
        this.meterListener.SetMeasurementEventCallback<double>((i, v, t, _) => this.Add(i, v, t));
        this.meterListener.SetMeasurementEventCallback<long>((i, v, t, _) => this.Add(i, v, t));
        this.meterListener.Start();

        this.activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == MediatorActivitySource.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => this.Activities.Enqueue(activity)
        };
        ActivitySource.AddActivityListener(this.activityListener);
    }


    public List<Measurement> For(string instrument) => this.Measurements.Where(x => x.Instrument == instrument).ToList();
    public Measurement Single(string instrument) => this.For(instrument).ShouldHaveSingleItem();


    /// <summary>
    /// Every span in the traces that contain a span tagged with <paramref name="contract"/> - other tests run in
    /// parallel and their spans reach the same global listener.
    /// </summary>
    public List<Activity> TraceOf(string contract)
    {
        var traceIds = this.Activities
            .Where(x => Equals(x.GetTagItem(MediatorTelemetry.ContractTag), contract))
            .Select(x => x.TraceId)
            .ToHashSet();

        return this.Activities.Where(x => traceIds.Contains(x.TraceId)).ToList();
    }


    void Add(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var tag in tags)
            dict[tag.Key] = tag.Value;

        this.Measurements.Enqueue(new Measurement(instrument.Name, value, dict));
    }


    public void Dispose()
    {
        this.meterListener.Dispose();
        this.activityListener.Dispose();
    }
}
