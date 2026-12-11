using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed record Draft(string Name)
{
    internal static ValueTask<Draft?> BindAsync(HttpContext context)
        => ValueTask.FromResult<Draft?>(new("bound"));
}

sealed class Drafted : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/custom/drafted");

    public string Handle(Draft draft)
        => draft.Name;
}
