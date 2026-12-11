namespace FluentEndpoints.Tests.Endpoints.Shapes;

sealed record RecordPing : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/record");

    public string Handle() => "record";
}
