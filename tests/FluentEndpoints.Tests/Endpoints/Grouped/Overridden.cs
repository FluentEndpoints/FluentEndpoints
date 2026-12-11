using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

class VirtualPaging
{
    public virtual required int Page { get; set; }
}

sealed class OverriddenPaging : VirtualPaging
{
    public override required int Page { get; set; }
}

sealed class Overridden : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/grouped/overridden");

    public string Handle([AsParameters] OverriddenPaging paging) => $"{paging.Page}";
}
