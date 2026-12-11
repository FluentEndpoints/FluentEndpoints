using System.ComponentModel.DataAnnotations;

namespace FluentEndpoints.Tests.Endpoints.Filtered;

sealed class DataAnnotated : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/filtered/data-annotated");

    public string Handle([Range(1, 10)] int count) => $"{count}";
}
