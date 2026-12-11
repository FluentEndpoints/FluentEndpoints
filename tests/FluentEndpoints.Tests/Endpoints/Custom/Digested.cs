using System.Reflection;
using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Digest(long Length) : IBindableFromHttpContext<Digest>
{
    public static async ValueTask<Digest?> BindAsync(HttpContext context, ParameterInfo parameter)
    {
        context.Request.EnableBuffering();

        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
        context.Request.Body.Position = 0;

        return new(buffer.Length);
    }
}

sealed class Digested : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/custom/digested");

    public string Handle(Item item, Digest digest)
        => $"{item.Name}:{digest.Length}";
}
