using FluentEndpoints.Tests.Endpoints.Values;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Located(Point Point, Money Money);

sealed class Locate : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/locate");

    public string Handle([AsParameters] Located located, Money total)
        => FormattableString.Invariant($"{located.Point.X},{located.Point.Y} {located.Money.Amount} {total.Amount}");
}
