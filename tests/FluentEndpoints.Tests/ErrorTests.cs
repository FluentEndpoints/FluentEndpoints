using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentEndpoints.Tests.Endpoints.Mapping;
using FluentEndpoints.Tests.Endpoints.Values;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ErrorTests(EndpointApps apps)
{
    [Fact]
    public async Task Unparsable_Value_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value 'abc' is not valid for 'page'."] });
    }

    [Fact]
    public async Task Missing_Required_Value_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/query"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]> { ["name"] = ["'name' is required."] });
    }

    [Fact]
    public async Task Errors_Use_The_Request_Name()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/named/x"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["q"] = ["'q' is required."],
            ["X-Tenant"] = ["'X-Tenant' is required."],
        });
    }

    [Fact]
    public async Task Unparsable_Array_Item_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/values/arrays?ids=1&ids=x"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["ids"] = ["The value 'x' is not valid for 'ids'."] });
    }

    [Fact]
    public async Task Only_The_First_Unparsable_Array_Item_Is_Reported()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/values/arrays?ids=a&ids=b"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["ids"] = ["The value 'a' is not valid for 'ids'."] });
    }

    [Fact]
    public async Task Empty_Item_Of_A_Required_Element_Array_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/arrays?ids=1&ids=&tags=x"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["ids"] = ["The value '' is not valid for 'ids'."] });
    }

    [Fact]
    public async Task Unparsable_Items_And_Missing_String_Values_Are_Reported_Together()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/arrays?ids=1&ids=x"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["ids"] = ["The value 'x' is not valid for 'ids'."],
            ["tags"] = ["'tags' is required."],
        });
    }

    [Fact]
    public async Task Unparsable_Header_Array_Item_Is_Keyed_By_The_Header_Name()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/header-arrays")
        {
            Headers = { { "X-Ids", "1, x" }, { "X-Tags", "t" } },
        });

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["X-Ids"] = ["The value 'x' is not valid for 'X-Ids'."] });
    }

    [Fact]
    public async Task Errors_Go_Through_The_Problem_Details_Service_When_Registered()
    {
        await using var app = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails =
                    context => context.ProblemDetails.Extensions["custom"] = true);
            });

        var reply = await app.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        using var body = JsonDocument.Parse(reply.Body);
        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.ContentType.ShouldBe("application/problem+json");
        body.RootElement
            .GetProperty("custom")
            .GetBoolean()
            .ShouldBeTrue();
        reply.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value is not valid for 'page'."] });
    }

    [Fact]
    public async Task Binding_Error_Details_Are_Hidden_By_Default_Outside_Development()
    {
        await using var production = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints());
        await using var development = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints(),
            environment: "Development");

        var hidden = await production.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));
        var shown = await development.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        hidden.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value is not valid for 'page'."] });
        shown.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value 'abc' is not valid for 'page'."] });
    }

    [Fact]
    public async Task An_Explicit_Details_Choice_Wins_In_Any_Registration_Order()
    {
        await using var before = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services
                .Configure<FluentEndpointsOptions>(options => options.IncludeBindingErrorDetails = true)
                .AddFluentEndpoints());
        await using var after = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure<FluentEndpointsOptions>(
                    options => options.IncludeBindingErrorDetails = false);
            },
            environment: "Development");

        var shown = await before.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));
        var hidden = await after.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        shown.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value 'abc' is not valid for 'page'."] });
        hidden.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value is not valid for 'page'."] });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Binding_Error_Details_Can_Be_Hidden(bool problemDetails)
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Body),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure<FluentEndpointsOptions>(
                    options => options.IncludeBindingErrorDetails = false);

                if (problemDetails)
                {
                    builder.Services.AddProblemDetails();
                }
            });

        var value = await app.SendAsync(Requests.Json(
            HttpMethod.Put,
            "/body/items/abc",
            """{"name":"a","quantity":"x"}"""));
        var syntax = await app.SendAsync(Requests.Json(HttpMethod.Post, "/body/items", "{"));
        var missing = await app.SendAsync(new(HttpMethod.Post, "/body/items"));

        value.Status.ShouldBe(HttpStatusCode.BadRequest);
        value.HasTraceId().ShouldBe(problemDetails);
        value.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["id"] = ["The value is not valid for 'id'."],
            ["quantity"] = ["The request body is not valid."],
        });
        syntax.Status.ShouldBe(HttpStatusCode.BadRequest);
        syntax.Errors().ShouldBe(
            new Dictionary<string, string[]> { [""] = ["The request body is not valid."] });
        missing.Status.ShouldBe(HttpStatusCode.BadRequest);
        missing.Errors().ShouldBe(
            new Dictionary<string, string[]> { [""] = ["A request body is required."] });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hidden_Details_Keep_The_Json_Path_Out_Of_The_Message(bool problemDetails)
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Body),
            builder =>
            {
                builder.Services
                    .ConfigureHttpJsonOptions(options =>
                        options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)
                    .AddFluentEndpoints();
                builder.Services.Configure<FluentEndpointsOptions>(
                    options => options.IncludeBindingErrorDetails = false);

                if (problemDetails)
                {
                    builder.Services.AddProblemDetails();
                }
            });

        var dictionaryKey = await app.SendAsync(Requests.Json(
            HttpMethod.Post,
            "/body/stock",
            """{"counts":{"<img src=x>":"x"},"items":[]}"""));
        var unmappedMember = await app.SendAsync(Requests.Json(
            HttpMethod.Post,
            "/body/stock",
            """{"counts":{},"items":[],"<img src=x>":1}"""));
        var nestedMember = await app.SendAsync(Requests.Json(
            HttpMethod.Post,
            "/body/stock",
            """{"counts":{},"items":[{"name":"a","quantity":"x"}]}"""));

        dictionaryKey.Status.ShouldBe(HttpStatusCode.BadRequest);
        dictionaryKey.HasTraceId().ShouldBe(problemDetails);
        dictionaryKey.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["counts['<img src=x>']"] = ["The request body is not valid."] });
        unmappedMember.Status.ShouldBe(HttpStatusCode.BadRequest);
        unmappedMember.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["['<img src=x>']"] = ["The request body is not valid."] });
        nestedMember.Status.ShouldBe(HttpStatusCode.BadRequest);
        nestedMember.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["items[0].quantity"] = ["The request body is not valid."] });
    }

    [Fact]
    public async Task Bad_Requests_Do_Not_Throw_In_Development()
    {
        await using var app = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints(),
            environment: "Development");

        var reply = await app.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.ContentType.ShouldBe("application/problem+json");
        reply.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["page"] = ["The value 'abc' is not valid for 'page'."] });
    }

    [Fact]
    public async Task Bad_Requests_Do_Not_Throw_When_ThrowOnBadRequest_Is_On_Where_Rdf_Throws()
    {
        Action<WebApplicationBuilder> throwOnBadRequest = builder =>
        {
            builder.Services.AddFluentEndpoints();
            builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        };
        await using var generated = await TestApp.StartAsync(EndpointApps.MapGenerated, throwOnBadRequest);
        await using var rdf = await TestApp.StartAsync(EndpointApps.MapRdf, throwOnBadRequest);

        var value = await generated.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));
        var body = await generated.SendAsync(Requests.Json(HttpMethod.Post, "/body/items", "{"));

        value.Status.ShouldBe(HttpStatusCode.BadRequest);
        value.ContentType.ShouldBe("application/problem+json");
        body.Status.ShouldBe(HttpStatusCode.BadRequest);
        body.ContentType.ShouldBe("application/problem+json");
        await Should.ThrowAsync<BadHttpRequestException>(
            () => rdf.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc")));
        await Should.ThrowAsync<BadHttpRequestException>(
            () => rdf.SendAsync(Requests.Json(HttpMethod.Post, "/body/items", "{")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Both_Writers_Apply_The_Dictionary_Key_Policy(bool problemDetails)
    {
        await using var app = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder =>
            {
                builder.Services
                    .ConfigureHttpJsonOptions(options =>
                        options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseUpper)
                    .AddFluentEndpoints();

                if (problemDetails)
                {
                    builder.Services.AddProblemDetails();
                }
            });

        var reply = await app.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.Errors().ShouldBe(new Dictionary<string, string[]> { ["PAGE"] = ["The value is not valid for 'page'."] });
        reply.ErrorCodes().ShouldBe("""{"PAGE":["Invalid"]}""");
    }

    [Fact]
    public void Endpoints_With_Request_Values_Declare_A_Validation_Problem()
    {
        var query = MetadataShape.Of(apps.Generated.Endpoint(nameof(QueryValues)));
        var arrays = MetadataShape.Of(apps.Generated.Endpoint(nameof(OptionalArrays)));
        var ping = MetadataShape.Of(apps.Generated.Endpoint(nameof(Ping)));

        query.ShouldContain(MetadataShape.ValidationProblem);
        arrays.ShouldContain(MetadataShape.ValidationProblem);
        ping.ShouldNotContain(MetadataShape.ValidationProblem);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Binding_Errors_Carry_Codes(bool problemDetails)
    {
        await using var app = await StartAsync(problemDetails, _ => { }, "Development");

        var missing = await app.SendAsync(new(HttpMethod.Get, "/values/query"));
        var values = await app.SendAsync(new(HttpMethod.Get, "/values/arrays?ids=1&ids=x"));
        var bound = await app.SendAsync(new(HttpMethod.Get, "/custom/paged"));
        var json = await app.SendAsync(Requests.Json(
            HttpMethod.Put,
            "/body/items/abc",
            """{"name":"a","quantity":"x"}"""));
        var syntax = await app.SendAsync(Requests.Json(HttpMethod.Post, "/body/items", "{"));
        var body = await app.SendAsync(new(HttpMethod.Post, "/body/items"));

        missing.ErrorCodes().ShouldBe("""{"name":["Required"]}""");
        values.ErrorCodes().ShouldBe("""{"ids":["Invalid"],"tags":["Required"]}""");
        bound.ErrorCodes().ShouldBe("""{"paging":["Required"]}""");
        json.ErrorCodes().ShouldBe("""{"id":["Invalid"],"quantity":["Json"]}""");
        syntax.ErrorCodes().ShouldBe("""{"":["Json"]}""");
        body.ErrorCodes().ShouldBe("""{"":["Required"]}""");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Codes_Survive_Hidden_Details(bool problemDetails)
    {
        await using var app = await StartAsync(problemDetails, options => options.IncludeBindingErrorDetails = false);

        var values = await app.SendAsync(new(HttpMethod.Get, "/values/arrays?ids=1&ids=x"));
        var json = await app.SendAsync(Requests.Json(
            HttpMethod.Put,
            "/body/items/abc",
            """{"name":"a","quantity":"x"}"""));
        var syntax = await app.SendAsync(Requests.Json(HttpMethod.Post, "/body/items", "{"));

        values.Errors()["ids"].ShouldBe(["The value is not valid for 'ids'."]);
        values.ErrorCodes().ShouldBe("""{"ids":["Invalid"],"tags":["Required"]}""");
        json.ErrorCodes().ShouldBe("""{"id":["Invalid"],"quantity":["Json"]}""");
        syntax.ErrorCodes().ShouldBe("""{"":["Json"]}""");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Codes_Are_Absent_When_Off(bool problemDetails)
    {
        await using var app = await StartAsync(problemDetails, options => options.IncludeErrorCodes = false);

        var reply = await app.SendAsync(new(HttpMethod.Get, "/values/arrays?ids=1&ids=x"));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.HasTraceId().ShouldBe(problemDetails);
        reply.Errors().Keys.ShouldBe(["ids", "tags"]);
        reply.ErrorCodes().ShouldBeNull();
    }

    [Fact]
    public async Task Codes_Are_Written_Through_The_Problem_Details_Service_With_A_Source_Generated_Resolver()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Values),
            builder =>
            {
                builder.Services
                    .ConfigureHttpJsonOptions(options =>
                        options.SerializerOptions.TypeInfoResolver = AppJsonContext.Default)
                    .AddFluentEndpoints();
                builder.Services.AddProblemDetails();
            });

        var reply = await app.SendAsync(new(HttpMethod.Get, "/values/query?name=a&page=abc"));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.HasTraceId().ShouldBeTrue();
        reply.ErrorCodes().ShouldBe("""{"page":["Invalid"]}""");
    }

    [Fact]
    public void The_Appended_Problem_Contract_Describes_The_Error_Codes()
    {
        var collection = new ServiceCollection().AddOptions();
        collection.AddFluentEndpoints();
        using var services = collection.BuildServiceProvider();

        var options = services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        options.TypeInfoResolverChain[^1]
            .GetTypeInfo(typeof(Dictionary<string, string?[]>), options)
            .ShouldNotBeNull();
    }

    private static Task<TestApp> StartAsync(
        bool problemDetails,
        Action<FluentEndpointsOptions> configure,
        string environment = "Production")
        => TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure(configure);

                if (problemDetails)
                {
                    builder.Services.AddProblemDetails();
                }
            },
            environment: environment);
}
