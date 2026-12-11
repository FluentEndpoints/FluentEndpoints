namespace FluentEndpoints.Tests.Endpoints.Faulty.TwoBodies;

sealed class PostWithTwoBodies : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/body/faulty-two");

    public string Handle(int[] ids, string[] tags) => $"{ids.Length}:{tags.Length}";
}
