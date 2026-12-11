using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Cleared : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/cleared")
            .AddEndpointFilter(async (context, next) =>
            {
                context.Arguments[0] = null;

                return await next(context);
            });

    public string Handle([NotNull] int? number)
    {
        var text = number is null ? "cleared" : $"{number}";
        number = 0;

        return text;
    }
}
