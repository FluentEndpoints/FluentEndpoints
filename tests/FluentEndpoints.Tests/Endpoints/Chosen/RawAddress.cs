using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints.Tests.Endpoints.Chosen;

sealed class RawAddress : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/chosen/raw")
            .AddValidation<StrictAddressValidator>()
            .DisableValidation();

    public string Handle(Address address) => $"{address.City}:{address.Zip}";
}
