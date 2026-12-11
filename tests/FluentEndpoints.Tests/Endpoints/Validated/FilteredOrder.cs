using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class FilteredOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/validated/filtered")
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers["X-Filter"] = "ran";

                return await next(context);
            });

    public string Handle(Order order) => order.Name;
}
