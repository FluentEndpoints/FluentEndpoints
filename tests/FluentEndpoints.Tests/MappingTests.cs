using System.Net;
using System.Reflection;
using FluentEndpoints.Tests.Endpoints.Lifetime;
using FluentEndpoints.Tests.Endpoints.Mapping;
using FluentEndpoints.Tests.Endpoints.Shapes;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class MappingTests(EndpointApps apps)
{
    [Fact]
    public async Task Ping_Answers_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/mapping/ping"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "pong"));
    }

    [Theory]
    [InlineData("DELETE", "deleted")]
    [InlineData("PATCH", "patched")]
    public async Task Delete_And_Patch_Endpoints_Answer_Like_Rdf(string method, string body)
    {
        var exchange = await apps.SendAsync(() => new(new(method), "/mapping/item"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", body));
    }

    [Theory]
    [InlineData(nameof(DeleteItem), "DELETE")]
    [InlineData(nameof(PatchItem), "PATCH")]
    public void Delete_And_Patch_Endpoints_Carry_Their_Http_Method(string endpoint, string method)
    {
        var generated = apps.Generated.Endpoint(endpoint).Metadata.GetMetadata<IHttpMethodMetadata>();
        var rdf = apps.Rdf.Endpoint(endpoint).Metadata.GetMetadata<IHttpMethodMetadata>();

        generated.ShouldNotBeNull().HttpMethods.ShouldBe([method]);
        rdf.ShouldNotBeNull().HttpMethods.ShouldBe([method]);
    }

    [Fact]
    public async Task Record_Endpoint_Serves_Requests()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapGroup("/shapes").MapFluentEndpoints(x => x.Shapes),
            builder => builder.Services.AddFluentEndpoints());

        var reply = await app.SendAsync(new(HttpMethod.Get, "/shapes/record"));

        reply.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "record"));
    }

    [Fact]
    public async Task Explicit_Map_And_Base_Overload_Serve_Requests()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapGroup("/shapes").MapFluentEndpoints(x => x.Shapes),
            builder => builder.Services.AddFluentEndpoints());

        var explicitMap = await app.SendAsync(new(HttpMethod.Get, "/shapes/explicit"));
        var baseOverload = await app.SendAsync(new(HttpMethod.Get, "/shapes/base-overload"));

        explicitMap.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "explicit"));
        baseOverload.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "derived"));
    }

    [Fact]
    public async Task Empty_Pattern_Maps_The_Group_Root()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapGroup("/shapes").MapFluentEndpoints(x => x.Shapes),
            builder => builder.Services.AddFluentEndpoints());

        var reply = await app.SendAsync(new(HttpMethod.Get, "/shapes"));

        reply.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "root"));
    }

    [Fact]
    public async Task Empty_Pattern_Maps_The_App_Root()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Shapes),
            builder => builder.Services.AddFluentEndpoints());

        var reply = await app.SendAsync(new(HttpMethod.Get, "/"));

        reply.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "root"));
    }

    [Fact]
    public void Endpoint_Metadata_Carries_The_Handle_Method()
    {
        var method = apps.Generated.Endpoint("Ping").Metadata.GetMetadata<MethodInfo>();

        method.ShouldBe(typeof(Ping).GetMethod(nameof(Ping.Handle)));
    }

    [Fact]
    public void Attributes_On_Handle_Become_Metadata()
    {
        var tags = apps.Generated.Endpoint("Tagged").Metadata.GetMetadata<ITagsMetadata>();

        tags.ShouldNotBeNull().Tags.ShouldBe(["tagged"]);
    }

    [Fact]
    public async Task Conventions_On_MapFluentEndpoints_Apply_To_Every_Endpoint()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Values).WithTags("all"),
            builder => builder.Services.AddFluentEndpoints());

        app.Endpoints.ShouldNotBeEmpty();
        app.Endpoints.ShouldAllBe(
            endpoint => endpoint.Metadata.GetOrderedMetadata<ITagsMetadata>().Any(tags => tags.Tags.Contains("all")));
    }

    [Fact]
    public async Task Same_Endpoints_Under_Two_Groups_Get_Numbered_Names()
    {
        await using var app = await TestApp.StartAsync(
            routes =>
            {
                routes.MapFluentEndpoints(x => x.Values);
                routes.MapGroup("/v2").MapFluentEndpoints(x => x.Values);
            },
            builder => builder.Services.AddFluentEndpoints());

        var root = app.Endpoints.Where(endpoint => !endpoint.RoutePattern.RawText!.StartsWith("/v2/")).ToArray();
        var v2 = app.Endpoints.Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/v2/")).ToArray();
        var rootReply = await app.SendAsync(new(HttpMethod.Get, "/values/route/5"));
        var v2Reply = await app.SendAsync(new(HttpMethod.Get, "/v2/values/route/5"));

        root.ShouldNotBeEmpty();
        v2
            .Select(Name)
            .Order()
            .ShouldBe(root.Select(endpoint => Name(endpoint) + "2").Order());
        rootReply.Status.ShouldBe(HttpStatusCode.OK);
        v2Reply.Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Several_Routes_In_One_Map_Get_Numbered_Names()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Naming.Multiple),
            builder => builder.Services.AddFluentEndpoints());

        var path = app.Services.GetRequiredService<LinkGenerator>().GetPathByName("TwoRoutes2", values: null);

        app.Endpoints
            .Select(Name)
            .Order()
            .ShouldBe(["TwoRoutes", "TwoRoutes2"]);
        path.ShouldBe("/two-routes/b");
    }

    [Fact]
    public async Task Separate_Apps_Keep_Plain_Names()
    {
        await using var first = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Values),
            builder => builder.Services.AddFluentEndpoints());
        await using var second = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Values),
            builder => builder.Services.AddFluentEndpoints());

        first.Endpoint("RouteValue").ShouldNotBeNull();
        second.Endpoint("RouteValue").ShouldNotBeNull();
        second.Endpoints
            .Select(Name)
            .Order()
            .ShouldBe(first.Endpoints.Select(Name).Order());
    }

    [Fact]
    public void Route_Patterns_Are_Unchanged_By_The_Group()
    {
        var generated = apps.Generated.Endpoints.Select(endpoint => endpoint.RoutePattern.RawText).Order();
        var rdf = apps.Rdf.Endpoints.Select(endpoint => endpoint.RoutePattern.RawText).Order();

        generated.ShouldBe(rdf);
    }

    [Fact]
    public async Task Mapping_Without_AddFluentEndpoints_Fails_At_Startup()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapFluentEndpoints(x => x.Values)));

        failure.Message.ShouldBe(
            "Unable to find the services for the endpoints of 'FluentEndpoints.Tests'. Call AddFluentEndpoints() "
            + "from 'FluentEndpoints.Tests' while configuring services, before mapping its endpoints.");
    }

    [Fact]
    public async Task Skipped_Endpoint_Fails_At_Startup()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.Skipped),
            builder => builder.Services.AddFluentEndpoints()));

        failure.Message.ShouldBe(
            "Endpoint 'FluentEndpoints.Tests.Endpoints.Faulty.Skipped.Count' was not generated because it breaks a "
            + "FluentEndpoints rule. Build with analyzers enabled to see the FE error.");
    }

    [Fact]
    public void AddFluentEndpoints_Twice_Adds_Nothing()
    {
        var services = new ServiceCollection();
        services.AddFluentEndpoints();
        ServiceDescriptor[] first = [.. services];

        services.AddFluentEndpoints();

        services.ShouldBe(first);
    }

    [Fact]
    public void Endpoint_Registered_By_The_App_Is_Kept()
    {
        var services = new ServiceCollection().AddSingleton<Injected>();

        services.AddFluentEndpoints();

        services
            .Where(descriptor => descriptor.ServiceType == typeof(Injected))
            .ShouldHaveSingleItem()
            .Lifetime
            .ShouldBe(ServiceLifetime.Singleton);
    }

    [Fact]
    public async Task Same_Named_Nested_Nodes_Map_Only_Their_Own_Endpoints()
    {
        await using var app = await TestApp.StartAsync(
            routes =>
            {
                routes.MapGroup("/a").MapFluentEndpoints(x => x.Selecting.Users.Public);
                routes.MapGroup("/b").MapFluentEndpoints(x => x.Selecting.Orders.Public);
            },
            builder => builder.Services.AddFluentEndpoints());

        var patterns = app.Endpoints.Select(endpoint => endpoint.RoutePattern.RawText);

        patterns.ShouldBe(["/a/selecting/users/public", "/b/selecting/orders/public"], ignoreOrder: true);
    }

    [Fact]
    public async Task Except_Skips_A_Nested_Node()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Selecting.Except(selecting => selecting.Users)),
            builder => builder.Services.AddFluentEndpoints());

        var patterns = app.Endpoints.Select(endpoint => endpoint.RoutePattern.RawText);

        patterns.ShouldBe(["/selecting/orders/public"]);
    }

    [Fact]
    public void HandleFlags_Ignore_A_Handle_Of_The_Base_Class()
    {
        var handle = typeof(BaseOverload).GetMethod(nameof(BaseOverload.Handle), Generated.EndpointBuilder.HandleFlags);

        handle.ShouldNotBeNull();
        handle.DeclaringType.ShouldBe(typeof(BaseOverload));
        handle.GetParameters().ShouldBeEmpty();
    }

    private static string Name(RouteEndpoint endpoint)
        => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName;
}
