using System.Reflection;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Paging(int Page) : IBindableFromHttpContext<Paging>
{
    public static ValueTask<Paging?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Paging?>(int.TryParse(context.Request.Query["page"], out var page) ? new(page) : null);
}

sealed class Paged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/paged");

    public string Handle(Paging paging) => $"page {paging.Page}";
}
