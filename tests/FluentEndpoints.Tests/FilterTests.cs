using System.Net;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class FilterTests(EndpointApps apps, FilteredApps filtered) : IClassFixture<FilteredApps>
{
    [Fact]
    public async Task Rewritten_Argument_Reaches_Handle_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/rewritten?name=original"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("filtered");
    }

    [Fact]
    public async Task Cleared_Argument_Of_A_Required_Nullable_Value_Reaches_Handle_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/cleared?number=5"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("cleared");
    }

    [Fact]
    public async Task Short_Circuit_Result_Is_Executed_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/short-circuit"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "application/json; charset=utf-8", "\"short\""));
    }

    [Fact]
    public async Task Short_Text_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/short-text"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "text"));
    }

    [Fact]
    public async Task Short_Object_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/short-object"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(
            HttpStatusCode.OK,
            "application/json; charset=utf-8",
            """{"name":"short","quantity":1}"""));
    }

    [Fact]
    public async Task Short_Null_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/short-null"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "application/json; charset=utf-8", "null"));
    }

    [Fact]
    public async Task A_Filter_That_Answers_On_Its_Own_Never_Constructs_The_Endpoint()
    {
        var reply = await apps.Generated.SendAsync(new(HttpMethod.Get, "/filtered/unconstructed"));

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("filtered");
        await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, "/filtered/unconstructed")));
    }

    [Fact]
    public async Task Factory_Method_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/factory-method"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("factory");
    }

    [Fact]
    public async Task Filters_See_The_Handle_Method()
    {
        using var generated = await GetAsync(apps.Generated, "/filtered/factory-method");
        using var rdf = await GetAsync(apps.Rdf, "/filtered/factory-method");

        generated.Headers.GetValues("X-Method").ShouldBe(["Handle"]);
        rdf.Headers.GetValues("X-Method").ShouldBe(["Handle"]);
    }

    [Fact]
    public async Task Filter_Factories_Get_The_Application_Services_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/resolving"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("Production:handle");
    }

    [Fact]
    public async Task Arguments_Beyond_The_Typed_Contexts_Are_Rewritten_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/filtered/wide?a=1&b=two&c=true&d=1.5&e=5&f=6&g=2026-10-25&h=8&i=nine"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("9: 101 two True 1.5 5 6 2026-10-25 8 rewritten");
    }

    [Fact]
    public async Task Filters_Run_In_Registration_Order_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/chained"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("A(B(handle))");
    }

    [Fact]
    public async Task AsParameters_Group_Is_One_Argument_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/packed?top=3&desc=true"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1 PackedQuery { Top = 3, Desc = True } 3 True");
    }

    [Fact]
    public async Task Unchanged_Pipeline_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/unchanged"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("unchanged");
    }

    [Fact]
    public async Task A_Rejected_Request_Never_Constructs_The_Endpoint_Unlike_Rdf()
    {
        var generated = await apps.Generated.SendAsync(new(HttpMethod.Get, "/filtered/resolved-first"));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, "/filtered/resolved-first")));

        generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        rdf.Message.ShouldBe("The endpoint is resolved before binding.");
    }

    [Fact]
    public async Task A_Group_Filter_Runs_Like_Rdf()
    {
        var exchange = await filtered.SendAsync(() => new(HttpMethod.Get, "/mapping/ping"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Generated.Headers.ShouldContain("X-Group-Filter: ran");
    }

    [Fact]
    public async Task AspNet_Validation_Filter_Runs_Alongside()
    {
        await using var generated = await TestApp.StartAsync(EndpointApps.MapGenerated, AddValidation);
        await using var rdf = await TestApp.StartAsync(EndpointApps.MapRdf, AddValidation);

        var invalid = new Exchange(
            await generated.SendAsync(new(HttpMethod.Get, "/filtered/data-annotated?count=11")),
            await rdf.SendAsync(new(HttpMethod.Get, "/filtered/data-annotated?count=11")));
        var valid = new Exchange(
            await generated.SendAsync(new(HttpMethod.Get, "/filtered/data-annotated?count=5")),
            await rdf.SendAsync(new(HttpMethod.Get, "/filtered/data-annotated?count=5")));

        invalid.ShouldMatch(HttpStatusCode.BadRequest);
        invalid.Rdf.Errors().ShouldBe(
            new Dictionary<string, string[]> { ["count"] = ["The field count must be between 1 and 10."] });
        valid.ShouldMatch(HttpStatusCode.OK);
        valid.Rdf.Body.ShouldBe("5");
    }

    [Fact]
    public async Task Filters_Do_Not_Run_On_A_Binding_Error()
    {
        using var answered = await GetAsync(apps.Generated, "/filtered/rewritten?name=x");
        using var generated = await GetAsync(apps.Generated, "/filtered/rewritten");
        using var rdf = await GetAsync(apps.Rdf, "/filtered/rewritten");
        var reply = await apps.Generated.SendAsync(new(HttpMethod.Get, "/filtered/rewritten"));

        answered.Headers.GetValues("X-Filter").ShouldBe(["ran"]);
        rdf.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        rdf.Headers.GetValues("X-Filter").ShouldBe(["ran"]);
        generated.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        generated.Headers.Contains("X-Filter").ShouldBeFalse();
        reply.Errors().ShouldBe(new Dictionary<string, string[]> { ["name"] = ["'name' is required."] });
    }

    [Fact]
    public async Task Handle_Is_Skipped_When_A_Filter_Presets_An_Error_Status_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/filtered/preset-status"));

        exchange.ShouldMatch(HttpStatusCode.NotFound);
        exchange.Rdf.Body.ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("/responses/text", HttpStatusCode.OK)]
    [InlineData("/responses/nothing", HttpStatusCode.OK)]
    [InlineData("/responses/nothing-async", HttpStatusCode.OK)]
    [InlineData("/responses/nothing-value", HttpStatusCode.OK)]
    [InlineData("/responses/result", HttpStatusCode.Created)]
    [InlineData("/responses/typed-result", HttpStatusCode.OK)]
    [InlineData("/responses/dto", HttpStatusCode.OK)]
    [InlineData("/responses/dto-async", HttpStatusCode.OK)]
    [InlineData("/responses/dto-value", HttpStatusCode.OK)]
    [InlineData("/responses/null-dto", HttpStatusCode.OK)]
    [InlineData("/responses/shape", HttpStatusCode.OK)]
    [InlineData("/responses/animal", HttpStatusCode.OK)]
    [InlineData("/responses/stream", HttpStatusCode.OK)]
    [InlineData("/responses/boxed", HttpStatusCode.OK)]
    [InlineData("/responses/boxed-dto", HttpStatusCode.OK)]
    [InlineData("/responses/boxed-result", HttpStatusCode.Created)]
    [InlineData("/responses/dynamic", HttpStatusCode.OK)]
    [InlineData("/responses/text-async", HttpStatusCode.OK)]
    public async Task Responses_Pass_Through_A_Filter_Like_Rdf(string uri, HttpStatusCode status)
    {
        var exchange = await filtered.SendAsync(() => new(HttpMethod.Get, uri));

        exchange.ShouldMatch(status);
    }

    [Theory]
    [InlineData("GET", "/values/query?name=a&page=2&size=3")]
    [InlineData("GET", "/custom/paged?page=2")]
    [InlineData("GET", "/grouped/filter?top=3&desc=true")]
    [InlineData("GET", "/grouped/tags?tags=a&tags=b")]
    [InlineData("POST", "/special/mixed/7?name=x")]
    public async Task Values_Reach_Handle_Through_A_Filter_Like_Rdf(string method, string uri)
    {
        var exchange = await filtered.SendAsync(() => new(new(method), uri));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/responses/null-task", "The Task returned by the Delegate must not be null.")]
    [InlineData("/responses/null-dto-task", "The Task returned by the Delegate must not be null.")]
    [InlineData("/responses/null-result-task", "The IResult in Task<IResult> response must not be null.")]
    public async Task Null_Task_Fails_Through_A_Filter_With_Rdfs_Message(string uri, string message)
    {
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => filtered.Generated.SendAsync(new(HttpMethod.Get, uri)));

        exception.Message.ShouldBe(message);
    }

    [Fact]
    public async Task Body_Reaches_Handle_Through_A_Filter_Like_Rdf()
    {
        var exchange = await filtered.SendAsync(
            () => Requests.Json(HttpMethod.Post, "/body/items", """{"name":"n","quantity":2}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("n:2");
    }

    [Fact]
    public async Task Inferred_Body_Reaches_Handle_Through_A_Filter_Like_Rdf()
    {
        var exchange = await filtered.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/ids", "[1,2,3]"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1,2,3]");
    }

    [Fact]
    public async Task File_Reaches_Handle_Through_A_Filter_Like_Rdf()
    {
        var exchange = await filtered.SendAsync(() => Requests.Form("/files/optional", ("file", "a.txt", "abc")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a.txt:3");
    }

    private static Task<HttpResponseMessage> GetAsync(TestApp app, string uri)
        => app.Client.GetAsync(uri, TestContext.Current.CancellationToken);

    private static void AddValidation(WebApplicationBuilder builder)
    {
        builder.Services.AddFluentEndpoints();
#pragma warning disable FE0016 // shared with the generated app, to show that Microsoft's filter runs on its endpoints
        builder.Services.AddValidation();
#pragma warning restore FE0016
    }
}
