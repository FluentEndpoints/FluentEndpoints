using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using FluentEndpoints.Tests.Endpoints.Documented;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Shouldly;

namespace FluentEndpoints.Tests;

public class OpenApiTests(EndpointApps apps)
{
    private const string ErrorCodes =
        """{"type":"object","properties":{"errorCodes":{"type":"object","additionalProperties":"""
        + """{"type":"array","items":{"type":["null","string"]}}}}}""";

    private const string ValidationProblem =
        $"application/problem+json allOf HttpValidationProblemDetails, {ErrorCodes}";

    private const string OwnError = "application/json ErrorBody";

    private const string MergedProblem =
        $"application/problem+json anyOf allOf HttpValidationProblemDetails, {ErrorCodes}, ProblemDetails";

    private const string ComponentReference = "#/components/schemas/";

    [Fact]
    public async Task Documents_Match_Rdf_Except_400()
    {
        var generated = await DocumentAsync(apps.Generated);
        var rdf = await DocumentAsync(apps.Rdf);

        var operations = OperationsWithout400(generated);
        var rdfOperations = OperationsWithout400(rdf);

        operations.Keys.ShouldBe(rdfOperations.Keys, ignoreOrder: true);
        operations.Keys
            .Where(key => !JsonNode.DeepEquals(operations[key], rdfOperations[key]))
            .ShouldBeEmpty();
        Differences(Schemas(generated), Schemas(rdf)).ShouldBe([nameof(HttpValidationProblemDetails)]);
    }

    [Fact]
    public async Task Request_Values_Document_A_Validation_Problem()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/values/query");

        bodies.ShouldBe([ValidationProblem]);
    }

    [Fact]
    public async Task Own_400_With_Another_Media_Type_Keeps_Both()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/own");

        bodies.ShouldBe([OwnError, ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Own_400_With_The_Same_Media_Type_Becomes_AnyOf()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/problem");

        bodies.ShouldBe([MergedProblem]);
    }

    [Fact]
    public async Task Own_Bodies_With_The_Same_Media_Type_Become_AnyOf_In_Metadata_Order()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/shared");

        bodies.ShouldBe(["application/json anyOf ErrorBody, Item", ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Own_Collection_400_Keeps_Its_Item_Reference()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/array");

        bodies.ShouldBe(
            [
                $$$"""application/json {"type":"array","items":{"$ref":"{{{ComponentReference}}}ErrorBody"}}""",
                ValidationProblem,
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Existing_Media_Type_Keeps_What_Another_Transformer_Set()
    {
        await using var app = await StartAsync(
            MapDocumented,
            services => services
                .AddOpenApi(options => options.AddOperationTransformer((operation, _, _) =>
                {
                    if (operation.Responses?.GetValueOrDefault("400")?.Content is { } content
                        && content.TryGetValue("application/problem+json", out var entry)
                        && entry is OpenApiMediaType mediaType)
                    {
                        mediaType.Example = JsonValue.Create("kept");
                    }

                    return Task.CompletedTask;
                }))
                .AddFluentEndpoints());

        var document = await DocumentAsync(app);

        document["paths"]!["/documented/problem"]!["get"]!["responses"]!["400"]!
            ["content"]!["application/problem+json"]!["example"]!
            .GetValue<string>()
            .ShouldBe("kept");
        BadRequestBodies(document, "/documented/problem").ShouldBe([MergedProblem]);
    }

    [Fact]
    public void Route_Handler_Conventions_Reach_The_Endpoint_Metadata()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Produced)));

        shape.ShouldContain("produces 201 Item application/json");
    }

    [Fact]
    public async Task Attribute_400_Is_Kept()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/attribute");

        bodies.ShouldBe([OwnError, ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Text_Attribute_400_Is_Kept_As_Plain_Text()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/text");

        bodies.ShouldBe(["""text/plain {"type":"string"}""", ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Own_400_Without_A_Body_Gains_The_Validation_Problem()
    {
        var bodies = BadRequestBodies(await DocumentAsync(apps.Generated), "/documented/empty");

        bodies.ShouldBe([ValidationProblem]);
    }

    [Fact]
    public async Task Validation_Problem_Declared_By_A_Group_Is_Documented_Once()
    {
        await using var app = await StartAsync(
            routes => routes
                .MapGroup(string.Empty)
                .ProducesValidationProblem()
                .MapFluentEndpoints(x => x.Documented),
            AddFluentEndpointsAndOpenApi);

        var bodies = BadRequestBodies(await DocumentAsync(app), "/documented/own");

        bodies.ShouldBe([OwnError, ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Body_Declared_By_A_Group_Comes_First_In_AnyOf()
    {
        await using var app = await StartAsync(
            routes => routes
                .MapGroup(string.Empty)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .MapFluentEndpoints(x => x.Documented),
            AddFluentEndpointsAndOpenApi);

        var bodies = BadRequestBodies(await DocumentAsync(app), "/documented/own");

        bodies.ShouldBe(
            [
                OwnError,
                $"application/problem+json anyOf ProblemDetails, allOf HttpValidationProblemDetails, {ErrorCodes}",
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Registering_Twice_Gives_The_Same_Document()
    {
        await using var once = await StartAsync(
            MapDocumented,
            AddFluentEndpointsAndOpenApi);
        await using var twice = await StartAsync(
            MapDocumented,
            services =>
            {
                services.AddFluentEndpoints();
                services.AddFluentEndpoints();
                services.AddOpenApi();
            });

        var document = await DocumentAsync(twice);
        var expected = await DocumentAsync(once);

        JsonNode.DeepEquals(document, expected).ShouldBeTrue();
    }

    [Fact]
    public async Task Validation_Problem_Is_Documented_When_The_App_Context_Lacks_It()
    {
        await using var app = await StartAsync(
            routes =>
            {
                routes.MapFluentEndpoints(x => x.Documented);
                routes.MapFluentEndpoints(x => x.Chosen);
            },
            services =>
            {
                services
                    .ConfigureHttpJsonOptions(options =>
                        options.SerializerOptions.TypeInfoResolver = AppJsonContext.Default)
                    .AddFluentEndpoints();
                services.AddOpenApi();
            });

        var document = await DocumentAsync(app);

        BadRequestBodies(document, "/chosen/address", "put").ShouldBe([ValidationProblem]);
        BadRequestBodies(document, "/documented/own").ShouldBe([OwnError, ValidationProblem], ignoreOrder: true);
        BadRequestBodies(document, "/documented/problem").ShouldBe([MergedProblem]);
    }

    [Fact]
    public async Task Validation_Problem_Is_Documented_When_The_App_Context_Is_Assigned_Afterwards()
    {
        await using var app = await StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Chosen),
            services =>
            {
                services.AddFluentEndpoints();
                services.ConfigureHttpJsonOptions(options =>
                    options.SerializerOptions.TypeInfoResolver = AppJsonContext.Default);
                services.AddOpenApi();
            });

        var bodies = BadRequestBodies(await DocumentAsync(app), "/chosen/address", "put");

        bodies.ShouldBe([ValidationProblem]);
    }

    [Fact]
    public void Registering_Twice_Appends_The_Problem_Context_Once()
    {
        var collection = new ServiceCollection().AddOptions();
        collection.AddFluentEndpoints();
        collection.AddFluentEndpoints();
        using var services = collection
            .ConfigureHttpJsonOptions(options =>
                options.SerializerOptions.TypeInfoResolverChain.Add(AppJsonContext.Default))
            .BuildServiceProvider();

        var chain = services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions.TypeInfoResolverChain;

        chain.Count(resolver => resolver is JsonSerializerContext).ShouldBe(2);
        chain[^2].ShouldBe(AppJsonContext.Default);
    }

    [Fact]
    public async Task A_Second_Document_Is_Merged_Too()
    {
        await using var app = await StartAsync(
            MapDocumented,
            services =>
            {
                services.AddFluentEndpoints();
                services.AddOpenApi().AddOpenApi("v2");
            });

        var bodies = BadRequestBodies(await DocumentAsync(app, "v2"), "/documented/problem");

        bodies.ShouldBe([MergedProblem]);
    }

    [Fact]
    public async Task Every_Reference_Points_To_A_Component()
    {
        var document = await DocumentAsync(apps.Generated);

        var references = References(document);

        references
            .Except(Schemas(document).Select(schema => ComponentReference + schema.Key))
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Bodies_Without_A_Reference_Id_Are_Inlined(string? id)
    {
        await using var app = await StartAsync(
            MapDocumented,
            services =>
            {
                services.AddFluentEndpoints();
                services.AddOpenApi(options => options.CreateSchemaReferenceId = type =>
                    type.Type == typeof(HttpValidationProblemDetails)
                        ? id
                        : OpenApiOptions.CreateDefaultSchemaReferenceId(type));
            });

        var document = await DocumentAsync(app);
        var added = BadRequestBodies(document, "/documented/own");
        var documented = BadRequestBodies(document, "/documented/attribute");

        Schemas(document).ShouldNotContainKey(nameof(HttpValidationProblemDetails));
        added.ShouldBe(documented, ignoreOrder: true);
    }

    [Fact]
    public async Task Merging_Adds_No_Components()
    {
        await using var merged = await StartAsync(
            MapDocumented,
            AddFluentEndpointsAndOpenApi);
        await using var unmerged = await StartAsync(
            MapDocumented,
            services =>
            {
                services.AddFluentEndpoints();
                services.Remove(services.Single(descriptor =>
                    !descriptor.IsKeyedService
                    && descriptor.ImplementationType?.Name == "ValidationProblemTransformer"));
                services.AddOpenApi();
            });

        var schemas = Schemas(await DocumentAsync(merged));
        var expected = Schemas(await DocumentAsync(unmerged));

        Differences(schemas, expected).ShouldBeEmpty();
    }

    [Fact]
    public async Task Minimal_Api_Endpoints_Stay_As_AspNet_Documents_Them()
    {
        await using var app = await StartAsync(
            routes => routes
                .MapGet(
                    "/plain",
                    Results<Ok, BadRequest<ErrorBody>> (string name) => TypedResults.BadRequest(new ErrorBody(name)))
                .ProducesProblem(StatusCodes.Status400BadRequest),
            AddFluentEndpointsAndOpenApi);

        var bodies = BadRequestBodies(await DocumentAsync(app), "/plain");

        bodies.ShouldBe([OwnError, "application/problem+json ProblemDetails"], ignoreOrder: true);
    }

    [Fact]
    public async Task Error_Codes_Are_Not_Documented_When_Off()
    {
        await using var app = await StartAsync(
            MapDocumented,
            services =>
            {
                services.AddFluentEndpoints();
                services.Configure<FluentEndpointsOptions>(options => options.IncludeErrorCodes = false);
                services.AddOpenApi();
            });

        var document = await DocumentAsync(app);

        BadRequestBodies(document, "/documented/empty").ShouldBe(
            ["application/problem+json HttpValidationProblemDetails"]);
        BadRequestBodies(document, "/documented/problem").ShouldBe(
            ["application/problem+json anyOf HttpValidationProblemDetails, ProblemDetails"]);
    }

    [Fact]
    public async Task Error_Codes_Are_Documented_Only_On_The_Problem_Json_Body()
    {
        await using var app = await StartAsync(
            routes => routes
                .MapGroup(string.Empty)
                .WithMetadata(new ProducesResponseTypeMetadata(
                    StatusCodes.Status400BadRequest,
                    typeof(HttpValidationProblemDetails),
                    ["application/json"]))
                .MapFluentEndpoints(x => x.Documented),
            AddFluentEndpointsAndOpenApi);

        var bodies = BadRequestBodies(await DocumentAsync(app), "/documented/empty");

        bodies.ShouldBe(["application/json HttpValidationProblemDetails", ValidationProblem], ignoreOrder: true);
    }

    [Fact]
    public async Task Paths_Follow_Data_Sources_When_Plain_Endpoints_Interleave()
    {
        await using var app = await StartAsync(
            routes =>
            {
                routes.MapGet("/plain/first", () => "first");
                routes.MapFluentEndpoints(x => x.Mapping);
                routes.MapGet("/plain/second", () => "second");
            },
            AddFluentEndpointsAndOpenApi);

        var document = await DocumentAsync(app);

        var paths = document["paths"]!
            .AsObject()
            .Select(path => path.Key)
            .ToArray();

        paths[..2].ShouldBe(["/plain/first", "/plain/second"]);
        paths[2..].ShouldBe(["/mapping/item", "/mapping/ping", "/mapping/tagged"], ignoreOrder: true);
    }

    private static void MapDocumented(IEndpointRouteBuilder routes) => routes.MapFluentEndpoints(x => x.Documented);

    private static void AddFluentEndpointsAndOpenApi(IServiceCollection services)
    {
        services.AddFluentEndpoints();
        services.AddOpenApi();
    }

    private static Task<TestApp> StartAsync(Action<IEndpointRouteBuilder> map, Action<IServiceCollection> configure)
        => TestApp.StartAsync(map, builder => configure(builder.Services), web => web.MapOpenApi());

    private static async Task<JsonNode> DocumentAsync(TestApp app, string name = "v1")
        => JsonNode.Parse(
            await app.Client.GetStringAsync($"/openapi/{name}.json", TestContext.Current.CancellationToken))!;

    private static JsonObject Schemas(JsonNode document) => document["components"]!["schemas"]!.AsObject();

    private static IEnumerable<string> References(JsonNode? node)
        => node switch
        {
            JsonObject json => json.SelectMany(property => property.Key == "$ref"
                ? [property.Value!.GetValue<string>()]
                : References(property.Value)),
            JsonArray array => array.SelectMany(References),
            _ => [],
        };

    private static IEnumerable<string> Differences(JsonObject schemas, JsonObject expected)
        => schemas
            .Select(schema => schema.Key)
            .Union(expected.Select(schema => schema.Key))
            .Where(key => !JsonNode.DeepEquals(schemas[key], expected[key]));

    private static Dictionary<string, JsonNode> OperationsWithout400(JsonNode document)
    {
        Dictionary<string, JsonNode> operations = [];

        foreach (var (path, item) in document["paths"]!.AsObject())
        {
            foreach (var (method, operation) in item!.AsObject())
            {
                operation!["responses"]!
                    .AsObject()
                    .Remove("400");
                operations[$"{method} {path}"] = operation;
            }
        }

        return operations;
    }

    private static string[] BadRequestBodies(JsonNode document, string path, string method = "get")
        =>
        [
            .. document["paths"]![path]![method]!["responses"]!["400"]!["content"]!
                .AsObject()
                .Select(body => $"{body.Key} {Describe(document, body.Value!["schema"]!)}"),
        ];

    private static string Describe(JsonNode document, JsonNode schema)
        => schema["anyOf"] is JsonArray anyOf
            ? $"anyOf {Branches(document, anyOf)}"
            : schema["allOf"] is JsonArray allOf
                ? $"allOf {Branches(document, allOf)}"
                : Schemas(document)
                    .Where(component => schema["$ref"]?.GetValue<string>() == ComponentReference + component.Key
                        || JsonNode.DeepEquals(component.Value, schema))
                    .Select(component => component.Key)
                    .FirstOrDefault() ?? schema.ToJsonString();

    private static string Branches(JsonNode document, JsonArray branches)
        => string.Join(", ", branches.Select(branch => Describe(document, branch!)));
}
