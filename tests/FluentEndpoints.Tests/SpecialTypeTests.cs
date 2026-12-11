using System.Net;
using System.Security.Claims;
using FluentEndpoints.Tests.Endpoints.Special;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class SpecialTypeTests(EndpointApps apps)
{
    [Fact]
    public async Task Context_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/context"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("/special/context");
    }

    [Fact]
    public async Task Request_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/request"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("POST");
    }

    [Fact]
    public async Task Response_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/response"));
        var generated = await SeenAsync(apps.Generated);
        var rdf = await SeenAsync(apps.Rdf);

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("ok");
        rdf.ShouldBe("yes");
        generated.ShouldBe(rdf);
    }

    [Fact]
    public async Task Principal_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/principal"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("false");
    }

    [Fact]
    public async Task Authenticated_Principal_Binds_Like_Rdf()
    {
        await using var generated = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints(),
            UseAuthenticatedUser);
        await using var rdf = await TestApp.StartAsync(
            EndpointApps.MapRdf,
            builder => builder.Services.AddFluentEndpoints(),
            UseAuthenticatedUser);

        var exchange = new Exchange(
            await generated.SendAsync(new(HttpMethod.Post, "/special/principal")),
            await rdf.SendAsync(new(HttpMethod.Post, "/special/principal")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("true");
    }

    [Fact]
    public async Task Token_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/token"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("true");
    }

    [Fact]
    public async Task RawStream_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/stream")
        {
            Content = new StringContent("raw stream"),
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("raw stream");
    }

    [Fact]
    public async Task RawPipe_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/pipe")
        {
            Content = new StringContent("raw pipe"),
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("raw pipe");
    }

    [Fact]
    public async Task FromBodyStream_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/from-body-stream")
        {
            Content = new StringContent("attributed stream"),
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("attributed stream");
    }

    [Fact]
    public async Task FromBodyPipe_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/from-body-pipe")
        {
            Content = new StringContent("attributed pipe"),
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("attributed pipe");
    }

    [Fact]
    public async Task Mixed_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/special/mixed/7?name=x"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("7 POST x True");
    }

    [Fact]
    public void Only_Request_Values_Declare_A_Validation_Problem()
    {
        var context = MetadataShape.Of(apps.Generated.Endpoint(nameof(Context)));
        var rawStream = MetadataShape.Of(apps.Generated.Endpoint(nameof(RawStream)));
        var fromBodyPipe = MetadataShape.Of(apps.Generated.Endpoint(nameof(FromBodyPipe)));
        var mixed = MetadataShape.Of(apps.Generated.Endpoint(nameof(Mixed)));

        context.ShouldNotContain(MetadataShape.ValidationProblem);
        rawStream.ShouldNotContain(MetadataShape.ValidationProblem);
        fromBodyPipe.ShouldNotContain(MetadataShape.ValidationProblem);
        mixed.ShouldContain(MetadataShape.ValidationProblem);
    }

    [Theory]
    [InlineData(nameof(Context))]
    [InlineData(nameof(Request))]
    [InlineData(nameof(Response))]
    [InlineData(nameof(Principal))]
    [InlineData(nameof(Token))]
    [InlineData(nameof(RawStream))]
    [InlineData(nameof(RawPipe))]
    [InlineData(nameof(FromBodyStream))]
    [InlineData(nameof(FromBodyPipe))]
    [InlineData(nameof(Mixed))]
    [InlineData(nameof(ObliviousSpecials))]
    public void Special_Type_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    private static async Task<string> SeenAsync(TestApp app)
    {
        using var response = await app.Client.PostAsync(
            "/special/response",
            null,
            TestContext.Current.CancellationToken);

        return response.Headers.GetValues("X-Seen").Single();
    }

    private static void UseAuthenticatedUser(WebApplication app)
        => app.Use((context, next) =>
        {
            context.User = new(new ClaimsIdentity("test"));
            return next(context);
        });
}
