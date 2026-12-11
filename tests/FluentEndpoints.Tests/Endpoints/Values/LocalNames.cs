namespace FluentEndpoints.Tests.Endpoints.Values;

sealed class LocalNames : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/locals");

    public string Handle(string httpContext, string endpoint, string errors, string options, string services)
        => $"{httpContext} {endpoint} {errors} {options} {services}";
}
