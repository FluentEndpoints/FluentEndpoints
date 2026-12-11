using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Named(int Id, [property: FromQuery(Name = "label")] string? Text);

sealed class Titled : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/titled/{id}");

    public string Handle([AsParameters] Named named) => $"{named.Id} {named.Text}";
}
