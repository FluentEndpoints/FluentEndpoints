using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class Wide : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/filtered/wide")
            .AddEndpointFilter(async (context, next) =>
            {
                context.Arguments[0] = context.GetArgument<int>(0) + 100;
                context.Arguments[8] = "rewritten";

                return $"{context.Arguments.Count}: {await next(context)}";
            });

    public string Handle(int a, string b, bool c, double d, int? e, short f, DateOnly g, long h, string i)
        => FormattableString.Invariant($"{a} {b} {c} {d} {e} {f} {g:yyyy-MM-dd} {h} {i}");
}
