namespace Shiny.Mediator;


/// <summary>
/// Excludes a handler method from the telemetry middleware installed with <c>AddTelemetry()</c>: no span and no
/// metrics are recorded for its executions. A <c>Mediator:Telemetry</c> configuration section that matches the
/// contract or handler takes precedence over this attribute. The handler class must be declared as <c>partial</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public class NoTelemetryAttribute : MediatorMiddlewareAttribute;
