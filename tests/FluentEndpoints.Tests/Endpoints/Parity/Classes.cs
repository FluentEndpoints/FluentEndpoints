using FluentEndpoints.Tests.Models;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Classes : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/classes");

    public string Handle(Tag tag, Tag? maybe, Tag[] list, Tag?[] optionalList)
        => $"{tag} {maybe?.ToString() ?? "null"} {Display.Join(list)} {Display.Join(optionalList)}";
}
