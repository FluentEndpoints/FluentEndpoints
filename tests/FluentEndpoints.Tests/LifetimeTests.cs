using FluentEndpoints.Tests.Endpoints.Lifetime;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class LifetimeTests(EndpointApps apps)
{
    [Fact]
    public async Task Disposable_Endpoint_Is_Disposed_With_The_Request_Scope()
    {
        var before = Disposed.Disposals;
        var scope = apps.Generated.Services.CreateAsyncScope();
        var context = NewContext();
        context.RequestServices = scope.ServiceProvider;

        await apps.Generated.Endpoint(nameof(Disposed)).RequestDelegate!(context);
        await scope.DisposeAsync();

        Read(context).ShouldBe((200, "disposed"));
        Disposed.Disposals.ShouldBe(before + 1);
    }

    [Fact]
    public async Task Endpoint_With_Dependencies_Gets_Them_From_The_Request_Scope()
    {
        await using var scope = apps.Generated.Services.CreateAsyncScope();
        var context = NewContext();
        context.RequestServices = scope.ServiceProvider;

        await apps.Generated.Endpoint(nameof(Injected)).RequestDelegate!(context);

        Read(context).ShouldBe((200, "Production"));
    }

    private static DefaultHttpContext NewContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Response.Body = new MemoryStream();

        return context;
    }

    private static (int Status, string Body) Read(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;

        return (context.Response.StatusCode, new StreamReader(context.Response.Body).ReadToEnd());
    }
}
