using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Faulty.InferredBodyMember;

sealed record FaultyGroup(int Count, string? Label, Item Payload);

sealed class GetWithBodyMember : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/faulty/{count}");

    public string Handle([AsParameters] FaultyGroup group) => group.Payload.Name;
}
