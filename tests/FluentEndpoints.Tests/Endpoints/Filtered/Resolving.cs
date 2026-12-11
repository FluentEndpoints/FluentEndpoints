using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Resolving : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/resolving")
            .AddEndpointFilterFactory((factory, next) =>
            {
                var environment = factory.ApplicationServices.GetRequiredService<IHostEnvironment>();

                return async context => $"{environment.EnvironmentName}:{await next(context)}";
            });

    public string Handle() => "handle";
}
