using System.Net;
using FluentEndpoints.Tests.Endpoints.Responses;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ResponseTests(EndpointApps apps)
{
    [Fact]
    public async Task Text_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/text"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Void_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/nothing"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Task_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/nothing-async"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ValueTask_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/nothing-value"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task IResult_Is_Executed_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/result"));

        exchange.ShouldMatch(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Results_Union_Is_Executed_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/typed-result"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Null_IResult_Fails_Like_Rdf()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Generated.SendAsync(new(HttpMethod.Get, "/responses/null-result")));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, "/responses/null-result")));

        generated.Message.ShouldBe(rdf.Message);
    }

    [Theory]
    [InlineData("/responses/null-dto-task")]
    [InlineData("/responses/null-result-task")]
    public async Task Null_Task_Fails_Like_Rdf(string uri)
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Generated.SendAsync(new(HttpMethod.Get, uri)));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, uri)));

        generated.Message.ShouldBe(rdf.Message);
    }

    [Fact]
    public async Task Null_Task_Without_A_Result_Fails_With_Rdfs_Message()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(
            () => apps.Generated.SendAsync(new(HttpMethod.Get, "/responses/null-task")));

        generated.Message.ShouldBe("The Task returned by the Delegate must not be null.");
        await Should.ThrowAsync<NullReferenceException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, "/responses/null-task")));
    }

    [Fact]
    public async Task Dto_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/dto"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ContentType.ShouldBe("application/json; charset=utf-8");
        exchange.Rdf.Body.ShouldBe("""{"name":"dto","quantity":1}""");
    }

    [Fact]
    public async Task DtoAsync_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/dto-async"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""{"name":"async","quantity":2}""");
    }

    [Fact]
    public async Task DtoValue_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/dto-value"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""{"name":"value","quantity":3}""");
    }

    [Fact]
    public async Task NullDto_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/null-dto"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ContentType.ShouldBe("application/json; charset=utf-8");
        exchange.Rdf.Body.ShouldBe("null");
    }

    [Fact]
    public async Task Shape_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/shape"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""{"$type":"circle","radius":2}""");
    }

    [Fact]
    public async Task Animal_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/animal"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldContain("breed");
    }

    [Fact]
    public async Task Stream_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/stream"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""[{"name":"first","quantity":1},{"name":"second","quantity":2}]""");
    }

    [Fact]
    public async Task Boxed_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/boxed"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "boxed"));
    }

    [Fact]
    public async Task BoxedDto_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/boxed-dto"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ContentType.ShouldBe("application/json; charset=utf-8");
        exchange.Rdf.Body.ShouldBe("""{"name":"boxed","quantity":4}""");
    }

    [Fact]
    public async Task Dynamic_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/dynamic"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""{"name":"dynamic"}""");
    }

    [Fact]
    public void Dynamic_Results_Are_Bound_Without_The_Runtime_Binder()
    {
        var references = typeof(Dynamic).Assembly.GetReferencedAssemblies();

        references.ShouldNotContain(reference => reference.Name == "Microsoft.CSharp");
    }

    [Fact]
    public async Task BoxedResult_Is_Executed_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/boxed-result"));

        exchange.ShouldMatch(HttpStatusCode.Created);
    }

    [Fact]
    public async Task TextAsync_Is_Written_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/responses/text-async"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "text"));
    }

    [Fact]
    public async Task Configured_Json_Options_Apply_Like_Rdf()
    {
        await using var generated = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            UsePascalCaseJson);
        await using var rdf = await TestApp.StartAsync(
            EndpointApps.MapRdf,
            UsePascalCaseJson);

        var exchange = new Exchange(
            await generated.SendAsync(new(HttpMethod.Get, "/responses/dto")),
            await rdf.SendAsync(new(HttpMethod.Get, "/responses/dto")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("""{"Name":"dto","Quantity":1}""");
    }

    [Theory]
    [InlineData(nameof(Text))]
    [InlineData(nameof(Nothing))]
    [InlineData(nameof(NothingAsync))]
    [InlineData(nameof(NothingValue))]
    [InlineData(nameof(Result))]
    [InlineData(nameof(TypedResult))]
    [InlineData(nameof(Dto))]
    [InlineData(nameof(DtoAsync))]
    [InlineData(nameof(DtoValue))]
    [InlineData(nameof(NullDto))]
    [InlineData(nameof(Shape))]
    [InlineData(nameof(Animal))]
    [InlineData(nameof(Endpoints.Responses.Stream))]
    [InlineData(nameof(Boxed))]
    [InlineData(nameof(BoxedDto))]
    [InlineData(nameof(BoxedResult))]
    [InlineData(nameof(Dynamic))]
    [InlineData(nameof(TextAsync))]
    public void Response_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    private static void UsePascalCaseJson(WebApplicationBuilder builder)
    {
        builder.Services.AddFluentEndpoints();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);
    }
}
