using FluentEndpoints.Tests.Endpoints.Validated;
using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints.Tests.Endpoints.Faulty.UnusedChoice;

sealed class GetWithUnusedChoice : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => Choose(builder.MapGet("/chosen/unused"));

    public string Handle(CancellationToken token) => "";

    private static void Choose(IEndpointConventionBuilder endpoint) => endpoint.AddValidation<PageValidator>();
}
