using System.Net;
using System.Reflection;
using FluentEndpoints.Generated;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class NamingTests
{
    [Fact]
    public async Task Endpoints_Sharing_A_Class_Name_Serve_Requests()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Naming),
            builder => builder.Services.AddFluentEndpoints());

        var users = await app.SendAsync(new(HttpMethod.Get, "/naming/users"));
        var orders = await app.SendAsync(new(HttpMethod.Get, "/naming/orders"));

        users.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "users"));
        orders.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "orders"));
        app.Endpoint("Naming.Users.Get").RoutePattern.RawText.ShouldBe("/naming/users");
        app.Endpoint("Naming.Orders.Get").RoutePattern.RawText.ShouldBe("/naming/orders");
    }

    [Fact]
    public async Task WithName_In_Map_Wins()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Naming),
            builder => builder.Services.AddFluentEndpoints());

        var reply = await app.SendAsync(new(HttpMethod.Get, "/naming/renamed"));

        reply.ShouldBe(new(HttpStatusCode.OK, "text/plain; charset=utf-8", "renamed"));
        app.Endpoint("Custom").RoutePattern.RawText.ShouldBe("/naming/renamed");
    }

    [Fact]
    public async Task Names_Do_Not_Depend_On_The_Mapped_Subtree()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Naming.Users),
            builder => builder.Services.AddFluentEndpoints());

        var endpoint = app.Endpoint("Naming.Users.Get");

        endpoint.RoutePattern.RawText.ShouldBe("/naming/users");
    }

    [Fact]
    public async Task Same_Name_From_Another_Type_Falls_Back_To_The_Full_Name()
    {
        await using var app = await TestApp.StartAsync(
            routes =>
            {
                Map<Endpoints.Naming.Users.Get>(routes);
                Map<Endpoints.Naming.Orders.Get>(routes);
                Map<Endpoints.Naming.Orders.Get>(routes);
            },
            builder => builder.Services.AddFluentEndpoints());

        var names = app.Endpoints.Select(
            endpoint => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName);

        names.ShouldBe(
            [
                "Get",
                "FluentEndpoints.Tests.Endpoints.Naming.Orders.Get",
                "FluentEndpoints.Tests.Endpoints.Naming.Orders.Get2",
            ]);
    }

    private static void Map<T>(IEndpointRouteBuilder routes)
        where T : IEndpoint
    {
        var handle = typeof(T).GetMethod("Handle")!;
        Func<Delegate, RequestDelegateFactoryOptions, RequestDelegateMetadataResult?, RequestDelegateResult> create =
            (_, options, metadata) => RequestDelegateFactory.Create(
                handle,
                context => context.RequestServices.GetRequiredService(typeof(T)),
                options,
                metadata);

        EndpointBuilder.Map<T>(routes, "Get", handle, RequestDelegateFactory.InferMetadata, create);
    }
}
