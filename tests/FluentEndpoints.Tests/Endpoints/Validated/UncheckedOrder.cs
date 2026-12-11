using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class UncheckedOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/validated/unchecked")
            .DisableValidation();

    public string Handle(Order order) => $"{order.Name}:{order.Lines.Count}";
}
