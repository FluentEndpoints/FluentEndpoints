using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Window(int Skip, int Take);

sealed class AllParameters : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/all/{id:int}/{shade}");

    public string Handle(
        int id,
        [FromRoute] Shade shade,
        int page,
        int? size,
        string? note,
        [FromQuery(Name = "on")] DateOnly day,
        Sku sku,
        [FromQuery] int[] ids,
        [FromQuery] StringValues tags,
        [FromHeader(Name = "X-Tenant")] string tenant,
        Region region,
        [AsParameters] Window window,
        Item item,
        HttpContext context,
        HttpRequest request,
        HttpResponse response,
        ClaimsPrincipal user,
        CancellationToken token,
        Uri? callback = null)
        => string.Join(
            ' ',
            id,
            shade,
            page,
            size,
            note,
            day.ToString("yyyy-MM-dd"),
            sku.Code,
            ids.Length,
            tags.Count,
            tenant,
            region.Code,
            $"{window.Skip}-{window.Take}",
            item.Name,
            context.Request.Path,
            request.Method,
            response.StatusCode,
            user.Identity?.IsAuthenticated,
            token.CanBeCanceled,
            callback);
}
