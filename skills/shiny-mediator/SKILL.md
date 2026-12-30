---
name: shiny-mediator
description: Generate Shiny Mediator handlers, contracts, middleware, and scaffold projects for .NET applications
auto_invoke: true
triggers:
  - mediator
  - handler
  - request handler
  - command handler
  - event handler
  - stream handler
  - middleware
  - IRequest
  - ICommand
  - IEvent
  - CQRS
  - Shiny.Mediator
  - server sent events
  - SSE
  - EventStream
  - WaitForSingleEvent
  - IAsyncEnumerable
  - IStreamRequest
  - IServerSentEventsStream
  - OpenAPI
  - HTTP client
  - MediatorHttp
  - discriminator
  - polymorphism
  - oneOf
  - allOf
  - itemSchema
  - text/event-stream
  - defaultMapping
  - deprecated
  - swagger
  - contract-first
  - strongly typed HTTP
  - AI tools
  - AITool
  - Microsoft.Extensions.AI
  - AddGeneratedAITools
  - ShinyMediatorGenerateAITools
  - ISerializer
  - ISerializerService
  - JsonSerializerContext
  - ShinyJsonContext
  - ShinyMediatorGenerateJsonContext
  - ShinyMediatorGenerateContractKeys
  - ShinyMediatorReflectionContractKeys
  - IContractKeySource
  - IContractKeyProvider
  - SetContractKeyProvider
  - IL2075
  - IL2026
  - IL3050
  - SHINYMED010
  - SHINYMED_HTTP004
  - SHINYMED_HTTP005
  - UseEnumNames
  - x-enumNames
  - HttpParameterFormatter
  - ShinyMediatorHttpRegistrationMethodName
  - ShinyMediatorHttpRegistrationNamespace
  - ShinyMediatorHttpRegistrationUseInternalClass
  - PublishAot
  - value type contract
  - ShinyJsonInclude
  - SourceGenerateJsonConverter
  - No JsonTypeInfo registered
  - Shiny.Extensions.Serialization
  - Shiny.Mediator.AppFunctions
  - Shiny.Mediator.TickerQ
  - TickerQ
  - AddTickerQCommandScheduling
  - IScheduledCommand
  - command scheduling
  - app functions
  - AppFunction
  - siri
  - app intents
  - gemini
  - IAppFunctionRequest
  - IAppFunctionCommand
  - IAppFunctionRequestHandler
  - IAppFunctionCommandHandler
  - MediatorAppFunctions
  - GetAppFunctionContext
  - SayToAssistant
  - Uno Platform
  - UseUno
  - Avalonia
  - UseAvalonia
  - MainThread
  - IMainThreadDispatcher
  - event collector
  - telemetry
  - OpenTelemetry
  - metrics
  - tracing
  - AddTelemetry
  - MediatorTelemetry
  - MediatorActivitySource
  - IMeterFactory
  - ActivitySource
  - NoTelemetry
---

# Shiny Mediator Skill

You are an expert in Shiny Mediator, a mediator pattern library for .NET applications.

## When to Use This Skill

Invoke this skill when the user wants to:
- Create request handlers, command handlers, event handlers, or stream handlers
- Generate contracts (IRequest, ICommand, IEvent, IStreamRequest)
- Add middleware (caching, resilience, validation, offline)
- Scaffold ASP.NET, MAUI, Blazor, Uno Platform, or Avalonia projects with Shiny Mediator
- Configure Shiny Mediator in their application
- Set up ASP.NET Server-Sent Events (SSE) endpoints with stream handlers
- Use event subscriptions (WaitForSingleEvent, EventStream, Subscribe)
- Generate strongly-typed HTTP clients from OpenAPI/Swagger specs
- Create contract-first HTTP request handlers with [Get], [Post], etc.
- Expose mediator contracts as AI tools via Microsoft.Extensions.AI
- Expose mediator requests/commands to Siri, Shortcuts, Apple Intelligence or Android AppFunctions (Gemini) via Shiny.Mediator.AppFunctions
- Migrate from MediatR to Shiny Mediator

## Library Overview

**Documentation**: https://shinylib.net/mediator

Shiny Mediator is AOT & trimming friendly, using source generators for automatic DI registration.

**Target frameworks (v7+):** `Shiny.Mediator.Maui` and `Shiny.Mediator.Blazor` are
`net11.0` only (MAUI 11 / Blazor 11) - scaffold MAUI and Blazor apps on `net11.0`. Every other package ships
`net10.0` and `net11.0`.

### Core Patterns

| Pattern | Contract | Handler | Usage |
|---------|----------|---------|-------|
| Request | `IRequest<TResult>` | `IRequestHandler<TRequest, TResult>` | Queries returning data |
| Command | `ICommand` | `ICommandHandler<TCommand>` | Void state changes |
| Event | `IEvent` | `IEventHandler<TEvent>` | Pub/sub notifications |
| Stream | `IStreamRequest<TResult>` | `IStreamRequestHandler<TRequest, TResult>` | IAsyncEnumerable |

### Handler Registration

Always use registration attributes:
```csharp
[MediatorSingleton]  // Stateless handlers
[MediatorScoped]     // Handlers needing per-request services (DbContext)
```

**Critical: Partial Class Requirement**

When using **any middleware attribute** (`[Cache]`, `[OfflineAvailable]`, `[Resilient]`, `[MainThread]`, `[TimerRefresh]`, `[Sample]`, `[Throttle]`), the handler class **must be declared as `partial`**:
```csharp
[MediatorSingleton]
public partial class MyHandler : IRequestHandler<MyRequest, MyResult>  // partial required!
{
    [Cache(AbsoluteExpirationSeconds = 60)]
    public Task<MyResult> Handle(...) { }
}
```
This enables the source generator to create the `IHandlerAttributeMarker` implementation. Without `partial`, you'll get error `SHINY001`.

### Basic Setup

**ASP.NET:**
```csharp
builder.Services.AddShinyMediator(x => x
    .AddMediatorRegistry()
);
app.MapGeneratedMediatorEndpoints();
```

**MAUI:**
```csharp
builder.AddShinyMediator(x => x
    .AddMediatorRegistry()
    .UseMaui()
    .AddMauiPersistentCache()
    .PreventEventExceptions()
);
```

**Blazor:**
```csharp
builder.Services.AddShinyMediator(x => x
    .AddMediatorRegistry()
    .UseBlazor()
    .PreventEventExceptions()
);
```

Blazor WebAssembly needs no `<script>` tag: `Shiny.Mediator.Blazor` loads its `Mediator.js` (storage, connectivity) through a Blazor JS initializer. Apps that still include `<script src="_content/Shiny.Mediator.Blazor/Mediator.js"></script>` keep working; if a host does not run JS initializers, the first storage/connectivity call throws an `InvalidOperationException` naming that tag.

**Uno Platform** (`App.xaml.cs`, Uno.Extensions hosting - the `IApplicationBuilder` overload tracks `builder.Window`):
```csharp
var builder = this.CreateBuilder(args)
    .AddShinyMediator(x => x
        .AddMediatorRegistry()
        .AddUnoPersistentCache()
    );
// without Uno.Extensions hosting: services.AddShinyMediator(x => x.UseUno(MainWindow));
```

**Avalonia** (`App.axaml.cs`, wherever the `ServiceCollection` is built - windows/main view are found via `ApplicationLifetime`, nothing to pass):
```csharp
services.AddShinyMediator(x => x
    .AddMediatorRegistry()
    .UseAvalonia()
    .AddAvaloniaPersistentCache()
);
```

**UI event collectors (MAUI, Blazor, Uno, Avalonia):** pages/views and their view models (`BindingContext` / `DataContext`)
that implement `IEventHandler<T>` receive published events automatically. **Never register those views or view models
as event handlers in DI** - that creates new instances instead of reaching the one on screen.

**Logging & Configuration are optional (v6.8+)** - do NOT tell users they must call `AddLogging()` or
register an `IConfiguration` to use the mediator. Every built-in service and middleware injects
`ILogger` / `ILoggerFactory` / `IConfiguration` as an optional constructor argument defaulting to
`null`. With no logging registered, log statements are skipped. With no `IConfiguration` registered,
every configuration section (`Cache`, `Offline`, `ReplayStream`, `Resilience`, `TimerRefresh`,
`PerformanceLogging`, `UserErrorNotifications`, `Http`) resolves to "not configured" and the
middleware passes through - use the attribute equivalents (`[Cache]`, `[OfflineAvailable]`,
`[TimerRefresh]`, `[Resilient]`) when there is no configuration source.

Application-level handlers and middleware can still inject `ILogger` / `IConfiguration` as required
dependencies - the app controls its own container. Follow the optional convention (`ILogger<T>? logger = null`
last in the constructor, `logger?.LogDebug(...)`) when writing middleware or infrastructure meant to ship
in a reusable library.

## JSON Serialization (v6.6+)

Mediator uses `Shiny.ISerializer` from `Shiny.Extensions.Serialization`. The default chain is
**AOT-strict** — no reflection fallback — so every contract that touches JSON (HTTP transport,
storage cache, offline service, TickerQ scheduled commands, ASP.NET endpoints) must be in a
registered `JsonSerializerContext`. Missing registrations throw
`InvalidOperationException: No JsonTypeInfo registered for type 'T'` at runtime; the compiler
won't catch it.

**Default pattern when generating contracts.** Always emit a `[ShinyJsonContext]`-tagged partial
`JsonSerializerContext` alongside the contracts and list every request, response, event, and
scheduled-command type:

```csharp
using System.Text.Json.Serialization;
using Shiny;

[ShinyJsonContext]
[JsonSerializable(typeof(GetCustomerRequest))]
[JsonSerializable(typeof(CustomerResponse))]
[JsonSerializable(typeof(OrderPlacedEvent))]
internal partial class AppJsonContext : JsonSerializerContext;
```

The `[ModuleInitializer]` emitted by the extensions generator registers this context with
`Shiny.Json` before `Main` runs — no `services.AddJsonContext(...)` call needed.

**Opt-in auto-generation (default off).** Setting `<ShinyMediatorGenerateJsonContext>true</ShinyMediatorGenerateJsonContext>`
in the project file makes the mediator source generator emit a per-assembly
`__ShinyMediatorContractsJsonResolver` covering every registered handler's request, response,
command, event, and stream contract types (transitively, including their public property types),
plus a `[ModuleInitializer]` that registers it. When enabled you don't need to hand-declare a
`[ShinyJsonContext]` for in-assembly handler contracts. It is **opt-in** so there's always an
escape hatch if the generated resolver misbehaves — when generating contracts, keep emitting an
explicit `[ShinyJsonContext]` as the default unless the consumer has turned this property on.
Cross-assembly contract types still need registration in their owning assembly.

### Contract Keys & Trimming

Caching, offline, replay, and the HTTP cache key contracts through `IContractKeyProvider`. The default
`DefaultContractKeyProvider` resolves keys in this order: `IContractKey` on the contract, then any
registered `IContractKeySource`, then **reflection** over the public properties. The reflection path
carries `[RequiresUnreferencedCode]`, so trimmed and AOT apps get an `IL2026` warning when it's reachable.

- **Trimmed/AOT apps or trim warnings (`IL2026`/`IL2075` from `DefaultContractKeyProvider`):** set
  `<ShinyMediatorGenerateContractKeys>true</ShinyMediatorGenerateContractKeys>` in the **app** project.
  The generator emits a reflection-free `IContractKeySource` for every contract declared in the project
  and every contract its `[MediatorSingleton]`/`[MediatorScoped]` handlers use. `AddMediatorRegistry()`
  registers it. Keys keep the reflection format, so existing cache/offline entries still match. It also
  defaults `ShinyMediatorReflectionContractKeys` to `false`, which trims the reflection fallback away. An
  uncovered contract then throws `InvalidOperationException`; fix it with `IContractKey`, `[ContractKey]`,
  or `<ShinyMediatorReflectionContractKeys>true</ShinyMediatorReflectionContractKeys>`.
- It's opt-in (default off). Don't add it unless the consumer trims, publishes AOT, or asks for it.
- A custom provider: `cfg.SetContractKeyProvider<T>()` replaces the default whether you call it before or after `AddShinyMediator`.
- `AddDataAnnotations()` is `[RequiresUnreferencedCode]`. For trimmed/AOT apps, prefer FluentValidation or hand-written validation.
- Native AOT: register handlers with `[MediatorSingleton]`/`[MediatorScoped]` so the generated executor dispatches them. Hand-registered handlers fall back to a `MakeGenericType`-based executor.
- Native AOT: HTTP/OpenAPI generated handlers come with their own generated executor (registered by their registration method), so no extra setup is needed for them.
- Native AOT: **don't use value types as a contract or result** (`IRequest<bool>`, `IRequest<SomeEnum>`, `record struct` commands). MS.DI can't close open-generic middleware over a value type under AOT, so the first call throws once any open middleware (performance logging, caching, offline, main thread…) is registered. The generator reports warning `SHINYMED010` when `PublishAot` or `IsAotCompatible` is set. Default to a reference type, e.g. `public record IsOpenResult(bool Value);` with `IRequest<IsOpenResult>`.

**Collections (`List<T>`, `T[]`, `IAsyncEnumerable<T>`, etc.) of a contract type.** Mark the
element type with `[ShinyJsonInclude]`:

```csharp
[ShinyJsonInclude]
public partial class Customer { /* ... */ }
```

**OpenAPI HTTP clients with `GenerateJsonConverters="true"`:** the OpenAPI generator emits a
custom `IJsonTypeInfoResolver` covering every generated model + contract + enum
(including `Nullable<TEnum>`), every scalar the generated code touches (`Guid`, `DateOnly`, `T?`…) and
`List<T>` / `T[]` / `Dictionary<string, V>` shapes at any depth, plus a `[ModuleInitializer]`. Converters
on `JsonSerializerOptions.Converters` still win for scalars. Users don't need `[ShinyJsonContext]` for
OpenAPI-generated types, and the generated converters are free of `IL2026`/`IL3050` warnings.

**Attribute-driven HTTP clients (`[Get]` / `[Post]` / `[Body]`):** user-written types; require
explicit `[ShinyJsonContext]` registration.

**Migration from v5/early-v6:**
- `ISerializerService` was removed — replace with `Shiny.ISerializer` (Shiny namespace, from
  `Shiny.Extensions.Serialization`).
- `SysTextJsonSerializerService` was removed — DI registration is automatic via `AddShinyMediator`.
- `ShinyMediatorBuilder.SetSerializer<T>()` was removed — replace by either registering a different
  `Shiny.ISerializer` in DI before `AddShinyMediator`, or calling `Shiny.Json.AddContext` /
  `Shiny.Json.AddResolver`.
- The legacy `[SourceGenerateJsonConverter]` attribute still works for backward compatibility but
  new code should use `[ShinyJsonContext]` + `[JsonSerializable]` instead — it gives first-class
  AOT coverage of collection shapes.

**Tests / development scenarios that need reflection fallback** (ad-hoc / anonymous types):

```csharp
// In an [assembly: ...] or a [ModuleInitializer]
Shiny.Json.AddResolver(new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver());
```

This is not AOT-safe — use only in test fixtures or non-production code.

## Code Generation Instructions

When generating Shiny Mediator code:

### 1. Contracts

Always use records for immutability:
```csharp
public record GetUserRequest(int UserId) : IRequest<UserDto>;
public record CreateUserCommand(string Name, string Email) : ICommand;
public record UserCreatedEvent(int UserId, string Name) : IEvent;
```

### 2. Handlers

Include all three parameters in Handle method:
```csharp
[MediatorScoped]
public class GetUserRequestHandler : IRequestHandler<GetUserRequest, UserDto>
{
    public Task<UserDto> Handle(
        GetUserRequest request,
        IMediatorContext context,
        CancellationToken cancellationToken)
    {
        // Implementation
    }
}
```

### 3. Middleware Attributes

Apply to handler methods as needed:
- `[Cache(AbsoluteExpirationSeconds = N)]` - Cacheable queries
- `[OfflineAvailable]` - Offline storage for mobile
- `[Resilient("policyName")]` - Retry/timeout policies
- `[MainThread]` - UI thread execution (MAUI, Uno Platform, Avalonia; other UI frameworks: implement `IMainThreadDispatcher` + `AddMainThreadMiddleware<TDispatcher>()`)
- `[TimerRefresh(milliseconds)]` - Auto-refresh streams
- `[Sample(milliseconds)]` - Fixed-window sampling (last event in window executes)
- `[Throttle(milliseconds)]` - True throttle (first event executes, cooldown discards rest)
- `[Validate]` - Data annotation validation
- `[NoTelemetry]` - Exclude the handler from the telemetry middleware (`AddTelemetry()`)

**When using ANY of these attributes, the handler class MUST be `partial`:**
```csharp
[MediatorSingleton]
public partial class CachedHandler : IRequestHandler<MyRequest, MyData>
{
    [Cache(AbsoluteExpirationSeconds = 60)]
    [OfflineAvailable]
    public Task<MyData> Handle(...) { }
}
```

### 4. Middleware Ordering

Use `[MiddlewareOrder(int)]` on custom middleware classes to control execution order. Lower values run first (outermost). Default is 0.
```csharp
[MiddlewareOrder(-100)]  // Runs before middleware with higher order values
[MediatorSingleton]
public class EarlyMiddleware<TRequest, TResult> : IRequestMiddleware<TRequest, TResult>
    where TRequest : IRequest<TResult>
{ ... }
```

### 4a. Telemetry (metrics + tracing)

For observability, call `AddTelemetry()` - it is in the core package, AOT/trim safe, and needs no extra dependency.
**Do not write custom Stopwatch/ActivitySource middleware for this** and do not start a second `ActivitySource` for mediator calls.
```csharp
services.AddShinyMediator(x => x.AddTelemetry());

// OpenTelemetry: the meter and the activity source are both named "shiny.mediator"
services.AddOpenTelemetry()
    .WithMetrics(m => m.AddMeter(MediatorTelemetry.MeterName))
    .WithTracing(t => t.AddSource(MediatorActivitySource.Name));
```
- Metrics (meter from `IMeterFactory`; `AddTelemetry()` calls `AddMetrics()`): `shiny.mediator.{request|command|event|stream}.duration`
  (histogram, seconds), `.executions` and `.failures` (counters), plus `shiny.mediator.stream.items`. Tags: `shiny.mediator.contract`,
  `shiny.mediator.handler`, `error.type` (on failure). Events are measured per handler.
- Spans: `{operation} {Contract}` (e.g. `request GetUserRequest`). The root span `IMediator` starts is named/tagged, not duplicated;
  nested `context.Request/Send/Publish` calls and each event handler get child spans. Failures add the exception event and `Error` status.
- Opt out per contract/handler/namespace with `Mediator:Telemetry:{key}:Enabled = false` in configuration, or `[NoTelemetry]` on the
  handler method (class must be `partial`). Configuration wins over the attribute.
- `context.StartActivity("name")` starts a real child span of the execution - dispose it to end it.

### 5. File Organization

Place files in appropriate folders:
- Contracts: `Contracts/{Name}Request.cs`, `Contracts/{Name}Command.cs`
- Handlers: `Handlers/{Name}Handler.cs`
- Middleware: `Middleware/{Name}Middleware.cs`

## Usage Examples

**Request:**
```csharp
var response = await mediator.Request(new GetUserRequest(1));
var user = response.Result;
```

**Command:**
```csharp
await mediator.Send(new CreateUserCommand("John", "john@example.com"));
```

**Event:**
```csharp
await mediator.Publish(new UserCreatedEvent(1, "John"));
```

**Chaining via Context:**
```csharp
public async Task<UserDto> Handle(GetUserRequest request, IMediatorContext context, CancellationToken ct)
{
    // Use context to chain operations (shares scope)
    await context.Publish(new UserAccessedEvent(request.UserId));
    return new UserDto(...);
}
```

### Event Subscriptions & Streaming

**WaitForSingleEvent** - Await a single event occurrence (with optional filter):
```csharp
// Wait for a specific event (blocks until event fires or cancellation)
var evt = await mediator.WaitForSingleEvent<OrderCompletedEvent>(
    filter: e => e.OrderId == orderId,
    cancellationToken: ct
);
```

**EventStream** - Continuous IAsyncEnumerable stream of events (uses Channels internally):
```csharp
// Consume events as an async stream
await foreach (var evt in mediator.EventStream<PriceUpdatedEvent>(cancellationToken: ct))
{
    Console.WriteLine($"New price: {evt.Price}");
}
```

**Subscribe** - Manual subscription returning IDisposable:
```csharp
var sub = mediator.Subscribe<MyEvent>((ev, ctx, ct) =>
{
    Console.WriteLine($"Event received: {ev}");
    return Task.CompletedTask;
});
// Later: sub.Dispose() to unsubscribe
```

### ASP.NET Server-Sent Events (SSE)

Stream handlers decorated with `[MediatorHttpGet]` or `[MediatorHttpPost]` on an `IStreamRequestHandler` are **automatically generated as SSE endpoints** by the source generator via `MapGeneratedMediatorEndpoints()`.

**Manual SSE endpoint with EventStream:**
```csharp
app.MapGet("/events", ([FromServices] IMediator mediator) =>
    TypedResults.ServerSentEvents(mediator.EventStream<MyEvent>())
);
```

**Stream handler as auto-generated SSE endpoint:**
```csharp
public record TickerStreamRequest : IStreamRequest<int>;

[MediatorScoped]
public class TickerStreamHandler : IStreamRequestHandler<TickerStreamRequest, int>
{
    [MediatorHttpGet("/ticker")]
    public async IAsyncEnumerable<int> Handle(
        TickerStreamRequest request,
        IMediatorContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var i = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            yield return i++;
            await Task.Delay(1000, cancellationToken);
        }
    }
}
```

**HTTP client-side SSE consumption:** Implement `IServerSentEventsStream` marker on the contract to indicate the server returns SSE format. The generated HTTP handler will use `ReadServerSentEvents<T>()` to parse the `data:` prefixed SSE lines.
```csharp
public record TickerStreamRequest : IStreamRequest<int>, IServerSentEventsStream;
```

## Contract-First HTTP Clients

Shiny Mediator generates strongly-typed HTTP client handlers from contract classes decorated with HTTP method attributes. No manual `HttpClient` code needed.

### Manual HTTP Contracts

Decorate request classes with `[Get]`, `[Post]`, `[Put]`, `[Delete]`, `[Patch]` and use `[Query]`, `[Header]`, `[Body]` on properties:
```csharp
[Get("/api/orders/{OrderId}")]
public class GetOrderRequest : IRequest<OrderDto>
{
    public int OrderId { get; set; }          // Route parameter (matches {OrderId})

    [Query("status")]
    public string? Status { get; set; }        // ?status=value

    [Header("Authorization")]
    public string? AuthToken { get; set; }     // HTTP header
}

[Post("/api/orders")]
public class CreateOrderRequest : IRequest<OrderDto>
{
    [Body]
    public CreateOrderBody? Body { get; set; } // JSON request body
}
```

Contracts can be a `class`, a `record` or a `record class` (the attributes target classes, so structs and `record struct` are rejected by the compiler). For positional records, put the parameter attributes on the generated property with the `property:` target:
```csharp
[Post("/api/orders/{CustomerId}")]
public record CreateOrder(
    int CustomerId,                              // route parameter
    [property: Body] CreateOrderBody Body,       // JSON request body
    [property: Header("X-Api-Key")] string Key   // HTTP header
) : IRequest<OrderDto>;
```

The source generator creates handler classes inheriting `BaseHttpRequestHandler` that build routes, add query/header parameters, serialize bodies, and call `IHttpClientFactory`. Contracts it cannot generate a handler for are reported as build errors instead of being skipped: `SHINYMED_HTTP001` (no `IRequest<T>` / `IStreamRequest<T>`), `SHINYMED_HTTP002` (more than one `[Body]`), `SHINYMED_HTTP003` (route parameter without a matching property), `SHINYMED_HTTP004` (missing route), `SHINYMED_HTTP005` (generic contract).

Route, query and header values go through `HttpParameterFormatter`: culture-invariant (ISO 8601 dates, `DateOnly` as `yyyy-MM-dd`, `1234.5` decimals, `true`/`false`), route and query values URL-encoded, `null` query/header values skipped, collections repeated as `?tag=a&tag=b` (comma-separated in headers). Enums go by member name, or by number when the enum has `[JsonConverter(typeof(JsonNumberEnumConverter<T>))]`. **Never pre-format or `Uri.EscapeDataString` contract values** - they would be encoded twice. Properties not in the route and without `[Query]`/`[Header]`/`[Body]` are ignored.

**Registration:**
```csharp
builder.Services.AddShinyMediator(x => x
    .AddMediatorRegistry()
    .AddStrongTypedHttpClient()   // Registers generated HTTP handlers
);
```

MSBuild properties: `ShinyMediatorHttpRegistrationMethodName` (default `AddStrongTypedHttpClient`), `ShinyMediatorHttpRegistrationClassName`, `ShinyMediatorHttpRegistrationNamespace` (default `RootNamespace`; also the handlers' namespace), `ShinyMediatorHttpRegistrationUseInternalClass` (`true` = internal registration class). Give each project with HTTP contracts its own method name.

### OpenAPI Client Generation

Generate contracts, models, and handlers directly from OpenAPI/Swagger specs. Add a `<MediatorHttp>` item in your `.csproj`:

```xml
<ItemGroup>
    <!-- Remote URL: Include is a logical name, Uri points to the spec -->
    <MediatorHttp Include="MyApi"
                  Uri="https://api.example.com/swagger/v1/swagger.json"
                  Namespace="MyApp.ExternalApi"
                  ContractPostfix="HttpRequest"
                  GenerateJsonConverters="true"
                  Visible="false" />

    <!-- Local file: Include is the file path, no Uri needed -->
    <MediatorHttp Include="./specs/openapi.yaml"
                  Namespace="MyApp.LocalApi"
                  Visible="false" />
</ItemGroup>
```

`Include` can be a **file path** (for local specs) or a **logical name** when `Uri` is set separately.

**Naming:** contract names come from each operation's `OperationId` when present; otherwise they're derived from the HTTP method + literal path segments (`GET /v1/entity/{id}/live` → `GetV1EntityLiveHttpRequest`). Operation-id-less paths that would collide (e.g. `/entity/{id}/schedule` vs `/entity/{id}/schedule/{year}/{month}`) are disambiguated by appending the trailing path parameters (`…ScheduleHttpRequest` / `…ScheduleByYearMonthHttpRequest`). Inline (anonymous) response and request-body objects — those not `$ref`-ing a named component — get a synthesized strongly-typed contract (e.g. `GetUsersResponse`) rather than a weak `object`.

**MediatorHttp metadata options:**

| Metadata | Description |
|----------|-------------|
| `Uri` | URL or local path to OpenAPI JSON/YAML spec |
| `Namespace` | C# namespace for generated types |
| `ContractPrefix` | Prefix for generated contract class names |
| `ContractPostfix` | Postfix for generated contract class names |
| `UseInternalClasses` | Generate internal classes instead of public |
| `GenerateModelsOnly` | Only generate models, no handlers |
| `GenerateJsonConverters` | Generate `JsonConverter` implementations for enums |
| `UseEnumNames` | `true` = name numeric enum members from `x-enumNames` / `x-enum-varnames` and add `[Flags]` for `x-enumFlags` (default off: `Value1`, `ValueMinus1`) |

**Type mapping notes:** `format: decimal` → `decimal`, `format: byte` / `binary` → `byte[]` (base64), integer enums with values outside `int` → `enum : long`.

**Discriminated (polymorphic) schemas** are always supported: a schema with a `discriminator` (either a
`oneOf`/`anyOf` union as ASP.NET Core emits it, or `allOf: [$ref Base, {...}]` inheritance as NSwag/Swashbuckle
emit it) generates an `abstract partial class Base` carrying `[JsonConverter(typeof(BaseJsonConverter))]` and
`public abstract string Kind`, plus `partial class Variant : Base` with `Kind` overridden to its discriminator value.
Deserialize to the base type (`List<Animal>`) and pattern-match on the variant (`if (a is Dog d)`). To send one,
construct the variant (`new Dog { ... }`); do not set the discriminator by hand. Unmapped variants use their schema
name as the value. `$type` becomes a `Type` property. An unknown or missing discriminator throws `JsonException`.

**Server-sent event streams:** an operation whose success response is `text/event-stream` (and no
`application/json`) generates `IStreamRequest<T>, IServerSentEventsStream` instead of `IRequest<T>`. `T` is the event
`data` type from OpenAPI 3.2 `itemSchema` (ASP.NET Core 11) or 3.0/3.1 `schema` (an envelope of
`data`/`event`/`id`/`retry` or ASP.NET Core 10 `SseItem<T>` fields yields its `data` type; any other schema is the
payload). Consume with `await foreach (var (ctx, item) in mediator.Request(new GetTicksHttpRequest()))`.

**Discriminator `defaultMapping` (3.2):** missing or unknown discriminator values deserialize to that variant instead
of throwing `JsonException`.

**`deprecated: true`** on an operation, parameter or model property generates `[Obsolete]` (callers see CS0618; the
generated handlers/converters suppress it).

**Nullability:** a property is nullable when it isn't `required`, or when its schema allows null - OpenAPI 3.1
`type: [x, "null"]`, or 3.0 `nullable: true`, including the type-less `nullable: true` + `allOf: [$ref]` shape
Swashbuckle/NSwag emit for nullable references (generated as `TheRef?`, e.g. a nullable enum). A `oneOf` of
plain types that includes `string` generates `string`.

**Registration of generated OpenAPI client:**
```csharp
builder.Services.AddShinyMediator(x => x
    .AddMediatorRegistry()
    .AddGeneratedOpenApiClient()   // Registers all OpenAPI-generated handlers
);
```

Then use like any other mediator request:
```csharp
var result = await mediator.Request(new GetPetsHttpRequest { Status = "available" });
```

## AI Tools Integration (Microsoft.Extensions.AI)

Shiny Mediator can expose your request and command contracts as AI-callable tools via `Microsoft.Extensions.AI`. The source generator discovers contracts annotated with `[Description]` and generates `AIFunction` wrappers with JSON schemas automatically.

### Prerequisites

1. Install the `Microsoft.Extensions.AI` NuGet package:
```bash
dotnet add package Microsoft.Extensions.AI
```

2. Enable AI tool generation in your `.csproj`:
```xml
<PropertyGroup>
    <ShinyMediatorGenerateAITools>true</ShinyMediatorGenerateAITools>
</PropertyGroup>
```

:::caution
If `ShinyMediatorGenerateAITools` is enabled but `Microsoft.Extensions.AI` is not referenced, the source generator emits compiler error **SHINYMED100**.
:::

### Annotating Contracts

Add `[Description]` to your contracts and their properties to make them discoverable by AI:

```csharp
using System.ComponentModel;

[Description("Gets the weather forecast for a given city")]
public record GetWeatherRequest(
    [property: Description("The city name to get weather for")]
    string City
) : IRequest<WeatherResult>;

[Description("Performs a mathematical calculation")]
public record CalculateRequest(
    [property: Description("First operand")]
    double A,
    [property: Description("Math operator: +, -, *, /")]
    string Operator,
    [property: Description("Second operand")]
    double B
) : IRequest<double>;

[Description("Sends a notification to a user")]
public record SendNotificationCommand(
    [property: Description("The user ID to notify")]
    int UserId,
    [property: Description("The notification message")]
    string Message
) : ICommand;
```

### Registration

Register the generated AI tools with the mediator builder:

```csharp
builder.Services.AddShinyMediator(cfg =>
{
    cfg.AddMediatorRegistry();
    cfg.AddGeneratedAITools(); // Registers all [Description]-annotated contracts as AITool instances
});
```

### Using with a Chat Client

Retrieve the tools from DI and pass them to any `IChatClient`:

```csharp
using Microsoft.Extensions.AI;

var tools = host.Services.GetServices<AITool>().ToList();
var options = new ChatOptions { Tools = tools };
var response = await chatClient.GetResponseAsync(history, options);
```

### What Gets Generated

For each contract with `[Description]` that implements `IRequest<T>` or `ICommand`, the source generator produces:

1. **An `AIFunction` class** — wraps the mediator call with a JSON schema built from the contract's properties
2. **A registration extension method** — `AddGeneratedAITools()` on `ShinyMediatorBuilder` that registers all generated tools as `AITool` singletons

The generated JSON schema includes property types, descriptions, required fields, enum values, and default values.

### Supported Property Types

| Type | JSON Schema Type |
|:-----|:----------------|
| `string`, `Guid`, `Uri`, `DateTime`, `DateTimeOffset`, `DateOnly` | `string` |
| `bool` | `boolean` |
| `int`, `long`, `short`, `byte` | `integer` |
| `float`, `double`, `decimal` | `number` |
| Enums | `string` with `enum` values |
| Arrays / `IEnumerable<T>` | `array` |
| Complex types | `object` |

## App Functions Integration (Siri, Shortcuts, Gemini)

`Shiny.Mediator.AppFunctions` makes mediator contracts [Shiny.AppFunctions](https://shinylib.net/client/appfunctions/) - Apple App Intents (Siri, Spotlight, Shortcuts, Apple Intelligence) and Android 16+ AppFunctions (Gemini). Every assistant call is forwarded through `IMediator`, so middleware, validation, caching, resilience and exception handlers all run.

### Rules - CRITICAL

1. **Contracts AND handlers go in the APP project** (MAUI head). The Shiny.AppFunctions generator only scans the project it builds - `[AppFunction]` records in a contracts library are not found (use the library pattern below).
2. Contract: `[AppFunction("snake_case_id", Description = "...")]` + `IAppFunctionRequest<TResult>` (request) or `IAppFunctionCommand` (no result). Ids: lowercase letters/digits/underscores, starting with a letter.
3. Handler: implement `IAppFunctionRequestHandler<TRequest, TResult>` / `IAppFunctionCommandHandler<TCommand>` **instead of** `IRequestHandler` / `ICommandHandler`. Write only the normal mediator `Handle(request, IMediatorContext, ct)` - the app function side is a default interface implementation. Keep `[MediatorScoped]`/`[MediatorSingleton]` as usual.
4. **Do not** also write an `IAppFunctionHandler<,>` for the same contract (SHAF006 - multiple handlers) and **do not** use the plain `IRequestHandler<,>` on an `[AppFunction]` contract (SHAF005 - no handler).
5. Parameter types: `string`, `int`, `long`, `double`, `bool`, `DateTimeOffset`, enums, `[AppEntity]` records. **No `Guid`, `DateTime`, `decimal`, collections or nested objects as parameters.** Results may also be records and lists.
6. Stream requests and events can't be app functions.
7. Registration: `builder.UseShiny()` + `services.AddShinyMediator(...)` + `services.AddAppFunctions()` (generated by Shiny.AppFunctions).

```csharp
using Shiny.AppFunctions;

[AppFunction("create_order", Description = "Creates an order for a customer")]
[AppShortcut("Create an order in ${applicationName}", ShortTitle = "New Order", SystemImage = "cart.badge.plus")]
public record CreateOrder(Customer Customer, int Quantity, string? Note) : IAppFunctionRequest<OrderResult>;

[MediatorScoped]
public class CreateOrderHandler(IOrders orders) : IAppFunctionRequestHandler<CreateOrder, OrderResult>
{
    public async Task<OrderResult> Handle(CreateOrder request, IMediatorContext context, CancellationToken ct)
    {
        if (request.Quantity < 1)
            throw new AppFunctionException(AppFunctionErrorCode.InvalidArgument, "Quantity must be at least 1"); // spoken to the user

        var order = await orders.Create(request.Customer.Id, request.Quantity, request.Note, ct);
        context.SayToAssistant($"Order {order.Number} is in.");   // no-op when not called by an assistant
        return new OrderResult(order.Number, order.Total);
    }
}

[AppFunction("archive_order", Description = "Archives an order")]
public record ArchiveOrder(string OrderNumber) : IAppFunctionCommand;

[MediatorScoped]
public class ArchiveOrderHandler : IAppFunctionCommandHandler<ArchiveOrder>
{
    public Task Handle(ArchiveOrder command, IMediatorContext context, CancellationToken ct) => ...;
}
```

### Mediator context extensions

| Extension | |
|---|---|
| `context.GetAppFunctionContext()` | `AppFunctionContext?` (`Platform`, `FunctionId`, `IsForeground`, `CallerPackage`, `Items`, `Say`) - walks parent contexts; `null` for normal mediator calls |
| `context.IsAppFunctionCall()` | `true` when started by Siri / Shortcuts / an agent / `AppFunctionDispatcher` |
| `context.SayToAssistant(text)` | Siri dialog / Android response text |

### Errors
- `AppFunctionException(code, message)` passes through unchanged.
- `ValidateException` (from `[Validate]` + `AddDataAnnotations()` / FluentValidation) → `InvalidArgument` with the validation messages.
- Anything else → `AppError` (unless a mediator `IExceptionHandler` handles it).

### Contract in a shared library
Declare a thin `[AppFunction]` record in the app and forward it:

```csharp
[AppFunction("get_weather", Description = "Gets the forecast for a city")]
public record GetWeatherFunction(string City) : IAppFunction<string>;

public class GetWeatherFunctionHandler : IAppFunctionHandler<GetWeatherFunction, string>
{
    public async Task<string> Handle(GetWeatherFunction request, AppFunctionContext context, CancellationToken ct)
        => (await MediatorAppFunctions.Request<GetWeatherRequest, WeatherResult>(new GetWeatherRequest(request.City), context, ct)).Summary;
}
```

### Testing
`AppFunctionDispatcher.Execute(new AppFunctionInvocation("create_order", AppFunctionPlatform.Apple), json, ct)` runs the real pipeline (bind → delegates → mediator → handler) and never throws - check `outcome.Status`, `ResultJson`, `Dialog`, `ErrorCode`, `Message`.

## Durable Command Scheduling (TickerQ)

`IScheduledCommand` contracts (or `context.SetCommandSchedule(...)`) run later through the registered
`ICommandScheduler`. `AddInMemoryCommandScheduling()` loses them on restart; `Shiny.Mediator.TickerQ` persists them:

```csharp
builder.Services.AddShinyMediator(x => x.AddTickerQCommandScheduling());
builder.Services.AddTickerQ(options =>
{
    options.UseApplicationNamespace("MyApp"); // required by TickerQ 11 once the scheduler is enabled
    options.AddOperationalStore<TimeTickerEntity, CronTickerEntity>(ef =>
        ef.UseTickerQDbContext<TickerQDbContext>(db => db.UseSqlite("Data Source=tickerq.db")));
});
var app = builder.Build();
app.UseTickerQ();
```

- **Licensing - tell the user:** TickerQ 10.5+ is source-available (not MIT) and TickerQ 11 executes no jobs
  without a license certificate (free Community license under US$5M revenue; https://license.tickerq.net).
  Without one, scheduled commands are stored but never fire. The `net11.0` package uses TickerQ 11, `net10.0` 10.5.
- Scheduled commands are serialized with `ISerializer` - list them in the `[ShinyJsonContext]`.
- Only one `ICommandScheduler` can be registered.

## Best Practices

1. **Use records for contracts** - Immutable, value equality
2. **One handler per file** - Focused and testable
3. **Appropriate lifetime** - Singleton for stateless, Scoped for DbContext
4. **Use `partial` with middleware attributes** - Required for `[Cache]`, `[OfflineAvailable]`, `[Resilient]`, etc.
5. **Chain via context** - Use `context.Request()` not injecting IMediator
6. **Implement IContractKey** - For custom cache/offline keys
7. **Always pass CancellationToken** - Respect cancellation. A cancelled HTTP request throws `TaskCanceledException` (never returns `null`), and the internal HTTP timeout throws `TimeoutException`. Catch these rather than null-checking.
8. **Use IServerSentEventsStream marker** - On stream contracts consumed via HTTP SSE
9. **Stream handlers only support GET/POST** - Other HTTP methods are not valid for SSE endpoints
10. **Use EventStream for SSE push endpoints** - Combine `mediator.EventStream<T>()` with `TypedResults.ServerSentEvents()` for event-driven SSE

## Reference Files

For detailed templates and examples, see:
- `reference/templates.md` - Code generation templates (includes SSE endpoint templates)
- `reference/scaffolding.md` - Project structure templates
- `reference/middleware.md` - Middleware configuration
- `reference/api-reference.md` - Full API, event subscriptions, SSE, and NuGet packages

## Common Packages

```bash
dotnet add package Shiny.Mediator                              # Core
dotnet add package Shiny.Mediator.Maui                         # MAUI
dotnet add package Shiny.Mediator.Blazor                       # Blazor
dotnet add package Shiny.Mediator.Uno                          # Uno Platform
dotnet add package Shiny.Mediator.Avalonia                     # Avalonia
dotnet add package Shiny.Mediator.AspNet                       # ASP.NET
dotnet add package Shiny.Mediator.Resilience                   # Polly
dotnet add package Shiny.Mediator.Caching.MicrosoftMemoryCache # Caching
dotnet add package Shiny.Mediator.AppSupport                   # Offline
dotnet add package Microsoft.Extensions.AI                     # AI Tools
dotnet add package Shiny.Mediator.AppFunctions                 # Siri / Shortcuts / Gemini (App Functions)
dotnet add package Shiny.Mediator.TickerQ                      # Durable command scheduling (TickerQ - licensed)
```
