using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Coupon(string Code);

sealed class CouponCodeValidator : Validator<Coupon>
{
    public CouponCodeValidator(int maxLength) => RuleFor(x => x.Code).MaxLength(maxLength);
}

sealed class CouponValidator : Validator<Coupon>
{
    public CouponValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
        Include(new CouponCodeValidator(5));
    }
}

sealed class RedeemCoupon : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/coupons");

    public string Handle(Coupon coupon) => coupon.Code;
}
