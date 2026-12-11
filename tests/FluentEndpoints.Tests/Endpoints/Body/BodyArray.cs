namespace FluentEndpoints.Tests.Endpoints.Body;

sealed class BodyArray : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/ids");

    public string Handle(int[] ids) => $"[{string.Join(',', ids)}]";
}
