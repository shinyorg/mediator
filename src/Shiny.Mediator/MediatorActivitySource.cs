using System.Diagnostics;

namespace Shiny.Mediator;


/// <summary>
/// Holds the <see cref="ActivitySource"/> used by the mediator to emit diagnostic activities.
/// Replace <see cref="Value"/> to redirect tracing to a custom source.
/// </summary>
public static class MediatorActivitySource
{
    /// <summary>
    /// The name of the default <see cref="ActivitySource"/> - subscribe to it with
    /// <c>tracing.AddSource(MediatorActivitySource.Name)</c> in OpenTelemetry.
    /// </summary>
    public const string Name = "shiny.mediator";

    /// <summary>
    /// The <see cref="ActivitySource"/> used by mediator infrastructure to start activities.
    /// </summary>
    public static ActivitySource Value { get; set; } = new(Name);
}
