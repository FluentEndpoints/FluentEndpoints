using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed class ProblemBadRequest : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/documented/problem")
            .ProducesProblem(StatusCodes.Status400BadRequest);

    public string Handle(string name) => name;
}
