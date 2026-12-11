using FluentEndpoints.Tests.Models;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Drawing(Shape Shape);

sealed class CircleValidator : Validator<Circle>
{
    public CircleValidator() => RuleFor(x => x.Radius).GreaterThan(0);
}

sealed class DrawingValidator : Validator<Drawing>
{
    public DrawingValidator() => RuleFor(x => x.Shape).SetDerivedValidator<Circle, CircleValidator>();
}

sealed class DrawShape : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/shapes");

    public string Handle(Drawing drawing) => drawing.Shape.GetType().Name;
}
