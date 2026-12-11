using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class FactoryMethod : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/factory-method")
            .AddEndpointFilterFactory((factory, next) =>
            {
                var method = factory.MethodInfo.Name;

                return async context =>
                {
                    context.HttpContext.Response.Headers["X-Method"] = method;

                    return await next(context);
                };
            });

    public string Handle() => "factory";
}
