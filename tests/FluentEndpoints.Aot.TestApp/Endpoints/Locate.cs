using System.Reflection;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Location(string Description) : IBindableFromHttpContext<Location>
{
    public static ValueTask<Location?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Location?>(new($"{parameter.Name} {parameter.ParameterType.Name}"));
}

sealed class Locate : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/locate");

    public ValueTask<string> Handle(Location location) => ValueTask.FromResult(location.Description);
}
