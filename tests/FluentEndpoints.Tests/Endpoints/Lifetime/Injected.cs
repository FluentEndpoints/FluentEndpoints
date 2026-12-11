using Microsoft.Extensions.Hosting;

namespace FluentEndpoints.Tests.Endpoints.Lifetime;

sealed class Injected(IHostEnvironment environment) : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/lifetime/injected");

    public string Handle() => environment.EnvironmentName;
}
