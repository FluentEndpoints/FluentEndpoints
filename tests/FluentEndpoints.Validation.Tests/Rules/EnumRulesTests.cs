using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class EnumRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task IsInEnum_Accepts_Declared_Values(int status)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Status).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Status = (Status)status }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(42)]
    public async Task IsInEnum_Rejects_Undeclared_Values(int status)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Status).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Status = (Status)status }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Status", "'Status' must be a defined Status value.", "IsInEnum"),
        ]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public async Task IsInEnum_On_A_Nullable_Value_Accepts_Null_And_Declared_Values(int? previous)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Previous).IsInEnum());

        var result = await validator.ValidateAsync(
            Account.Valid with { Previous = (Status?)previous },
            CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task IsInEnum_On_A_Nullable_Value_Rejects_An_Undeclared_Value()
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Previous).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Previous = (Status)42 }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Previous", "'Previous' must be a defined Status value.", "IsInEnum"),
        ]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task IsInEnum_Accepts_Combinations_Of_Declared_Flags(byte permissions)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Permissions).IsInEnum());

        var result = await validator.ValidateAsync(
            Account.Valid with { Permissions = (Permissions)permissions },
            CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    public async Task IsInEnum_Rejects_Undeclared_Flag_Bits(byte permissions)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Permissions).IsInEnum());

        var result = await validator.ValidateAsync(
            Account.Valid with { Permissions = (Permissions)permissions },
            CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Permissions", "'Permissions' must be a defined Permissions value.", "IsInEnum"),
        ]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(257)]
    public async Task IsInEnum_Accepts_Combinations_Of_Declared_Flags_In_A_Two_Byte_Enum(ushort modes)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Modes).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Modes = (Modes)modes }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(258)]
    [InlineData(512)]
    public async Task IsInEnum_Rejects_Undeclared_Flag_Bits_In_A_Two_Byte_Enum(ushort modes)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Modes).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Modes = (Modes)modes }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Modes", "'Modes' must be a defined Modes value.", "IsInEnum"),
        ]);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(1L)]
    public async Task IsInEnum_On_A_Signed_Enum_Accepts_Declared_Values(long signed)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Signed).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Signed = (Signed)signed }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(2L)]
    public async Task IsInEnum_On_A_Signed_Enum_Rejects_Undeclared_Values(long signed)
    {
        var validator = new TestValidator<Account>(v => v.RuleFor(x => x.Signed).IsInEnum());

        var result = await validator.ValidateAsync(Account.Valid with { Signed = (Signed)signed }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Signed", "'Signed' must be a defined Signed value.", "IsInEnum"),
        ]);
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Shipped")]
    public async Task IsEnumName_Accepts_Declared_Names(string status)
    {
        var validator = new TestValidator<Shipment>(v => v.RuleFor(x => x.Status).IsEnumName(typeof(ShipmentStatus)));

        var result = await validator.ValidateAsync(new Shipment(status), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("shipped")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(" Shipped")]
    [InlineData("Pending, Shipped")]
    public async Task IsEnumName_Rejects_Other_Text(string status)
    {
        var validator = new TestValidator<Shipment>(v => v.RuleFor(x => x.Status).IsEnumName(typeof(ShipmentStatus)));

        var result = await validator.ValidateAsync(new Shipment(status), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Status", "'Status' must be a defined ShipmentStatus name.", "IsEnumName"),
        ]);
    }

    [Theory]
    [InlineData("shipped", true)]
    [InlineData("PENDING", true)]
    [InlineData("1", false)]
    public async Task IsEnumName_Ignoring_Case_Accepts_Names_In_Any_Case(string status, bool isValid)
    {
        var validator = new TestValidator<Shipment>(v =>
            v.RuleFor(x => x.Status).IsEnumName(typeof(ShipmentStatus), ignoreCase: true));

        var result = await validator.ValidateAsync(new Shipment(status), CancellationToken);

        result.IsValid.ShouldBe(isValid);
    }

    [Fact]
    public async Task IsEnumName_Skips_Null()
    {
        var validator = new TestValidator<Shipment>(v => v.RuleFor(x => x.Status).IsEnumName(typeof(ShipmentStatus)));

        var result = await validator.ValidateAsync(new Shipment(null), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public void IsEnumName_Rejects_A_Type_That_Is_Not_An_Enum()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            new TestValidator<Shipment>(v => v.RuleFor(x => x.Status).IsEnumName(typeof(string))));

        exception.ParamName.ShouldBe("enumType");
    }

    [Fact]
    public void IsEnumName_Rejects_A_Null_Type()
    {
        var exception = Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Shipment>(v => v.RuleFor(x => x.Status).IsEnumName(null!)));

        exception.ParamName.ShouldBe("enumType");
    }

    private enum ShipmentStatus
    {
        Pending,
        Shipped,
    }

    private sealed record Shipment(string? Status);

    private enum Status
    {
        Active,
        Inactive,
    }

    [Flags]
    private enum Permissions : byte
    {
        None = 0,
        Read = 1,
        Write = 2,
    }

    [Flags]
    private enum Modes : ushort
    {
        None = 0,
        A = 1,
        B = 256,
    }

    private enum Signed : long
    {
        Min = long.MinValue,
        One = 1,
    }

    private sealed record Account(
        Status Status,
        Status? Previous,
        Permissions Permissions,
        Signed Signed,
        Modes Modes = Modes.A)
    {
        public static Account Valid { get; } = new(Status.Active, null, Permissions.Read, Signed.One);
    }
}
