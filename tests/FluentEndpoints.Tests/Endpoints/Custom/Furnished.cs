using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Stamp(int Value) : IBindableFromHttpContext<Stamp>
{
    public static ValueTask<Stamp?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Stamp?>(new(context.Request.Query.Count));
}

sealed record Zone(string Name) : IBindableFromHttpContext<Zone>
{
    public static ValueTask<Zone?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Zone?>(
            context.Request.Query.TryGetValue("zone", out var name)
                ? new(name.ToString())
                : null);
}

sealed class Furnishings
{
    public Stamp Stamp { get; set; } = null!;

    public Zone? Zone { get; set; }

    public Location? Location { get; set; }
}

sealed class Furnished : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/furnished");

    public string Handle([AsParameters] Furnishings furnishings)
        => $"{furnishings.Stamp.Value} | {furnishings.Zone?.Name} | {furnishings.Location?.Description}";
}
