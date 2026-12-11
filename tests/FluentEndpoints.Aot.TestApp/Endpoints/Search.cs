namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record SearchQuery(string Term, int Page);

sealed class Search : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/search/{term}");

    public object Handle([AsParameters] SearchQuery query) => query;
}
