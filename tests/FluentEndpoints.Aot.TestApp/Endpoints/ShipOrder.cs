using FluentEndpoints.Validation;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

enum ShipmentStatus
{
    Pending,
    Shipped,
}

sealed record Shipment(string Status, Address? Destination = null);

sealed class ShipmentValidator : Validator<Shipment>
{
    public ShipmentValidator()
    {
        RuleFor(x => x.Status)
            .IsEnumName(typeof(ShipmentStatus), ignoreCase: true);
        RuleFor(x => x.Destination)
            .SetValidator<StrictAddressValidator>();
    }
}

sealed class ShipOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/shipments");

    public string Handle(Shipment shipment) => shipment.Status;
}
