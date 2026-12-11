namespace FluentEndpoints.Tests.Endpoints.Values;

enum Color
{
    Red,
    Green,
    Blue,
}

sealed class QueryValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values/query");

    public string Handle(
        string name,
        int page = 1,
        int? size = null,
        Color color = Color.Red,
        Guid? id = null,
        DateOnly? day = null)
        => FormattableString.Invariant($"{name} {page} {size} {color} {id} {day:yyyy-MM-dd}");
}
