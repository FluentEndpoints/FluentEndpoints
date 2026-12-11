using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed class ChosenOptions
{
    public ChosenOptions()
    {
    }

    public ChosenOptions(int limit) => Limit = limit * 100;

    public int Limit { get; set; }
}

sealed class Chosen : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/chosen");

    public string Handle([AsParameters] ChosenOptions options) => $"{options.Limit}";
}
