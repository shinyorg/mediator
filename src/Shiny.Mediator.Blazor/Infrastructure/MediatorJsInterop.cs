using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;

namespace Shiny.Mediator.Blazor.Infrastructure;


/// <summary>
/// Calls into the <c>MediatorServices</c> JS object (wwwroot/Mediator.js). Blazor loads that script
/// through the library's JS initializer (Shiny.Mediator.Blazor.lib.module.js), so no script tag is
/// needed. If it still is not there (JS initializers unavailable on the host), the obscure JS interop
/// failure is turned into an <see cref="InvalidOperationException"/> naming the script tag to add.
/// </summary>
static class MediatorJsInterop
{
    public const string ScriptTag = "<script src=\"_content/Shiny.Mediator.Blazor/Mediator.js\"></script>";

    public const string MissingScriptMessage =
        "Shiny.Mediator.Blazor could not find its JavaScript ('MediatorServices' is undefined). " +
        "It is normally loaded automatically by Blazor's JS initializer (Shiny.Mediator.Blazor.lib.module.js); " +
        "if your host does not run JS initializers, add " + ScriptTag + " to index.html (or App.razor) after the Blazor script.";

    const DynamicallyAccessedMemberTypes JsonSerialized =
        DynamicallyAccessedMemberTypes.PublicConstructors |
        DynamicallyAccessedMemberTypes.PublicFields |
        DynamicallyAccessedMemberTypes.PublicProperties;


    public static void InvokeVoid(IJSInProcessRuntime js, string identifier, params object?[]? args)
    {
        try
        {
            js.InvokeVoid(identifier, args);
        }
        catch (JSException ex) when (IsMissing(ex))
        {
            throw new InvalidOperationException(MissingScriptMessage, ex);
        }
    }


    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "bool is a primitive and is never trimmed")]
    public static bool InvokeBool(IJSInProcessRuntime js, string identifier, params object?[]? args)
    {
        try
        {
            return js.Invoke<bool>(identifier, args);
        }
        catch (JSException ex) when (IsMissing(ex))
        {
            throw new InvalidOperationException(MissingScriptMessage, ex);
        }
    }


    public static async Task InvokeVoidAsync(IJSRuntime js, string identifier, CancellationToken cancellationToken, params object?[]? args)
    {
        try
        {
            await js.InvokeVoidAsync(identifier, cancellationToken, args).ConfigureAwait(false);
        }
        catch (JSException ex) when (IsMissing(ex))
        {
            throw new InvalidOperationException(MissingScriptMessage, ex);
        }
    }


    public static async Task<T> InvokeAsync<[DynamicallyAccessedMembers(JsonSerialized)] T>(IJSRuntime js, string identifier, CancellationToken cancellationToken, params object?[]? args)
    {
        try
        {
            return await js.InvokeAsync<T>(identifier, cancellationToken, args).ConfigureAwait(false);
        }
        catch (JSException ex) when (IsMissing(ex))
        {
            throw new InvalidOperationException(MissingScriptMessage, ex);
        }
    }


    // Microsoft.JSInterop reports "Could not find 'MediatorServices.x' ('MediatorServices' was undefined)."
    static bool IsMissing(JSException ex) => ex.Message.Contains("'MediatorServices' was undefined", StringComparison.Ordinal);
}
