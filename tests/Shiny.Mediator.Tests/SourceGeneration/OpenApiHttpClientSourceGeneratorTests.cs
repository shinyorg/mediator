using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Shiny.Mediator.SourceGenerators;
using System.Text;
using Microsoft.Extensions.Configuration;
using ThemeParksApi;
using Xunit.Abstractions;

namespace Shiny.Mediator.Tests.SourceGeneration;


public class OpenApiHttpClientSourceGeneratorTests(ITestOutputHelper output)
{
    [Fact]
    public async Task e2e()
    {
        var services = new ServiceCollection();

        services.AddXUnitLogging(output);
        services.AddConfiguration(x =>
        {
            x.AddInMemoryCollection(new Dictionary<string, string>
            {
                {"Mediator:Http:*",  "https://api.themeparks.wiki/"}
            });
        });
        services.AddShinyMediator(x => x.AddGeneratedOpenApiClient());

        var sp = services.BuildServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();
        var result = await mediator.Request(new GetEntityLiveDataHttpRequest
        {
            Id = "66f5d97a-a530-40bf-a712-a6317c96b06d"
        });
    }


    [Fact(DisplayName = "OpenAPI - generator-emitted IJsonTypeInfoResolver wires response types end-to-end (no reflection fallback)")]
    public async Task e2e_GeneratedResolver_NoReflectionFallback()
    {
        // Sanity check: the generator must have emitted a resolver. Asserted by reflecting on the
        // user-namespace type, which depends on the ThemeParksApiGenerated.* generated source.
        var resolverType = typeof(ThemeParksApiGenerated.EntityLiveDataResponse).Assembly
            .GetType("ThemeParksApiGenerated.ThemeParksApiGeneratedJsonResolver");
        resolverType.ShouldNotBeNull("generator should have emitted ThemeParksApiGeneratedJsonResolver");

        // Resolver registers itself with Shiny.Json via a [ModuleInitializer]. To prove the wiring
        // works without the AssemblyInit reflection fallback masking the result, build a fresh
        // serializer + chain that contains ONLY our generated resolver, then deserialize a real
        // response from the wire.
        var serializer = new Shiny.Impl.DefaultJsonSerializer();
        serializer.Options.TypeInfoResolverChain.Add(
            (System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver)resolverType
                .GetField("Instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                .GetValue(null)!
        );

        using var http = new HttpClient();
        var json = await http.GetStringAsync("https://api.themeparks.wiki/v1/entity/66f5d97a-a530-40bf-a712-a6317c96b06d/live");

        var result = serializer.Deserialize<ThemeParksApiGenerated.EntityLiveDataResponse>(json);
        result.ShouldNotBeNull();
        result.Id.ShouldBe("66f5d97a-a530-40bf-a712-a6317c96b06d");
    }



    [Theory]
    [InlineData("./SourceGeneration/themeparksapi.yml")]
    // Newer ThemeParks spec: no operationIds (path-based names), inline response objects (no $ref
    // to a named schema), and two paths that collide on a name — /entity/{id}/schedule and
    // /entity/{id}/schedule/{year}/{month}. Regression fixture for both the inline-response
    // synthesis and the collision disambiguation.
    [InlineData("./SourceGeneration/themeparksapi-v1.yml")]
    // ThemeParks spec 1.17: boolean single-value enums (success: enum [false]) and integer enums
    // (error.code: enum [401]) which the YAML reader surfaces as decimal-backed values.
    [InlineData("./SourceGeneration/themeparksapi-v1.17.yml")]
    [InlineData("./SourceGeneration/fleet.json")]
    [InlineData("./SourceGeneration/test.json")]
    // discriminated models: oneOf/anyOf union (ASP.NET Core) and allOf inheritance (NSwag/Swashbuckle)
    [InlineData("./SourceGeneration/polymorphism-union.json")]
    [InlineData("./SourceGeneration/polymorphism-inheritance.json")]
    [InlineData("./SourceGeneration/openapi32.json")]
    public Task TestApis_Generation(string filePath)
    {
        var content = File.ReadAllText(filePath);
        var additionalFiles = new AdditionalText[] { new MockAdditionalText(filePath, content) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_property.ShinyMediatorOpenApiRegistrationNamespace"] = "ThisShouldBeTheNamespace",
            ["build_property.ShinyMediatorOpenApiRegistrationClassName"] = "Hello",
            ["build_property.ShinyMediatorOpenApiRegistrationMethodName"] = "World",
            ["build_property.ShinyMediatorOpenApiRegistrationUseInternalClass"] = "TrUE",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests",
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        return Verify(result).UseParameters(filePath);
    }
    
    [Fact]
    public Task Response_With_Json_Schema_Uses_Schema_Type_Not_HttpResponseMessage()
    {
        // Arrange: minimal OpenAPI with 200 -> application/json -> $ref Item
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /items:
            get:
              operationId: getItems
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Item'
        components:
          schemas:
            Item:
              type: object
              properties:
                id:
                  type: string
                name:
                  type: string
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("items.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        return Verify(result);
    }

    [Fact]
    public Task Response_With_204_NoContent_Falls_Back_To_HttpResponseMessage()
    {
        // Arrange: minimal OpenAPI with only 204 no content
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /ping:
            post:
              operationId: ping
              responses:
                '204':
                  description: No Content
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("ping.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        return Verify(result);
    }


    [Fact]
    public Task Response_With_Multiple_Success_Codes_Takes_The_Lowest()
    {
        // An operation declaring both 200 and 202 must generate IRequest<Accepted200> - the lowest
        // declared 2xx. The success codes were previously walked without stopping at the first match,
        // so the *last* one won (202 here), and both inline schemas synthesized "{opId}Response".
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /orders:
            post:
              operationId: createOrder
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Order'
                '202':
                  description: Accepted
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/OrderTicket'
        components:
          schemas:
            Order:
              type: object
              properties:
                id:
                  type: string
            OrderTicket:
              type: object
              properties:
                ticket:
                  type: string
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("orders.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        return Verify(result);
    }


    [Fact]
    public Task PathParameters_Should_Not_Appear_In_Generated_Handler_Names()
    {
        // This test ensures that when no operationId is specified, path parameters like {id}
        // are excluded from the generated handler name. Without the fix, this would generate
        // "GetAds{id}HttpRequestHandler" instead of "GetAdsHttpRequestHandler".
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /ads/{id}:
            get:
              parameters:
                - name: id
                  in: path
                  required: true
                  schema:
                    type: string
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          id:
                            type: string
                          title:
                            type: string
          /users/{userId}/posts/{postId}:
            get:
              parameters:
                - name: userId
                  in: path
                  required: true
                  schema:
                    type: string
                - name: postId
                  in: path
                  required: true
                  schema:
                    type: string
              responses:
                '200':
                  description: OK
          /items/{itemId}/details:
            delete:
              parameters:
                - name: itemId
                  in: path
                  required: true
                  schema:
                    type: integer
              responses:
                '204':
                  description: No Content
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("pathparams.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);

        // Verify that the generated source does NOT contain path parameters in handler names
        var generatedSources = result.GeneratedSources
            .Select(s => s.SourceText.ToString())
            .ToList();

        // Handler names should NOT contain curly braces
        foreach (var source in generatedSources)
        {
            Assert.DoesNotContain("{id}", source);
            Assert.DoesNotContain("{userId}", source);
            Assert.DoesNotContain("{postId}", source);
            Assert.DoesNotContain("{itemId}", source);
        }

        return Verify(result);
    }

    [Fact]
    public Task Hyphenated_Path_Segments_Should_Generate_Valid_CSharp_Identifiers()
    {
        // This test ensures that path segments with hyphens (like "entra-login") are
        // converted to valid C# identifiers (like "EntraLogin").
        // Without the fix, "/account/entra-login" would generate "PostAccountEntra-loginHttpRequest"
        // which is an invalid C# class name.
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /account/entra-login:
            post:
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          token:
                            type: string
          /api/user-management/role-assignments:
            get:
              responses:
                '200':
                  description: OK
          /v1/health-check/ping-pong:
            get:
              responses:
                '200':
                  description: OK
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("hyphens.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);

        // Verify that the generated source does NOT contain hyphens in handler/contract names (class definitions)
        var generatedSources = result.GeneratedSources
            .Select(s => s.SourceText.ToString())
            .ToList();

        // Handler/contract class names should NOT contain hyphens
        // Check class declarations, not string literals
        foreach (var source in generatedSources)
        {
            // Check that hyphenated names are NOT present as class names
            Assert.DoesNotContain("class PostAccountEntra-login", source);
            Assert.DoesNotContain("class GetApiUser-management", source);
            Assert.DoesNotContain("class GetV1Health-check", source);
        }

        // Verify that the correctly pascalized names ARE present
        var allSource = string.Join("\n", generatedSources);
        Assert.Contains("PostAccountEntraLogin", allSource);
        Assert.Contains("UserManagementRoleAssignments", allSource);
        Assert.Contains("HealthCheckPingPong", allSource);

        return Verify(result);
    }

    [Fact]
    public Task Generated_Properties_Should_Not_Use_Required_Keyword()
    {
        // This test ensures that generated properties do NOT use the C# 'required' keyword
        // as it breaks JSON converter generation. Properties should only use nullable type markers.
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /users/{id}:
            put:
              parameters:
                - name: id
                  in: path
                  required: true
                  schema:
                    type: string
                - name: filter
                  in: query
                  required: true
                  schema:
                    type: string
              requestBody:
                required: true
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/UserUpdateRequest'
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/User'
          /items:
            post:
              requestBody:
                required: false
                content:
                  application/json:
                    schema:
                      $ref: '#/components/schemas/ItemCreateRequest'
              responses:
                '201':
                  description: Created
        components:
          schemas:
            User:
              type: object
              properties:
                id:
                  type: string
                name:
                  type: string
            UserUpdateRequest:
              type: object
              properties:
                name:
                  type: string
            ItemCreateRequest:
              type: object
              properties:
                title:
                  type: string
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("required.yaml", openApi) };

        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);

        // Verify that the generated source does NOT contain the 'required' keyword for properties
        var generatedSources = result.GeneratedSources
            .Select(s => s.SourceText.ToString())
            .ToList();

        foreach (var source in generatedSources)
        {
            // The C# 'required' keyword should never appear before property types
            Assert.DoesNotContain("public required ", source);
        }

        return Verify(result);
    }

    [Fact(DisplayName = "OpenAPI - boolean enums fall back to bool, integer enums from YAML generate, string enums with spaces map member names")]
    public void NonString_Enums()
    {
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /items:
            get:
              operationId: getItems
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Item'
        components:
          schemas:
            Item:
              type: object
              properties:
                success:
                  type: boolean
                  enum:
                    - false
                code:
                  type: integer
                  enum:
                    - 401
                    - -1
                ratio:
                  type: number
                  enum:
                    - 1.5
                message:
                  type: string
                  enum:
                    - Too Many Requests
                    - OK
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("enums.yaml", openApi) };
        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        var item = result.GeneratedSources.Single(x => x.HintName.Contains("Item.") && !x.HintName.Contains("Converter")).SourceText.ToString();
        item.ShouldContain("public bool Success");
        item.ShouldContain("public ItemCode? Code");
        item.ShouldContain("public double Ratio");

        var code = result.GeneratedSources.Single(x => x.HintName.Contains("ItemCode")).SourceText.ToString();
        code.ShouldContain("Value401 = 401,");
        code.ShouldContain("ValueMinus1 = -1,");
        code.ShouldContain("JsonNumberEnumConverter<global::TestApi.ItemCode>");

        var message = result.GeneratedSources.Single(x => x.HintName.Contains("ItemMessage")).SourceText.ToString();
        message.ShouldContain("[global::System.Text.Json.Serialization.JsonStringEnumMemberName(\"Too Many Requests\")]");
        message.ShouldContain("TooManyRequests,");
        message.ShouldContain("    OK,");
    }


    [Fact(DisplayName = "OpenAPI - x-enumNames / x-enumFlags are ignored unless UseEnumNames is set")]
    public void Enum_Names_Are_Opt_In()
    {
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths: {}
        components:
          schemas:
            OrderStatus:
              type: integer
              enum: [1, 2]
              x-enumNames: [Open, Closed]
              x-enumFlags: true
        """;

        string Generate(bool useEnumNames)
        {
            var buildProps = new Dictionary<string, string>
            {
                ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
                ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
                ["build_property.RootNamespace"] = "UnitTests",
                ["build_property.AssemblyName"] = "UnitTests"
            };
            if (useEnumNames)
                buildProps["build_metadata.AdditionalFiles.UseEnumNames"] = "true";

            var result = RunGenerator([new MockAdditionalText("names.yaml", openApi)], buildProps);
            result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();
            return result.GeneratedSources.Single(x => x.HintName.Contains("OrderStatus")).SourceText.ToString();
        }

        var off = Generate(false);
        off.ShouldContain("Value1 = 1,");
        off.ShouldNotContain("[global::System.Flags]");

        var on = Generate(true);
        on.ShouldContain("Open = 1,");
        on.ShouldContain("Closed = 2,");
        on.ShouldContain("[global::System.Flags]");
    }


    [Fact(DisplayName = "OpenAPI - numeric enum parameters are sent as their value, string enums by name")]
    public void Enum_Parameters_Formatting()
    {
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /items/{status}:
            get:
              operationId: getItems
              parameters:
                - name: status
                  in: path
                  required: true
                  schema:
                    $ref: '#/components/schemas/Status'
                - name: statuses
                  in: query
                  schema:
                    type: array
                    items:
                      $ref: '#/components/schemas/Status'
                - name: colour
                  in: query
                  schema:
                    $ref: '#/components/schemas/Colour'
                - name: X-Status
                  in: header
                  schema:
                    $ref: '#/components/schemas/Status'
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        type: string
        components:
          schemas:
            Status:
              type: integer
              enum: [0, 1, 2]
            Colour:
              type: string
              enum: [red, green]
        """;

        var additionalFiles = new AdditionalText[] { new MockAdditionalText("enumparams.yaml", openApi) };
        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };

        var result = RunGenerator(additionalFiles, buildProps);
        result.Diagnostics.Where(x => x.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        var handler = result.GeneratedSources.Single(x => x.HintName.Contains("GetItemsHttpRequestHandler")).SourceText.ToString();
        handler.ShouldContain("FormatPath(request.Status, true)");
        handler.ShouldContain("AppendQuery(route, \"statuses\", request.Statuses, true)");
        handler.ShouldContain("AppendQuery(route, \"colour\", request.Colour);");
        handler.ShouldContain("AddHeader(httpRequest, \"X-Status\", request.XStatus, true)");
    }


    [Fact(DisplayName = "OpenAPI - type-less nullable (nullable + allOf $ref) stays nullable and mixed oneOf stays string (YAML)")]
    public void TypeLess_Nullable_And_Mixed_OneOf_Yaml()
    {
        // Microsoft.OpenApi 3.9+ drops `nullable: true` when the schema has no `type` (OpenAPI.NET #2967)
        // and folds a oneOf of plain types into one multi-flag type - OpenApiCompat keeps the old output
        var openApi = """
        openapi: 3.0.1
        info:
          title: Test API
          version: '1.0'
        paths:
          /items:
            get:
              operationId: getItems
              responses:
                '200':
                  description: OK
                  content:
                    application/json:
                      schema:
                        $ref: '#/components/schemas/Item'
        components:
          schemas:
            State:
              type: string
              enum: [ON, OFF]
            Price:
              type: object
              properties:
                amount:
                  type: number
            Item:
              type: object
              required: [state, price, flowState, plainState, value]
              properties:
                state:
                  nullable: true # block style, with a comment
                  allOf:
                    - $ref: '#/components/schemas/State'
                price:
                  # a sequence item that starts with nullable - the tag must line up with its siblings
                  oneOf:
                    - nullable: true
                      allOf:
                        - $ref: '#/components/schemas/Price'
                flowState: { nullable: true, allOf: [ { $ref: '#/components/schemas/State' } ] }
                plainState:
                  allOf:
                    - $ref: '#/components/schemas/State'
                value:
                  oneOf:
                    - type: string
                    - type: number
                    - type: object
        """.ReplaceLineEndings("\r\n");

        var item = GenerateItem(new MockAdditionalText("nullable.yaml", openApi));
        item.ShouldContain("public global::TestApi.State? State");
        item.ShouldContain("public global::TestApi.Price Price");
        item.ShouldContain("public global::TestApi.State? FlowState");
        item.ShouldContain("public global::TestApi.State PlainState");
        item.ShouldContain("public string Value");
    }


    [Fact(DisplayName = "OpenAPI - type-less nullable (nullable + allOf $ref) stays nullable (JSON)")]
    public void TypeLess_Nullable_Json()
    {
        var openApi = """
        {
          "openapi": "3.0.1",
          "info": { "title": "Test API", "version": "1.0" },
          "paths": {
            "/items": {
              "get": {
                "operationId": "getItems",
                "responses": {
                  "200": {
                    "description": "OK",
                    "content": { "application/json": { "schema": { "$ref": "#/components/schemas/Item" } } }
                  }
                }
              }
            }
          },
          "components": {
            "schemas": {
              "State": { "type": "string", "enum": [ "ON", "OFF" ] },
              "Item": {
                "type": "object",
                "required": [ "state", "plainState" ],
                "properties": {
                  "state": { "nullable": true, "allOf": [ { "$ref": "#/components/schemas/State" } ] },
                  "plainState": { "allOf": [ { "$ref": "#/components/schemas/State" } ] }
                }
              }
            }
          }
        }
        """;

        var item = GenerateItem(new MockAdditionalText("nullable.json", openApi));
        item.ShouldContain("public global::TestApi.State? State");
        item.ShouldContain("public global::TestApi.State PlainState");
    }


    static string GenerateItem(AdditionalText file)
    {
        var buildProps = new Dictionary<string, string>
        {
            ["build_metadata.AdditionalFiles.SourceItemGroup"] = "MediatorHttp",
            ["build_metadata.AdditionalFiles.Namespace"] = "TestApi",
            ["build_property.RootNamespace"] = "UnitTests",
            ["build_property.AssemblyName"] = "UnitTests"
        };
        var result = RunGenerator([file], buildProps);
        result.Diagnostics.ShouldBeEmpty();

        return result.GeneratedSources
            .Single(x => x.HintName.Contains("Item.") && !x.HintName.Contains("Converter"))
            .SourceText
            .ToString();
    }


    static GeneratorRunResult RunGenerator(AdditionalText[] additionalFiles, Dictionary<string, string> buildProps)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText("""
            namespace Dummy { public class C { } }
            """);

        var compilation = CSharpCompilation.Create(
            assemblyName: "UnitTests.Dynamic",
            syntaxTrees: [syntaxTree],
            references: [
                MetadataReference.CreateFromFile(typeof(IMediator).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(ICommand).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(MediatorHttpGroupAttribute).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Task).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(CancellationToken).Assembly.Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
                MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location)
            ],
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new OpenApiHttpClientSourceGenerator();
        var optionsProvider = new MockAnalyzerConfigOptionsProvider(buildProps);

        var driver = CSharpGeneratorDriver.Create(
            generators: [generator.AsSourceGenerator()],
            additionalTexts: additionalFiles,
            parseOptions: syntaxTree.Options as CSharpParseOptions,
            optionsProvider: optionsProvider);

        var runDriver = driver.RunGenerators(compilation);
        return runDriver.GetRunResult().Results[0];
    }
}

internal class MockAdditionalText(string path, string content) : AdditionalText
{
    public override string Path { get; } = path;
    public override SourceText? GetText(CancellationToken cancellationToken = default) => SourceText.From(content, Encoding.UTF8);
}