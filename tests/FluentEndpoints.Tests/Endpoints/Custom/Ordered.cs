using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Alpha : IBindableFromHttpContext<Alpha>
{
    public static ValueTask<Alpha?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        context.Response.Headers.Append("X-Order", "alpha");

        return ValueTask.FromResult<Alpha?>(new());
    }
}

sealed class Beta : IBindableFromHttpContext<Beta>
{
    public static ValueTask<Beta?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        context.Response.Headers.Append("X-Order", "beta");

        return ValueTask.FromResult<Beta?>(new());
    }
}

sealed class Ordered : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/ordered/{id}");

    public string Handle(Beta beta, int id, Alpha alpha)
        => $"{id}";
}
