# Shiny Mediator

<a href="https://www.nuget.org/packages/Shiny.Mediator" target="_blank">
  <img src="https://img.shields.io/nuget/v/Shiny.Mediator?style=for-the-badge" />
</a>

Mediator is a behavioral design pattern that lets you reduce chaotic dependencies between objects. The pattern restricts direct communications between the objects and forces them to collaborate only via a mediator object.

Shiny Mediator is a mediator pattern implementation, but for built with ALL .NET apps in mind.  We provide a TON of middleware out-of-box to get you up and rolling with
hardly any effort whatsoever.  Checkout our [Getting Started](https://shinylib.net/mediator/getting-started) guide to see how easy it is.  Imagine using 1 line of code to add offline, caching, or validation to your code!

This project is heavily inspired by [MediatR](https://github.com/jbogard/mediatr) with some lesser features that we feel
were aimed more at server scenarios, while also adding some features we feel benefit apps

We are AOT/Trim friendly in all aspects of how you use Mediator.  We use source generators for almost everything (attribute registration, JSON serialization, dependency injection registration, & more)

Starting in v6.6 JSON flows through [`Shiny.Extensions.Serialization`](https://www.nuget.org/packages/Shiny.Extensions.Serialization) — register your contracts in a `[ShinyJsonContext] partial class : JsonSerializerContext` (auto-wired via a `[ModuleInitializer]`) and OpenAPI HTTP clients with `GenerateJsonConverters="true"` are AOT-clean end-to-end with zero setup.

## Samples & Documentation
- Docs
  - [Main](https://shinylib.net/mediator/)
  - [Getting Started](https://shinylib.net/mediator/getting-started/)
- [Sample](https://github.com/shinyorg/mediator/tree/main/Sample)
- [End-to-End Architectural Layout Sample](https://github.com/shinyorg/mediatorsample)
- [A Cool Offline Capable App with Mediator and Shiny](https://github.com/shinyorg/wonderland)

## Features
- A Mediator for your ALL .NET Apps
- Fully AOT & Trimming friendly. The core packages are marked `IsAotCompatible`, and `<ShinyMediatorGenerateContractKeys>true</ShinyMediatorGenerateContractKeys>` replaces reflection-based cache/offline keys with source-generated ones. Generated HTTP/OpenAPI handlers get their own reflection-free executor, and warning `SHINYMED010` flags value-type contracts that Native AOT can't run through open-generic middleware
- [AI Tool Integration](https://shinylib.net/mediator/extensions/ai) - Expose your contracts as AI-callable tools via Microsoft.Extensions.AI
- [App Functions](https://shinylib.net/mediator/extensions/appfunctions) - Run your requests & commands from Siri, Shortcuts, Apple Intelligence & Android AppFunctions (Gemini) - through the full middleware pipeline
- [Request/Response Handling](https://shinylib.net/mediator/requests)
- [Event Publication](https://shinylib.net/mediator/events)
- [Async Enumerable Stream Requests](https://shinylib.net/mediator/streams)
- Request & event middleware with some great "out of the box" scenarios for your app
- Instead of Assembly Scanning, we have source generators to automatically wireup the necessary registrations for you!
- Think of "weak" message subscriptions without the fuss or mess to cleanup
- Lightweight, No external dependencies, tiny bit of reflection
- `ILogger` & `IConfiguration` are optional - no `AddLogging()` or configuration source required to run; configuration-driven middleware simply turns itself off and the attribute equivalents keep working
- Help remove service overrun and reduce your constructor fat
- Easy to Unit Test
- Checkout our [MAUI](https://shinylib.net/mediator/extensions/maui), [Blazor](https://shinylib.net/mediator/extensions/blazor), [Uno Platform](https://shinylib.net/mediator/extensions/unoplatform) & [Avalonia](https://shinylib.net/mediator/extensions/avalonia) integrations
  - Integrations allow your viewmodels or pages to implement an IEventHandler interface(s) without them having to participate in the dependency injection provider
  - Middleware built for apps including caching, offline support, & more
  - We still have a "messagingcenter" type subscribe off IMediator for cases where you can't have your current type implement an interface
- Save the Boilerplate + Receive the Power of Middleware
  - [Dapper Extension](https://shinylib.net/mediator/extensions/dapper) for Easy Query Handling
  - [HTTP Extension](https://shinylib.net/mediator/extensions/http) for Easy API handling (contracts can be classes or records; route, query & header values are culture-invariant and URL-encoded) - OpenAPI Contract Generation takes it even one step further (including discriminated/polymorphic models, server-sent event streams from OpenAPI 3.2 `itemSchema`, `deprecated` → `[Obsolete]`, `decimal` / `byte[]` formats, and opt-in NSwag/AutoRest enum names with `UseEnumNames`)
  - Map contracts directly to handlers with our [ASP.NET Extension](https://shinylib.net/mediator/extensions/aspnet)
  - Server Sent Events for ASP.NET
- [Epic Out-of-the-Box Middleware](https://shinylib.net/mediator/middleware/)
  - [Offline Data](https://shinylib.net/mediator/middleware/offline)
  - [Caching](https://shinylib.net/mediator/middleware/caching)
  - [Resiliency](https://shinylib.net/mediator/middleware/resilience)
  - [User Exception Handling notifications](https://shinylib.net/mediator/middleware/usererrornotifications)
  - Exception Handling logging
  - [Performance Time Logging](https://shinylib.net/mediator/middleware/performancelogging)
  - [Telemetry](https://shinylib.net/mediator/middleware/telemetry) - OpenTelemetry-ready metrics (`IMeterFactory`: duration, executions, failures) and tracing (`ActivitySource`) for every request, command, event & stream with `AddTelemetry()` - in the core package, AOT safe
  - [Main Thread Dispatching](https://shinylib.net/mediator/middleware/mainthread)
  - [Replayable Streams](https://shinylib.net/mediator/middleware/replay)
  - [Refresh Timer Streams](https://shinylib.net/mediator/middleware/refresh)
  - [Command Scheduling](https://shinylib.net/mediator/middleware/scheduling) - in-memory, or durable through [TickerQ](https://tickerq.net) (`Shiny.Mediator.TickerQ`)

## Works With
- .NET 10 & .NET 11 - the MAUI & Blazor packages target .NET 11 (MAUI 11 / Blazor 11); every other package ships both
- .NET MAUI - all platforms
- Uno Platform - all platforms
- Avalonia - desktop, mobile & browser
- Blazor
- MVVM Frameworks like ReactiveUI, CommunityToolkit.Mvvm & .NET MAUI Shell
- Any other .NET platform - but you'll have to come up with your own "event collector" for the out-of-state stuff (and an `IMainThreadDispatcher` for `[MainThread]`)

## What Does It Solve

### Problem #1 - Service & Reference Hell

Does this look familiar to you?  Look at all of those injections!  As your app grows, the list will only grow.  I feel sorry for the dude that gets to unit test this bad boy.

```csharp
public class MyViewModel(
    IConnectivity conn,
    IDataService data,
    IAuthService auth,
    IDialogsService dialogs,
    ILogger<MyViewModel> logger
) {
    // ...
    try {
        if (conn.IsConnected) 
        {
            var myData = await data.GetDataRequest();
        }
        else 
        {
            dialogs.Show("No Connection");
            // cache?
        }
    }
    catch (Exception ex) {
        dialogs.Show(ex.Message);
        logger.LogError(ex);
    }
}
```

With a bit of our middleware and some events, you can get here:

```csharp
public partial class MyViewModel(IMediator mediator) : IEventHandler<ConnectivityChangedEvent>, IEventHandler<AuthChangedEvent> {
    // ...
    var myData = await mediator.Request(new GetDataRequest());

    // logging, exception handling, offline caching can all be bundle into one nice clean call without the need for coupling
}

public partial class GetDataRequestHandler : IRequestHandler<GetDataRequest, MyData> {

    [OfflineAvailable] // <= boom done
    public async Task<MyData> Handle(GetDataRequest request, CancellationToken cancellationToken) {
        // ...
    }
}
```

### Problem #2 - Messages EVERYWHERE (+ Leaks)

Do you use the MessagingCenter in Xamarin.Forms?  It's a great tool, but it can lead to some memory leaks if you're not careful.  It also doesn't have
a pipeline, so any errors in any of the responders will crash the entire chain.  It doesn't have a request/response style setup (not that it was meant for it), but
this means you still require other services.

```csharp
public class MyViewModel
{
    public MyViewModel()
    {
        MessagingCenter.Subscribe<SomeEvent1>(this, @event => {
            // do something
        });
        MessagingCenter.Subscribe<SomeEvent2>(this, @event => {
            // do something
        });

        MessagingCenter.Send(new SomeEvent1());
        MessagingCenter.Send(new SomeEvent2());

        // and don't forget to unsubscribe
        MessagingCenter.Unsubscribe<SomeEvent1>(this);
        MessagingCenter.Unsubscribe<SomeEvent2>(this);
    }
}
```

Let's take a look at our mediator in action for this scenarios

```csharp
public class MyViewModel : IEventHandler<SomeEvent1>, IEventHandler<SomeEvent2>
{
    public MyViewModel(IMediator mediator)
    {
        // no need to unsubscribe
        mediator.Publish(new SomeEvent1());
        mediator.Publish(new SomeEvent2());
    }
}
```


### Problem #3 - Strongly Typed Navigation with Strongly Typed Arguments

A normal call to navigation might look like this:

```csharp
await Shell.Current.GoToAsync("MyPage", new Dictionary<string, object> { ["MyArg"] = "MyValue" });
```

It works, but nothing tells you which route "MyPage" is or what arguments it needs without going to look it up. In a small project
with a small dev team, this is fine. In a large project with a large dev team, this can be difficult.

Make the navigation a command instead. The command is the contract - its type names the destination and its properties are the arguments:

```csharp
public record MyPageNavigationCommand(string MyArg) : ICommand;

[MediatorSingleton]
public partial class MyPageNavigationHandler : ICommandHandler<MyPageNavigationCommand>
{
    [MainThread]
    public Task Handle(MyPageNavigationCommand command, IMediatorContext context, CancellationToken cancellationToken)
        => Shell.Current.GoToAsync("MyPage", new Dictionary<string, object> { ["MyArg"] = command.MyArg });
}
```

Now, in your viewmodel, you can do this:

```csharp
await mediator.Send(new MyPageNavigationCommand("MyValue"));
```

Strongly typed. Callers need no knowledge of the page or its route - the team that owns the page defines HOW navigation to it works, and it runs through the middleware pipeline like any other command.

## Commercial Support

Shipping this to production? [ShinySoft Technologies](https://shinysoft.biz), the company that builds and maintains the Shiny libraries, offers priority issue response, support agreements, architecture reviews and private office hours. See [Commercial Support](https://shinylib.net/foundation/support/?utm_source=github&utm_medium=readme#commercial-support) or [get in touch](https://shinysoft.biz/contact?utm_source=github&utm_medium=readme). Community support through GitHub issues and discussions stays free.
