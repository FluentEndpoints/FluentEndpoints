using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace FluentEndpoints.Tests.Harness;

public sealed class FilteredApps : EndpointApps
{
    protected override IEndpointRouteBuilder Wrap(IEndpointRouteBuilder routes)
        => routes
            .MapGroup(string.Empty)
            .AddEndpointFilter((context, next) =>
            {
                context.HttpContext.Response.Headers["X-Group-Filter"] = "ran";

                return next(context);
            });
}
