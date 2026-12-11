namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class RateSeason : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/seasons");

    public int Handle(
        Rating e1,
        Rating e2,
        Rating e3,
        Rating e4,
        Rating e5,
        Rating e6,
        Rating e7,
        Rating e8,
        Rating e9)
        => e1.Stars + e2.Stars + e3.Stars + e4.Stars + e5.Stars + e6.Stars + e7.Stars + e8.Stars + e9.Stars;
}
