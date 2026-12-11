using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class Voucher
{
    [JsonInclude]
    public string Code = "";

    [JsonInclude, JsonPropertyName("n")]
    public int Number = 0;
}

sealed class VoucherValidator : Validator<Voucher>
{
    public VoucherValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
        RuleFor(x => x.Number).GreaterThan(0);
    }
}

sealed class RedeemVoucher : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/vouchers");

    public string Handle(Voucher voucher) => voucher.Code;
}
