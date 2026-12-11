using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class FromBodyStream : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/from-body-stream");

    public async Task<string> Handle([FromBody] Stream body)
    {
        using var reader = new StreamReader(body);

        return await reader.ReadToEndAsync();
    }
}
