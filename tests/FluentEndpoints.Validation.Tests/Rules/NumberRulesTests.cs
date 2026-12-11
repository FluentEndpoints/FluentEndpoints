using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class NumberRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PrecisionScale_Rejects_Too_Many_Digits()
    {
        var validator = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(6, 2));

        var tooManyDecimals = await validator.ValidateAsync(new Product(1234.567m), CancellationToken);
        var fits = await validator.ValidateAsync(new Product(1234.56m), CancellationToken);

        tooManyDecimals.Errors.ShouldBe(
        [
            new ValidationError(
                "Price",
                "'Price' must have at most 6 digits, with allowance for 2 decimals.",
                "PrecisionScale"),
        ]);
        fits.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [MemberData(nameof(ValuesThatFit))]
    public async Task PrecisionScale_Accepts_Values_That_Fit(decimal price)
    {
        var validator = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(6, 2));

        var result = await validator.ValidateAsync(new Product(price), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [MemberData(nameof(ValuesThatDoNotFit))]
    public async Task PrecisionScale_Rejects_Values_That_Do_Not_Fit(decimal price)
    {
        var validator = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(6, 2));

        var result = await validator.ValidateAsync(new Product(price), CancellationToken);

        result.Errors.Select(e => e.ErrorCode).ShouldBe(["PrecisionScale"]);
    }

    [Fact]
    public async Task PrecisionScale_Ignores_Trailing_Zeros_Only_When_Asked()
    {
        var strict = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(3, 2));
        var lenient = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Price).PrecisionScale(3, 2, ignoreTrailingZeros: true));

        var strictResult = await strict.ValidateAsync(new Product(1.500m), CancellationToken);
        var lenientResult = await lenient.ValidateAsync(new Product(1.500m), CancellationToken);

        strictResult.Errors.Select(e => e.ErrorCode).ShouldBe(["PrecisionScale"]);
        lenientResult.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [MemberData(nameof(ValuesThatDoNotFitWithoutTrailingZeros))]
    public async Task PrecisionScale_Ignoring_Trailing_Zeros_Still_Counts_The_Other_Digits(decimal price)
    {
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Price).PrecisionScale(6, 2, ignoreTrailingZeros: true));

        var result = await validator.ValidateAsync(new Product(price), CancellationToken);

        result.Errors.Select(e => e.ErrorCode).ShouldBe(["PrecisionScale"]);
    }

    [Fact]
    public async Task PrecisionScale_Allows_Every_Integer_Digit_A_Decimal_Can_Hold()
    {
        var wide = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(29, 0));
        var narrow = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(28, 0));

        var wideResult = await wide.ValidateAsync(new Product(decimal.MinValue), CancellationToken);
        var narrowResult = await narrow.ValidateAsync(new Product(decimal.MinValue), CancellationToken);

        wideResult.ShouldBeSameAs(ValidationResult.Success);
        narrowResult.Errors.Select(e => e.ErrorCode).ShouldBe(["PrecisionScale"]);
    }

    [Fact]
    public async Task PrecisionScale_On_A_Nullable_Value_Skips_Null_And_Checks_A_Value()
    {
        var validator = new TestValidator<Product>(v => v.RuleFor(x => x.Discount).PrecisionScale(4, 2));

        var missing = await validator.ValidateAsync(new Product(1m, null), CancellationToken);
        var fits = await validator.ValidateAsync(new Product(1m, 12.5m), CancellationToken);
        var tooLong = await validator.ValidateAsync(new Product(1m, 123.5m), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        fits.ShouldBeSameAs(ValidationResult.Success);
        tooLong.Errors.ShouldBe(
        [
            new ValidationError(
                "Discount",
                "'Discount' must have at most 4 digits, with allowance for 2 decimals.",
                "PrecisionScale"),
        ]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, -1)]
    [InlineData(2, 3)]
    public void PrecisionScale_Rejects_Impossible_Limits(int precision, int scale)
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(precision, scale)));
    }

    [Fact]
    public void PrecisionScale_Describes_Nothing()
    {
        var validator = new TestValidator<Product>(v => v.RuleFor(x => x.Price).PrecisionScale(6, 2));

        validator.Describe().ShouldBeEmpty();
    }

    public static TheoryData<decimal> ValuesThatFit =>
        new() { 0m, 0.05m, 9999.99m, -9999.99m, 1234.5m, 1234m, 0.10m };

    public static TheoryData<decimal> ValuesThatDoNotFit =>
        new() { 10000m, -10000m, 12345.6m, 0.001m, 1.000m, 1234.560m };

    public static TheoryData<decimal> ValuesThatDoNotFitWithoutTrailingZeros =>
        new() { 10000.00m, 0.001m, 12345.000m };

    private sealed record Product(decimal Price, decimal? Discount = null);
}
