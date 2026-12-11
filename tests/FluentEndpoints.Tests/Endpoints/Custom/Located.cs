using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Location(string Description) : IBindableFromHttpContext<Location>
{
    public static ValueTask<Location?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Location?>(
            new($"{parameter.Name} {parameter.ParameterType.Name} {parameter.Position} {parameter.Member.Name}"));
}

sealed class Located : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/located");

    public string Handle(Location location)
        => location.Description;
}
