#pragma warning disable FE0008 // the generator turns this endpoint into a stub on purpose

namespace FluentEndpoints.Tests.Endpoints.Faulty.Skipped;

sealed class Count : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/skipped");

    public string Handle(ref int count) => "";
}
