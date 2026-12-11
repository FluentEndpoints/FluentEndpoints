#nullable disable

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class ObliviousPaged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/oblivious-paged");

    public string Handle(Paging paging)
        => paging is null ? "none" : $"page {paging.Page}";
}
