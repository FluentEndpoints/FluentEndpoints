using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Tests.Harness;

public class EndpointApps : IAsyncLifetime
{
    public TestApp Generated { get; private set; } = null!;

    public TestApp Rdf { get; private set; } = null!;

    public static void MapGenerated(IEndpointRouteBuilder routes)
        => routes.MapFluentEndpoints(
            x => x.Except(e => e.Faulty, e => e.Naming, e => e.Shapes, e => e.GeneratedOnly, e => e.Prefixed));

    public static void MapRdf(IEndpointRouteBuilder routes)
        => routes.MapWithRdf(
            typeof(EndpointApps).Assembly,
            type => type.Namespace?.Contains(".Endpoints.Faulty", StringComparison.Ordinal) != true
                && type.Namespace?.Contains(".Endpoints.Naming", StringComparison.Ordinal) != true
                && type.Namespace?.Contains(".Endpoints.Shapes", StringComparison.Ordinal) != true
                && type.Namespace?.Contains(".Endpoints.GeneratedOnly", StringComparison.Ordinal) != true
                && type.Namespace?.Contains(".Endpoints.Prefixed", StringComparison.Ordinal) != true);

    public async ValueTask InitializeAsync()
    {
        Generated = await TestApp.StartAsync(
            routes => MapGenerated(Wrap(routes)),
            ConfigureServices,
            ConfigurePipeline);
        Rdf = await TestApp.StartAsync(
            routes => MapRdf(Wrap(routes)),
            ConfigureServices,
            ConfigurePipeline);
    }

    public async ValueTask DisposeAsync()
    {
        await Generated.DisposeAsync();
        await Rdf.DisposeAsync();
    }

    public async Task<Exchange> SendAsync(Func<HttpRequestMessage> request)
        => new(await Generated.SendAsync(request()), await Rdf.SendAsync(request()));

    protected virtual IEndpointRouteBuilder Wrap(IEndpointRouteBuilder routes) => routes;

    private static void ConfigureServices(WebApplicationBuilder builder)
    {
        builder.Services.AddFluentEndpoints();
        builder.Services.Configure<FluentEndpointsOptions>(options => options.IncludeBindingErrorDetails = true);
        builder.Services
            .AddOpenApi()
            .AddAntiforgery()
            .AddDataProtection()
            .UseEphemeralDataProtectionProvider();
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        app.UseAntiforgery();
        app.MapOpenApi();
    }
}
