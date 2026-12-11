using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Shiny.Mediator.Blazor.Infrastructure;

namespace Shiny.Mediator.Tests.Blazor;


public class MediatorJsInteropTests
{
    const string MissingGlobal = "Could not find 'MediatorServices.{0}' ('MediatorServices' was undefined).";


    [Fact]
    public void InternetService_MissingScript_ThrowsClearError()
    {
        var js = new FakeInProcessRuntime(id => throw new JSException(String.Format(MissingGlobal, id.Split('.')[1])));

        var ex = Should.Throw<InvalidOperationException>(() => new InternetService(js));
        ex.Message.ShouldContain("<script src=\"_content/Shiny.Mediator.Blazor/Mediator.js\"></script>");
        ex.InnerException.ShouldBeOfType<JSException>();
    }


    [Fact]
    public void InternetService_ScriptLoaded_ReadsOnlineState()
    {
        var js = new FakeInProcessRuntime(id => id == "MediatorServices.isOnline" ? "true" : null);

        using var service = new InternetService(js);
        service.IsAvailable.ShouldBeTrue();
        js.Calls.ShouldBe(["MediatorServices.subscribe", "MediatorServices.isOnline"]);
    }


    [Fact]
    public async Task StorageService_MissingScript_ThrowsClearError()
    {
        var js = new FakeAsyncRuntime(new JSException(String.Format(MissingGlobal, "getStore")));
        var storage = new StorageService(js, TestHelpers.CreateTestSerializer());

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => storage.Get<string>("cat", "key", CancellationToken.None));
        ex.Message.ShouldContain("_content/Shiny.Mediator.Blazor/Mediator.js");
    }


    [Fact]
    public async Task StorageService_OtherJsErrors_AreNotRewritten()
    {
        var error = new JSException("QuotaExceededError");
        var storage = new StorageService(new FakeAsyncRuntime(error), TestHelpers.CreateTestSerializer());

        var ex = await Should.ThrowAsync<JSException>(() => storage.Set("cat", "key", "value", CancellationToken.None));
        ex.ShouldBeSameAs(error);
    }


    [Fact]
    public void JsInitializer_LoadsMediatorScript()
    {
        // Blazor auto-imports '{AssemblyName}.lib.module.js' from a Razor class library's wwwroot
        var dir = Path.Combine(FindRepoRoot(), "src", "Shiny.Mediator.Blazor", "wwwroot");
        File.Exists(Path.Combine(dir, "Mediator.js")).ShouldBeTrue();

        var initializer = Path.Combine(dir, "Shiny.Mediator.Blazor.lib.module.js");
        File.Exists(initializer).ShouldBeTrue();
        File.ReadAllText(initializer).ShouldContain("import('./Mediator.js')");
    }


    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ShinyMediator.slnx")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new InvalidOperationException("Repo root not found");
    }


    class FakeInProcessRuntime(Func<string, string?> invoke) : JSInProcessRuntime
    {
        public List<string> Calls { get; } = new();

        protected override string? InvokeJS(string identifier, string? argsJson, JSCallResultType resultType, long targetInstanceId)
        {
            this.Calls.Add(identifier);
            return invoke(identifier);
        }

        protected override string? InvokeJS(in JSInvocationInfo invocationInfo)
            => this.InvokeJS(invocationInfo.Identifier, invocationInfo.ArgsJson, invocationInfo.ResultType, invocationInfo.TargetInstanceId);

        protected override void BeginInvokeJS(long taskId, string identifier, string? argsJson, JSCallResultType resultType, long targetInstanceId)
            => throw new NotSupportedException();

        protected override void BeginInvokeJS(in JSInvocationInfo invocationInfo)
            => throw new NotSupportedException();

        protected override void EndInvokeDotNet(DotNetInvocationInfo invocationInfo, in DotNetInvocationResult invocationResult)
            => throw new NotSupportedException();
    }


    class FakeAsyncRuntime(Exception error) : IJSRuntime
    {
        const DynamicallyAccessedMemberTypes JsonSerialized = DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties;

        public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(JsonSerialized)] TValue>(string identifier, object?[]? args)
            => ValueTask.FromException<TValue>(error);

        public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(JsonSerialized)] TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => ValueTask.FromException<TValue>(error);
    }
}
