using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record UpdateRequest(int Id, [FromBody] Item Body);

sealed class Update : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/grouped/update/{id}");

    public string Handle([AsParameters] UpdateRequest request)
        => $"{request.Id}:{request.Body.Name}:{request.Body.Quantity}";
}
