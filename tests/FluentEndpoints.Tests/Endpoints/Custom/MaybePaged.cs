namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class MaybePaged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/maybe-paged");

    public string Handle(Paging? paging)
        => paging is null ? "none" : $"page {paging.Page}";
}
