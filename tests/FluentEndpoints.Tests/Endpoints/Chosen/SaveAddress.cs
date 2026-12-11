using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Chosen;

sealed record Address(string City, string Zip);

sealed class AddressValidator : Validator<Address>
{
    public AddressValidator() => RuleFor(x => x.City).NotEmpty();
}

sealed class StrictAddressValidator : Validator<Address>
{
    public StrictAddressValidator()
    {
        RuleFor(x => x.City).NotEmpty();
        RuleFor(x => x.Zip).NotEmpty();
    }
}

sealed class SaveAddress : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/chosen/address")
            .AddValidation<StrictAddressValidator>();

    public string Handle(Address address) => $"{address.City}:{address.Zip}";
}
