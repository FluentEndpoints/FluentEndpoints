#nullable disable

using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed class ObliviousOptions
{
    public required string Kind { get; set; }

    public string Note { get; set; }
}

sealed class ObliviousGroup : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/oblivious");

    public string Handle([AsParameters] ObliviousOptions options) => $"{options.Kind} {options.Note ?? "none"}";
}
