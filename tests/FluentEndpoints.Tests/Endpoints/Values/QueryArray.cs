using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class QueryArray : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/values/arrays");

    public string Handle([FromQuery] int[] ids) => $"[{string.Join(',', ids)}]";
}
