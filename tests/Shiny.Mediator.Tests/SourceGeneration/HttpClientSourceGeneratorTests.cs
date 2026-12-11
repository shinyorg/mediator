using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Shiny.Mediator.SourceGenerators;

namespace Shiny.Mediator.Tests.SourceGeneration;


public class HttpClientSourceGeneratorTests
{

    [Fact]
    public Task Generate_SimpleGetRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/users")]
            public class GetUsersRequest : IRequest<UserListResult>
            {
            }
            
            public class UserListResult
            {
                public List<string> Users { get; set; } = new();
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_GetRequestWithRouteParameter_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/users/{UserId}")]
            public class GetUserRequest : IRequest<UserResult>
            {
                public int UserId { get; set; }
            }
            
            public class UserResult
            {
                public string Name { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_GetRequestWithQueryParameter_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/search")]
            public class SearchRequest : IRequest<SearchResult>
            {
                [Query("query")]
                public string SearchTerm { get; set; } = string.Empty;
            }
            
            public class SearchResult
            {
                public int Count { get; set; }
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_PostRequestWithBody_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Post("/api/users")]
            public class CreateUserRequest : IRequest<UserResult>
            {
                [Body]
                public CreateUserBody? Body { get; set; }
            }
            
            public class CreateUserBody
            {
                public string Name { get; set; } = string.Empty;
                public string Email { get; set; } = string.Empty;
            }
            
            public class UserResult
            {
                public int Id { get; set; }
                public string Name { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_RequestWithHeaders_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/data")]
            public class GetDataRequest : IRequest<DataResult>
            {
                [Header("X-Api-Key")]
                public string ApiKey { get; set; } = string.Empty;
                
                [Header]
                public string Authorization { get; set; } = string.Empty;
            }
            
            public class DataResult
            {
                public string Data { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_ComplexRequestWithAllFeatures_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Post("/api/orders/{OrderId}")]
            public class UpdateOrderRequest : IRequest<OrderResult>
            {
                public int OrderId { get; set; }
                
                [Query("status")]
                public string Status { get; set; } = string.Empty;
                
                [Header("X-Custom-Header")]
                public string CustomHeader { get; set; } = string.Empty;
                
                [Header]
                public string? Authorization { get; set; }
                
                [Body]
                public UpdateOrderBody? Body { get; set; }
            }
            
            public class UpdateOrderBody
            {
                public decimal Amount { get; set; }
                public string Notes { get; set; } = string.Empty;
            }
            
            public class OrderResult
            {
                public int Id { get; set; }
                public string Status { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_StreamRequest_ShouldGenerateStreamHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/events")]
            public class StreamEventsRequest : IStreamRequest<EventItem>
            {
            }
            
            public class EventItem
            {
                public string Message { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_StreamRequestWithServerSentEvents_ShouldGenerateStreamHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/sse")]
            public class ServerSentEventsRequest : IStreamRequest<EventItem>, IServerSentEventsStream
            {
            }
            
            public class EventItem
            {
                public string Data { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_MultipleRequests_ShouldGenerateAllHandlersAndRegistration()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/users")]
            public class GetUsersRequest : IRequest<UserListResult>
            {
            }
            
            [Post("/api/users")]
            public class CreateUserRequest : IRequest<UserResult>
            {
                [Body]
                public CreateUserBody? Body { get; set; }
            }
            
            [Put("/api/users/{UserId}")]
            public class UpdateUserRequest : IRequest<UserResult>
            {
                public int UserId { get; set; }
                
                [Body]
                public UpdateUserBody? Body { get; set; }
            }
            
            [Delete("/api/users/{UserId}")]
            public class DeleteUserRequest : IRequest<DeleteResult>
            {
                public int UserId { get; set; }
            }
            
            public class UserListResult
            {
                public List<string> Users { get; set; } = new();
            }
            
            public class UserResult
            {
                public int Id { get; set; }
                public string Name { get; set; } = string.Empty;
            }
            
            public class CreateUserBody
            {
                public string Name { get; set; } = string.Empty;
            }
            
            public class UpdateUserBody
            {
                public string Name { get; set; } = string.Empty;
            }
            
            public class DeleteResult
            {
                public bool Success { get; set; }
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_PutRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Put("/api/settings")]
            public class UpdateSettingsRequest : IRequest<SettingsResult>
            {
                [Body]
                public SettingsBody? Body { get; set; }
            }
            
            public class SettingsBody
            {
                public bool Enabled { get; set; }
            }
            
            public class SettingsResult
            {
                public string Status { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_PatchRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Patch("/api/users/{UserId}")]
            public class PatchUserRequest : IRequest<UserResult>
            {
                public int UserId { get; set; }
                
                [Body]
                public PatchBody? Body { get; set; }
            }
            
            public class PatchBody
            {
                public string? Name { get; set; }
            }
            
            public class UserResult
            {
                public int Id { get; set; }
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_DeleteRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Delete("/api/items/{ItemId}")]
            public class DeleteItemRequest : IRequest<DeleteResult>
            {
                public int ItemId { get; set; }
            }
            
            public class DeleteResult
            {
                public bool Success { get; set; }
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_PocTestsRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/poc/test/{RouteParameter}")]
            public class PocTests : IRequest<ResultObject>
            {
                public int RouteParameter { get; set; }
                
                [Header("X-Custom-Header")] 
                public string TestValue { get; set; } = string.Empty;
                
                [Header]
                public string? Test2Value { get; set; }
            
                [Query("TestQuery")]
                public int? QueryValue { get; set; }
            
                [Body]
                public TestBody? Body { get; set; }
            }
            
            public class TestBody
            {
                public string Hello { get; set; } = string.Empty;
            }
            
            public class ResultObject
            {
                public string World { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_PocStreamRequest_ShouldGenerateStreamHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/poc/stream/")]
            public class PocStreamRequest : IStreamRequest<ResultObject>;
            
            public class ResultObject
            {
                public string World { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public void Generate_MultipleBodyAttributes_ShouldReportError()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Post("/api/test")]
            public class TestRequest : IRequest<TestResult>
            {
                [Body]
                public TestBody1? Body1 { get; set; }
                
                [Body]
                public TestBody2? Body2 { get; set; }
            }
            
            public class TestBody1
            {
                public string Value1 { get; set; } = string.Empty;
            }
            
            public class TestBody2
            {
                public string Value2 { get; set; } = string.Empty;
            }
            
            public class TestResult
            {
                public string Value { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        
        // Should report diagnostic error
        result.Diagnostics.ShouldNotBeEmpty();
        result.Diagnostics[0].Id.ShouldBe("SHINYMED_HTTP002");
    }

    [Fact]
    public void Generate_MissingRouteParameterProperty_ShouldReportError()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/users/{UserId}")]
            public class GetUserRequest : IRequest<UserResult>
            {
                // Missing UserId property!
            }
            
            public class UserResult
            {
                public string Name { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        
        // Should report diagnostic error
        result.Diagnostics.ShouldNotBeEmpty();
        result.Diagnostics[0].Id.ShouldBe("SHINYMED_HTTP003");
    }

    [Fact]
    public void Generate_ClassWithoutHttpAttribute_ShouldNotGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            
            namespace TestNamespace;
            
            public class NoAttributeRequest : IRequest<TestResult>
            {
            }
            
            public class TestResult
            {
                public string Value { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        
        // Should not generate any handlers
        result.GeneratedSources.ShouldBeEmpty();
    }

    [Fact]
    public void Generate_ClassWithoutMediatorInterface_ShouldReportError()
    {
        var source = """
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/test")]
            public class NoInterfaceRequest
            {
            }
            """;

        var result = RunGenerator(source);
        
        // Should report diagnostic error
        result.Diagnostics.ShouldNotBeEmpty();
        result.Diagnostics[0].Id.ShouldBe("SHINYMED_HTTP001");
    }

    [Fact]
    public Task Generate_PropertyWithoutAttributes_NotInRoute_ShouldBeIgnored()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/users/{UserId}")]
            public class GetUserRequest : IRequest<UserResult>
            {
                public int UserId { get; set; }
                
                // This property should be ignored (not added as query param automatically)
                public string? IgnoredProperty { get; set; }
            }
            
            public class UserResult
            {
                public string Name { get; set; } = string.Empty;
            }
            """;

        var result = RunGenerator(source);
        return Verify(result);
    }

    [Fact]
    public Task Generate_RecordGetRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/things/{Id}")]
            public record GetThing : IRequest<Thing>
            {
                public int Id { get; init; }
            
                [Query("q")]
                public string? Filter { get; init; }
            }
            
            public record Thing(int Id, string Name);
            """;

        var result = RunGenerator(source);
        result.Diagnostics.ShouldBeEmpty();
        result.GeneratedSources.Select(x => x.HintName).ShouldContain("TestNamespace.GetThingHandler.g.cs");
        return Verify(result);
    }


    [Fact]
    public Task Generate_PositionalRecordClassPostRequest_ShouldGenerateHandler()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Post("/api/things/{Category}")]
            public record class CreateThing(
                string Category,
                [property: Body] NewThing Body,
                [property: Header("X-Api-Key")] string ApiKey
            ) : IRequest<Thing>;
            
            public record NewThing(string Name);
            public record Thing(int Id, string Name);
            """;

        var result = RunGenerator(source);
        result.Diagnostics.ShouldBeEmpty();
        // the implicit record EqualityContract property must not leak into the handler
        result.GeneratedSources.Single(x => x.HintName == "TestNamespace.CreateThingHandler.g.cs")
            .SourceText.ToString().ShouldNotContain("EqualityContract");
        return Verify(result);
    }


    [Theory]
    [InlineData("public class")]
    [InlineData("public record")]
    [InlineData("public record class")]
    [InlineData("public sealed record")]
    public void Generate_PostRequestWithBody_CompilesWithoutWarnings(string declaration)
    {
        var source = $$"""
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Post("/api/users/{Id}")]
            {{declaration}} CreateUserRequest : IRequest<UserResult>
            {
                public int Id { get; set; }
            
                [Body]
                public CreateUserBody? Body { get; set; }
            }
            
            [Put("/api/users")]
            {{declaration}} UpdateUserRequest : IRequest<UserResult>
            {
                [Body]
                public CreateUserBody? Body { get; set; }
            }
            
            [Post("/api/users/stream")]
            {{declaration}} StreamUsersRequest : IStreamRequest<UserResult>
            {
                [Body]
                public CreateUserBody? Body { get; set; }
            }
            
            public class CreateUserBody
            {
                public string Name { get; set; } = string.Empty;
            }
            
            public class UserResult
            {
                public int Id { get; set; }
            }
            """;

        var compilation = CreateFullCompilation(source);
        var driver = CSharpGeneratorDriver.Create(
            generators: [new HttpClientSourceGenerator().AsSourceGenerator()],
            optionsProvider: new TestAnalyzerConfigOptionsProvider("TestNamespace")
        );
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        generatorDiagnostics.ShouldBeEmpty();
        output.SyntaxTrees.Count().ShouldBe(5); // source + 3 handlers + registration

        var problems = output
            .GetDiagnostics()
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .Select(x => x.ToString())
            .ToList();

        problems.ShouldBeEmpty();
    }


    [Fact]
    public void Generate_GenericRequest_ReportsDiagnostic()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/things")]
            public record GetThing<T> : IRequest<T>;
            """;

        var result = RunGenerator(source);
        result.Diagnostics.Select(x => x.Id).ShouldBe(["SHINYMED_HTTP005"]);
        result.GeneratedSources.ShouldBeEmpty();
    }


    [Fact]
    public void Generate_NullRoute_ReportsDiagnostic()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get(null)]
            public record GetThing : IRequest<string>;
            """;

        var result = RunGenerator(source);
        result.Diagnostics.Select(x => x.Id).ShouldBe(["SHINYMED_HTTP004"]);
        result.GeneratedSources.ShouldBeEmpty();
    }


    [Fact]
    public void Generate_RecordWithoutRequestInterface_ReportsDiagnostic()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/things")]
            public record GetThing;
            """;

        var result = RunGenerator(source);
        result.Diagnostics.Select(x => x.Id).ShouldBe(["SHINYMED_HTTP001"]);
    }


    [Fact]
    public void RegistrationProperties_FromSourceGeneratorsTargets_AreApplied()
    {
        var source = """
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [Get("/api/things")]
            public class GetThings : IRequest<string>;
            """;

        // the MSBuild property names declared as <CompilerVisibleProperty> in SourceGenerators.targets
        var result = RunGenerator(source, buildProperties: new Dictionary<string, string>
        {
            ["ShinyMediatorHttpRegistrationNamespace"] = "My.Http",
            ["ShinyMediatorHttpRegistrationUseInternalClass"] = "true",
            ["ShinyMediatorHttpRegistrationClassName"] = "MyHttpRegistration",
            ["ShinyMediatorHttpRegistrationMethodName"] = "AddMyHttp"
        });

        result.Diagnostics.ShouldBeEmpty();
        var registration = result.GeneratedSources.Single(x => x.HintName == "MyHttpRegistration.g.cs").SourceText.ToString();
        registration.ShouldContain("namespace My.Http;");
        registration.ShouldContain("internal static class MyHttpRegistration");
        registration.ShouldContain("AddMyHttp(this global::Shiny.Mediator.ShinyMediatorBuilder");
        result.GeneratedSources.Select(x => x.HintName).ShouldContain("My.Http.GetThingsHandler.g.cs");
    }


    [Fact]
    public void EveryBuildPropertyTheGeneratorsRead_IsACompilerVisibleProperty()
    {
        // a generator only sees build_property.X when the targets declare <CompilerVisibleProperty Include="X"/>
        var root = FindRepoRoot();
        var generatorDir = Path.Combine(root, "src", "Shiny.Mediator.SourceGenerators");
        var targets = File.ReadAllText(Path.Combine(generatorDir, "SourceGenerators.targets"));

        var declared = System.Text.RegularExpressions.Regex
            .Matches(targets, "CompilerVisibleProperty Include=\"([A-Za-z0-9_]+)\"")
            .Select(x => x.Groups[1].Value)
            .ToHashSet();

        var read = Directory
            .GetFiles(generatorDir, "*.cs")
            .Select(File.ReadAllText)
            .SelectMany(code => System.Text.RegularExpressions.Regex
                .Matches(code, "build_property\\.([A-Za-z0-9_]+)|GetBuildProperty\\(\\s*\"([A-Za-z0-9_]+)\"")
                .Select(x => x.Groups[1].Success ? x.Groups[1].Value : x.Groups[2].Value))
            .Distinct()
            .ToList();

        read.ShouldNotBeEmpty();
        read.Where(x => !declared.Contains(x)).ShouldBeEmpty();
    }


    [Fact]
    public void NumberEnum_IsSentAsItsValue()
    {
        var source = """
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            [JsonConverter(typeof(JsonNumberEnumConverter<Priority>))]
            public enum Priority { Low = 1, High = 2 }
            public enum Colour { Red, Green }
            
            [Get("/api/things/{Level}")]
            public class GetThings : IRequest<string>
            {
                public Priority Level { get; set; }
                [Query] public Priority? Filter { get; set; }
                [Query] public List<Priority>? Many { get; set; }
                [Query] public Colour Colour { get; set; }
                [Header("X-Priority")] public Priority[]? Header { get; set; }
            }
            """;

        // JsonConverterAttribute must resolve, so this needs the full runtime references
        var driver = CSharpGeneratorDriver.Create(
            generators: [new HttpClientSourceGenerator().AsSourceGenerator()],
            optionsProvider: new TestAnalyzerConfigOptionsProvider("TestNamespace")
        );
        var result = driver.RunGenerators(CreateFullCompilation(source)).GetRunResult().Results[0];
        result.Diagnostics.ShouldBeEmpty();
        var handler = result.GeneratedSources.Single(x => x.HintName == "TestNamespace.GetThingsHandler.g.cs").SourceText.ToString();

        handler.ShouldContain("FormatPath(request.Level, true)");
        handler.ShouldContain("AppendQuery(route, \"Filter\", request.Filter, true)");
        handler.ShouldContain("AppendQuery(route, \"Many\", request.Many, true)");
        handler.ShouldContain("AppendQuery(route, \"Colour\", request.Colour);");
        handler.ShouldContain("AddHeader(httpRequest, \"X-Priority\", request.Header, true)");
    }


    [Fact]
    public void ValueTypeQueryAndHeaderParameters_CompileWithoutWarnings()
    {
        var source = """
            using System;
            using System.Collections.Generic;
            using Shiny.Mediator;
            using Shiny.Mediator.Http;
            
            namespace TestNamespace;
            
            public enum Colour { Red, Green }
            
            [Get("/api/things/{Id}/{When}")]
            public record GetThings : IRequest<string>
            {
                public int Id { get; init; }
                public DateOnly When { get; init; }
                [Query] public int Page { get; init; }
                [Query] public decimal? Price { get; init; }
                [Query] public List<string>? Tags { get; init; }
                [Query] public Colour Colour { get; init; }
                [Header("X-Count")] public int Count { get; init; }
                [Query("filter[\"name\"]")] public string? Quoted { get; init; }
            }
            """;

        var compilation = CreateFullCompilation(source);
        var driver = CSharpGeneratorDriver.Create(
            generators: [new HttpClientSourceGenerator().AsSourceGenerator()],
            optionsProvider: new TestAnalyzerConfigOptionsProvider("TestNamespace")
        );
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

        generatorDiagnostics.ShouldBeEmpty();
        output
            .GetDiagnostics()
            .Where(x => x.Severity >= DiagnosticSeverity.Warning)
            .Select(x => x.ToString())
            .ShouldBeEmpty();
    }


    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Build.slnf")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new InvalidOperationException("Repository root (Build.slnf) not found");
    }


    // compiles the generated handlers against the real runtime so compiler warnings (CS9107 etc.) surface
    static Compilation CreateFullCompilation(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Concat([
                typeof(IMediator).Assembly.Location,
                typeof(ICommand).Assembly.Location,
                typeof(Shiny.ISerializer).Assembly.Location,
                typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly.Location,
                typeof(Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions).Assembly.Location,
                typeof(Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions).Assembly.Location
            ])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(x => MetadataReference.CreateFromFile(x));

        return CSharpCompilation.Create(
            "TestAssembly",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );
    }

    static GeneratorRunResult RunGenerator(
        string source,
        string? rootNamespace = null,
        string? httpNamespace = null,
        IReadOnlyDictionary<string, string>? buildProperties = null
    )
    {
        var compilation = CreateCompilation(source);
        var generator = new HttpClientSourceGenerator().AsSourceGenerator();
        
        var optionsProvider = new TestAnalyzerConfigOptionsProvider(
            rootNamespace ?? "TestNamespace",
            httpNamespace,
            buildProperties
        );
        
        var driver = CSharpGeneratorDriver.Create(
            generators: [generator],
            optionsProvider: optionsProvider
        );
        
        var runDriver = driver.RunGenerators(compilation);
        return runDriver.GetRunResult().Results[0];
    }

    static Compilation CreateCompilation(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);

        return CSharpCompilation.Create(
            "TestAssembly",
            [syntaxTree],
            [
                MetadataReference.CreateFromFile(typeof(IMediator).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ICommand).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(MediatorHttpGroupAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Task).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(CancellationToken).Assembly.Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
                MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location)
            ],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}

// Test helper class for providing analyzer config options
class TestAnalyzerConfigOptionsProvider(
    string rootNamespace,
    string? httpNamespace = null,
    IReadOnlyDictionary<string, string>? buildProperties = null
) : AnalyzerConfigOptionsProvider
{
    private readonly TestAnalyzerConfigOptions options = new(rootNamespace, httpNamespace, buildProperties);

    public override AnalyzerConfigOptions GlobalOptions => options;

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => options;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => options;
}

class TestAnalyzerConfigOptions : AnalyzerConfigOptions
{
    private readonly Dictionary<string, string> options = new();

    // keys use the MSBuild property names (as declared in SourceGenerators.targets), without the build_property. prefix
    public TestAnalyzerConfigOptions(string rootNamespace, string? httpNamespace, IReadOnlyDictionary<string, string>? buildProperties)
    {
        this.options["build_property.RootNamespace"] = rootNamespace;
        if (httpNamespace != null)
            this.options["build_property.ShinyMediatorHttpRegistrationNamespace"] = httpNamespace;

        foreach (var pair in buildProperties ?? new Dictionary<string, string>())
            this.options["build_property." + pair.Key] = pair.Value;
    }

    public override bool TryGetValue(string key, out string value)
    {
        return options.TryGetValue(key, out value!);
    }
}
