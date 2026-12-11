using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Order(string Name, List<Line> Lines, [property: JsonPropertyName("ref")] string Reference);

sealed record Line(decimal Price);

sealed class OrderValidator : Validator<Order>
{
    public OrderValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Reference).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(x => x.Price).GreaterThan(0));
    }
}

sealed class PlaceOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/orders");

    public string Handle(Order order) => $"{order.Name}:{order.Lines.Count}:{order.Reference}";
}
