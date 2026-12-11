using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

class BaseOptions
{
    public int Limit { get; set; }
}

sealed class DerivedOptions : BaseOptions
{
    public string? Label { get; set; }

    public string? Hidden { get; private set; }

    public int Twice => Limit * 2;
}

sealed class Inherited : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/inherited");

    public string Handle([AsParameters] DerivedOptions options) => $"{options.Limit} {options.Label}";
}
