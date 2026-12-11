using System.Reflection;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Region(string Code) : IBindableFromHttpContext<Region>
{
    public static ValueTask<Region?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Region?>(new($"{context.Request.Query["code"]}@{parameter.Name}"));
}

sealed class GetRegion : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/region");

    public string Handle(Region region) => region.Code;
}
