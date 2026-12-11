namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class GetGrades : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/grades");

    public int Handle(Grade[] grades) => grades.Length;
}
