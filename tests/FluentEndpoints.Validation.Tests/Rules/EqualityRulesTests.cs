using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class EqualityRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("admin")]
    [InlineData("ADMIN")]
    public async Task Equal_Accepts_Values_Equal_Under_The_Given_Comparer(string name)
    {
        var validator = new TestValidator<Account>(v =>
            v.RuleFor(x => x.Name).Equal("admin", StringComparer.OrdinalIgnoreCase));

        var result = await validator.ValidateAsync(Account.Valid with { Name = name }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("user")]
    [InlineData("administrator")]
    public async Task Equal_Rejects_Other_Values(string name)
    {
        var validator = new TestValidator<Account>(v =>
            v.RuleFor(x => x.Name).Equal("admin", StringComparer.OrdinalIgnoreCase));

        var result = await validator.ValidateAsync(Account.Valid with { Name = name }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must be equal to 'admin'.", "Equal")]);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("user")]
    public async Task NotEqual_Accepts_Values_That_Differ_Under_The_Default_Comparer(string name)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Name).NotEqual("admin"));

        var result = await validator.ValidateAsync(Account.Valid with { Name = name }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotEqual_Rejects_An_Equal_Value()
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Name).NotEqual("admin"));

        var result = await validator.ValidateAsync(Account.Valid with { Name = "admin" }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be equal to 'admin'.", "NotEqual")]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(5)]
    public async Task Equal_On_A_Nullable_Value_Accepts_Null_And_The_Expected_Value(int? level)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Level).Equal(5));

        var result = await validator.ValidateAsync(Account.Valid with { Level = level }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public async Task Equal_On_A_Nullable_Value_Rejects_Other_Values(int level)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Level).Equal(5));

        var result = await validator.ValidateAsync(Account.Valid with { Level = level }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Level", "'Level' must be equal to '5'.", "Equal")]);
    }

    [Fact]
    public async Task Equal_Writes_Dates_In_Iso_8601()
    {
        var validator = new TestValidator<Meeting>(v => v.RuleFor(x => x.Day).Equal(new DateOnly(2026, 1, 31)));

        var result = await validator.ValidateAsync(new Meeting(new DateOnly(2026, 2, 1)), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Day", "'Day' must be equal to '2026-01-31'.", "Equal"),
        ]);
    }

    [Fact]
    public async Task Equal_Member_Fails_Against_Null()
    {
        var validator = new TestValidator<SignUp>(v => v.RuleFor(x => x.ConfirmPassword).Equal(x => x.Password));

        var result = await validator.ValidateAsync(new SignUp(Password: null, ConfirmPassword: "a"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("ConfirmPassword", "'Confirm Password' must be equal to 'Password'.", "Equal"),
        ]);
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("SECRET")]
    public async Task Equal_Member_Accepts_Values_Equal_Under_The_Given_Comparer(string confirmation)
    {
        var validator = new TestValidator<SignUp>(v =>
            v.RuleFor(x => x.ConfirmPassword).Equal(x => x.Password, StringComparer.OrdinalIgnoreCase));

        var result = await validator.ValidateAsync(new SignUp("secret", confirmation), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotEqual_Member_Rejects_An_Equal_Value_And_Accepts_Null()
    {
        var validator = new TestValidator<SignUp>(v => v.RuleFor(x => x.ConfirmPassword).NotEqual(x => x.Password));

        var equal = await validator.ValidateAsync(new SignUp("secret", "secret"), CancellationToken);
        var missing = await validator.ValidateAsync(new SignUp(null, "secret"), CancellationToken);

        equal.Errors.ShouldBe(
        [
            new ValidationError("ConfirmPassword", "'Confirm Password' must not be equal to 'Password'.", "NotEqual"),
        ]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Equal_Member_On_Nullable_Values_Compares_With_Null()
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Level).Equal(x => x.Previous));

        var result = await validator.ValidateAsync(Account.Valid with { Previous = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Level", "'Level' must be equal to 'Previous'.", "Equal")]);
    }

    [Fact]
    public void Nested_Equal_Comparand_Throws_At_Construction()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            new TestValidator<Account>(v => v.RuleFor(x => x.Name).Equal(x => x.Name.Trim())));

        exception.ParamName.ShouldBe("other");
    }

    [Fact]
    public async Task Default_On_A_Nullable_Value_Is_The_Default_Of_The_Value_Type()
    {
        var validator = new TestValidator<Parcel>(v =>
        {
            v.RuleFor(x => x.Weight).Equal(default);
            v.RuleFor(x => x.Weight).NotEqual(default);
        });

        var present = await validator.ValidateAsync(Parcel.Valid with { Weight = 5 }, CancellationToken);
        var zero = await validator.ValidateAsync(Parcel.Valid with { Weight = 0 }, CancellationToken);
        var missing = await validator.ValidateAsync(Parcel.Valid with { Weight = null }, CancellationToken);

        present.Errors.ShouldBe([new ValidationError("Weight", "'Weight' must be equal to '0'.", "Equal")]);
        zero.Errors.ShouldBe([new ValidationError("Weight", "'Weight' must not be equal to '0'.", "NotEqual")]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Null_On_A_String_Binds_The_Value_Form()
    {
        var validator = new TestValidator<Parcel>(v =>
        {
            v.RuleFor(x => x.Label).Equal(null);
            v.RuleFor(x => x.Label).NotEqual(null);
        });

        var present = await validator.ValidateAsync(Parcel.Valid with { Label = "box" }, CancellationToken);
        var missing = await validator.ValidateAsync(Parcel.Valid with { Label = null }, CancellationToken);

        present.Errors.ShouldBe([new ValidationError("Label", "'Label' must be equal to ''.", "Equal")]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Default_Binds_The_Value_Form()
    {
        var validator = new TestValidator<Parcel>(v =>
        {
            v.RuleFor(x => x.Count).Equal(default);
            v.RuleFor(x => x.Id).NotEqual(default);
        });

        var valid = await validator.ValidateAsync(Parcel.Valid, CancellationToken);
        var invalid = await validator.ValidateAsync(
            Parcel.Valid with { Count = 1, Id = Guid.Empty },
            CancellationToken);

        valid.ShouldBeSameAs(ValidationResult.Success);
        invalid.Errors.ShouldBe(
        [
            new ValidationError("Count", "'Count' must be equal to '0'.", "Equal"),
            new ValidationError("Id", "'Id' must not be equal to '00000000-0000-0000-0000-000000000000'.", "NotEqual"),
        ]);
    }

    [Fact]
    public void Null_On_An_Object_Binds_The_Selector_Form_And_Throws_At_Construction()
    {
        var exception = Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Parcel>(v => v.RuleFor(x => x.Payload).Equal(null!)));

        exception.ParamName.ShouldBe("other");
    }

    private sealed record Parcel(object Payload, int? Weight, string? Label, int Count, Guid Id)
    {
        public static Parcel Valid { get; } = new(new object(), null, null, 0, Guid.NewGuid());
    }

    private sealed record SignUp(string? Password, string ConfirmPassword);

    private sealed record Meeting(DateOnly Day);

    private sealed record Account(string Name, int? Level, int? Previous = null)
    {
        public static Account Valid { get; } = new("admin", 5);
    }
}
