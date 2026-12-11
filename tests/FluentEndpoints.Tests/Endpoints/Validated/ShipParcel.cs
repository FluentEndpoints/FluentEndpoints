using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

class Packing
{
    public string Material { get; init; } = "";
}

sealed class Crate : Packing
{
    public int Slats { get; init; }
}

sealed record Parcel([property: JsonPropertyName("ref")] string Reference, int Grams)
{
    public Packing Packing { get; init; } = new Crate();

    internal int Kilograms => Grams / 1000;
}

sealed class CrateValidator : Validator<Crate>
{
    public CrateValidator() => RuleFor(x => x.Slats).GreaterThan(0);
}

sealed class ParcelValidator : Validator<Parcel>
{
    public ParcelValidator()
    {
        RuleFor(x => x.Reference)
            .Custom((reference, context) =>
            {
                if (!reference.EndsWith('7'))
                {
                    context.AddFailure("'Reference' must end with its check digit.", path: "CheckDigit");
                }
            });
        RuleFor(x => x.Kilograms)
            .LessThan(30);
        RuleFor(x => x.Packing)
            .SetDerivedValidator<Crate, CrateValidator>();
    }
}

sealed class ShipParcel : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/parcels");

    public string Handle(Parcel parcel) => parcel.Reference;
}
