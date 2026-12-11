using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Paging(int Page) : IBindableFromHttpContext<Paging>
{
    public static ValueTask<Paging?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Paging?>(
            int.TryParse(context.Request.Query["page"], CultureInfo.InvariantCulture, out var page)
                ? new(page)
                : null);
}

sealed class Paged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/paged");

    public string Handle(Paging paging)
        => $"page {paging.Page}";
}
