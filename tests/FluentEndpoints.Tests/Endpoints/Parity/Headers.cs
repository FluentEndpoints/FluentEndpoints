using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using static FluentEndpoints.Tests.Endpoints.Parity.Display;

namespace FluentEndpoints.Tests.Endpoints.Parity;

sealed class Headers : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/parity/headers");

    public string Handle(
        [FromHeader(Name = "X-I")] int? hi,
        [FromHeader(Name = "X-A")] int[] ha,
        [FromHeader(Name = "X-S")] StringValues hs,
        [FromHeader(Name = "X-T")] string? ht,
        [FromHeader(Name = "X-N")] string[]? hn,
        [FromHeader(Name = "X-E")] Shade[]? he,
        [FromHeader(Name = "X-O")] int?[]? ho)
        => $"{hi?.ToString() ?? "null"} [{string.Join('|', ha)}] {hs.Count}:{hs} {ht ?? "null"} "
            + $"{Join(hn)} {Join(he)} {Join(ho)}";
}
