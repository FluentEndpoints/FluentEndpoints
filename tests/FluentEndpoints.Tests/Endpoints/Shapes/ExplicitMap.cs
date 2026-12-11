namespace FluentEndpoints.Tests.Endpoints.Shapes;

sealed class ExplicitMap : IEndpoint
{
    static void IEndpoint.Map(IEndpointBuilder builder)
        => builder.MapGet("/explicit");

    public string Handle() => "explicit";
}
