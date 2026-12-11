using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Mapping;

sealed class Tagged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/mapping/tagged");

    [Tags("tagged")]
    public string Handle() => "tagged";
}
