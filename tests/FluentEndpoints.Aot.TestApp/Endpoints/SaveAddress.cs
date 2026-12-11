using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Address(string City, [property: JsonPropertyName("postalCode")] string Zip);

sealed class AddressValidator : Validator<Address>
{
    public AddressValidator()
        => RuleFor(x => x.City)
            .NotEmpty();
}

sealed class StrictAddressValidator : Validator<Address>
{
    public StrictAddressValidator()
    {
        RuleFor(x => x.City)
            .NotEmpty();
        RuleFor(x => x.Zip)
            .NotEmpty();
    }
}

sealed class SaveAddress : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/addresses")
            .AddValidation<StrictAddressValidator>();

    public ValueTask Handle(Address address) => ValueTask.CompletedTask;
}
