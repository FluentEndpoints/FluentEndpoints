namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class TypedArrays : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/typed-arrays");

    public string Handle(Color[] colors, Point[] points, Money[] money)
        => FormattableString.Invariant(
            $"[{string.Join(',', colors)}] [{string.Join(',', points)}] [{string.Join(',', money)}]");
}
