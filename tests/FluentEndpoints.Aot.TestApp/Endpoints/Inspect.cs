using System.IO.Pipelines;
using System.Security.Claims;
using System.Text;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class Inspect : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/inspect");

    public async Task<string> Handle(HttpContext context, HttpResponse response, ClaimsPrincipal user, PipeReader body)
    {
        var result = await body.ReadAtLeastAsync(int.MaxValue, context.RequestAborted);
        var text = Encoding.UTF8.GetString(result.Buffer);
        body.AdvanceTo(result.Buffer.End);

        return $"{context.Request.Path} {response.StatusCode} {user.Identity?.IsAuthenticated} {text}";
    }
}
