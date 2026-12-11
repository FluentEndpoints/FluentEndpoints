using System.Reflection;
using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Beacon : IBindableFromHttpContext<Beacon>
{
    public static ValueTask<Beacon?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        context.Response.ContentType = "text/x-bound";

        return ValueTask.FromResult<Beacon?>(new());
    }
}

sealed class Beaconed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/custom/beaconed");

    public string Handle(Item item, Beacon beacon)
        => item.Name;
}
