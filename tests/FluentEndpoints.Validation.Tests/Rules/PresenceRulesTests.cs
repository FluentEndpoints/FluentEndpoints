using System.Collections.Immutable;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class PresenceRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData("Bo")]
    public async Task NotNull_Accepts_Any_Reference(string nickname)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Nickname).NotNull());

        var result = await validator.ValidateAsync(Profile.Valid with { Nickname = nickname }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotNull_Rejects_A_Null_Reference()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Nickname).NotNull());

        var result = await validator.ValidateAsync(Profile.Valid with { Nickname = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' is required.", "NotNull")]);
    }

    [Fact]
    public async Task Presence_Failure_On_Null_Skips_The_Message_Factory_And_Honours_The_Cascade()
    {
        var validator = new TestValidator<Profile>(v =>
            v.RuleFor(x => x.Nickname)
                .StopOnFirstFailure()
                .NotNull()
                .WithMessage((_, value) => "factory " + value)
                .NotEmpty());

        var missing = await validator.ValidateAsync(Profile.Valid with { Nickname = null }, CancellationToken);
        var empty = await validator.ValidateAsync(Profile.Valid with { Nickname = "" }, CancellationToken);

        missing.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' is required.", "NotNull")]);
        empty.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' must not be empty.", "NotEmpty")]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task NotNull_Accepts_Any_Nullable_Value_That_Is_Present(int rating)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).NotNull());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = rating }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotNull_Rejects_A_Missing_Nullable_Value()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).NotNull());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Rating", "'Rating' is required.", "NotNull")]);
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" a ")]
    public async Task NotEmpty_Accepts_Strings_With_Visible_Characters(string name)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Name).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Name = name }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NotEmpty_Rejects_Missing_Empty_And_Whitespace_Strings(string? name)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Name).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Name = name! }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task NotEmpty_Accepts_Collections_With_Items(int count)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(
            Profile.Valid with { Tags = [.. Enumerable.Repeat("tag", count)] },
            CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotEmpty_Rejects_A_Missing_Collection()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Tags = null! }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task NotEmpty_Rejects_An_Empty_Collection()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Tags = [] }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must not be empty.", "NotEmpty")]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public async Task NotEmpty_Accepts_Values_Other_Than_The_Default(int quantity)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Quantity).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Quantity = quantity }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotEmpty_Rejects_The_Default_Value()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Quantity).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Quantity = 0 }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Quantity", "'Quantity' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task NotEmpty_Accepts_A_Non_Empty_Guid()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Id).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Id = Guid.NewGuid() }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task NotEmpty_Rejects_An_Empty_Guid()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Id).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Id = Guid.Empty }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Id", "'Id' must not be empty.", "NotEmpty")]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public async Task NotEmpty_On_A_Nullable_Value_Accepts_Values_Other_Than_The_Default(int rating)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = rating }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task NotEmpty_On_A_Nullable_Value_Rejects_Missing_And_Default_Values(int? rating)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).NotEmpty());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = rating }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Rating", "'Rating' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Empty_On_A_Nullable_Value_Reports_The_Empty_Code()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).Empty());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = 5 }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Rating", "'Rating' must be empty.", "Empty")]);
    }

    [Fact]
    public async Task Only_Presence_Rules_Run_On_Null()
    {
        var validator = new TestValidator<Profile>(v =>
            v.RuleFor(x => x.Nickname)
                .NotNull()
                .Must(_ => throw new InvalidOperationException()));

        var result = await validator.ValidateAsync(Profile.Valid with { Nickname = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' is required.", "NotNull")]);
    }

    [Fact]
    public void Presence_Rules_Describe_Their_Constraints()
    {
        var validator = new TestValidator<Profile>(v =>
        {
            v.RuleFor(x => x.Nickname).NotNull();
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Tags).NotEmpty();
            v.RuleFor(x => x.Quantity).NotEmpty();
            v.RuleFor(x => x.Rating).NotEmpty();
            v.RuleFor(x => x.Rating).NotNull();
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Nickname", new RequiredMetadata()),
            new RuleDescription("Name", new RequiredMetadata()),
            new RuleDescription("Name", new LengthMetadata(1, null)),
            new RuleDescription("Tags", new RequiredMetadata()),
            new RuleDescription("Tags", new LengthMetadata(1, null)),
            new RuleDescription("Rating", new RequiredMetadata()),
            new RuleDescription("Rating", new RequiredMetadata()),
        ]);
    }

    [Fact]
    public async Task Custom_Presence_Rules_Compose_From_NotNull()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Nickname).Required());

        var result = await validator.ValidateAsync(Profile.Valid with { Nickname = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' is mandatory.", "Required")]);
    }

    [Theory]
    [MemberData(nameof(EmptyArrays))]
    public async Task NotEmpty_Rejects_An_Empty_Or_Default_ImmutableArray(ImmutableArray<string> tags)
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Basket(tags), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task NotEmpty_Accepts_An_ImmutableArray_With_Items()
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Basket(["a"]), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public void NotEmpty_On_An_ImmutableArray_Describes_Required_And_Length()
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).NotEmpty());

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Tags", new RequiredMetadata()),
            new RuleDescription("Tags", new LengthMetadata(1, null)),
        ]);
    }

    public static TheoryData<ImmutableArray<string>> EmptyArrays =>
        new() { ImmutableArray<string>.Empty, default(ImmutableArray<string>) };

    [Theory]
    [MemberData(nameof(MissingOrEmptyNullableArrays))]
    public async Task NotEmpty_Rejects_A_Missing_Empty_Or_Default_Nullable_ImmutableArray(
        ImmutableArray<string>? tags)
    {
        var validator = new TestValidator<Crate>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Crate(tags), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task NotEmpty_Accepts_A_Nullable_ImmutableArray_With_Items()
    {
        var validator = new TestValidator<Crate>(v => v.RuleFor(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Crate(ImmutableArray.Create("a")), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public void NotEmpty_On_A_Nullable_ImmutableArray_Describes_Required_And_Length()
    {
        var validator = new TestValidator<Crate>(v => v.RuleFor(x => x.Tags).NotEmpty());

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Tags", new RequiredMetadata()),
            new RuleDescription("Tags", new LengthMetadata(1, null)),
        ]);
    }

    public static TheoryData<ImmutableArray<string>?> MissingOrEmptyNullableArrays =>
        new() { default(ImmutableArray<string>?), default(ImmutableArray<string>), ImmutableArray<string>.Empty };

    [Fact]
    public async Task Null_Fails_For_A_Value_And_Passes_For_Null()
    {
        var validator = new TestValidator<Profile>(v =>
        {
            v.RuleFor(x => x.Nickname).Null();
            v.RuleFor(x => x.Rating).Null();
        });

        var missing = await validator.ValidateAsync(
            Profile.Valid with { Nickname = null, Rating = null },
            CancellationToken);
        var present = await validator.ValidateAsync(
            Profile.Valid with { Nickname = "", Rating = 0 },
            CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        present.Errors.ShouldBe(
        [
            new ValidationError("Nickname", "'Nickname' must be empty.", "Null"),
            new ValidationError("Rating", "'Rating' must be empty.", "Null"),
        ]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_Passes_For_Null_Empty_And_Whitespace(string? name)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Name).Empty());

        var result = await validator.ValidateAsync(Profile.Valid with { Name = name! }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Empty_Fails_For_Text()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Name).Empty());

        var result = await validator.ValidateAsync(Profile.Valid with { Name = "a" }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must be empty.", "Empty")]);
    }

    [Fact]
    public async Task Empty_On_A_Collection_Passes_Only_Without_Items()
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Tags).Empty());

        var missing = await validator.ValidateAsync(Profile.Valid with { Tags = null! }, CancellationToken);
        var empty = await validator.ValidateAsync(Profile.Valid with { Tags = [] }, CancellationToken);
        var filled = await validator.ValidateAsync(Profile.Valid with { Tags = ["a"] }, CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        empty.ShouldBeSameAs(ValidationResult.Success);
        filled.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must be empty.", "Empty")]);
    }

    [Fact]
    public async Task Empty_On_A_Value_Passes_Only_For_The_Default()
    {
        var validator = new TestValidator<Profile>(v =>
        {
            v.RuleFor(x => x.Quantity).Empty();
            v.RuleFor(x => x.Id).Empty();
        });

        var empty = await validator.ValidateAsync(
            Profile.Valid with { Quantity = 0, Id = Guid.Empty },
            CancellationToken);
        var filled = await validator.ValidateAsync(Profile.Valid with { Quantity = 5 }, CancellationToken);

        empty.ShouldBeSameAs(ValidationResult.Success);
        filled.Errors.ShouldBe(
        [
            new ValidationError("Quantity", "'Quantity' must be empty.", "Empty"),
            new ValidationError("Id", "'Id' must be empty.", "Empty"),
        ]);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(5, false)]
    public async Task Empty_On_A_Nullable_Value_Passes_For_Null_And_The_Default(int? rating, bool isValid)
    {
        var validator = new TestValidator<Profile>(v => v.RuleFor(x => x.Rating).Empty());

        var result = await validator.ValidateAsync(Profile.Valid with { Rating = rating }, CancellationToken);

        result.IsValid.ShouldBe(isValid);
    }

    [Theory]
    [MemberData(nameof(EmptyArrays))]
    public async Task Empty_Passes_For_An_Empty_Or_Default_ImmutableArray(ImmutableArray<string> tags)
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).Empty());

        var result = await validator.ValidateAsync(new Basket(tags), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Empty_Fails_For_An_ImmutableArray_With_Items()
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).Empty());

        var result = await validator.ValidateAsync(new Basket(["a"]), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must be empty.", "Empty")]);
    }

    [Theory]
    [MemberData(nameof(MissingOrEmptyNullableArrays))]
    public async Task Empty_Passes_For_A_Missing_Empty_Or_Default_Nullable_ImmutableArray(
        ImmutableArray<string>? tags)
    {
        var validator = new TestValidator<Crate>(v => v.RuleFor(x => x.Tags).Empty());

        var result = await validator.ValidateAsync(new Crate(tags), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Empty_Fails_For_A_Nullable_ImmutableArray_With_Items()
    {
        var validator = new TestValidator<Crate>(v => v.RuleFor(x => x.Tags).Empty());

        var result = await validator.ValidateAsync(new Crate(ImmutableArray.Create("a")), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must be empty.", "Empty")]);
    }

    [Fact]
    public void Null_And_Empty_Describe_Nothing()
    {
        var validator = new TestValidator<Profile>(v =>
        {
            v.RuleFor(x => x.Nickname).Null();
            v.RuleFor(x => x.Name).Empty();
            v.RuleFor(x => x.Tags).Empty();
            v.RuleFor(x => x.Quantity).Empty();
            v.RuleFor(x => x.Rating).Empty();
        });

        validator.Describe().ShouldBeEmpty();
    }

    private sealed record Crate(ImmutableArray<string>? Tags);

    private sealed record Basket(ImmutableArray<string> Tags);

    private sealed record Profile(
        string Name,
        string? Nickname,
        int Quantity,
        int? Rating,
        Guid Id,
        IReadOnlyList<string> Tags)
    {
        public static Profile Valid { get; } = new("Bob", "Bo", 1, 1, Guid.NewGuid(), ["a"]);
    }
}

file static class RequiredRules
{
    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule) where TProperty : class
    {
        public IRuleOptions<T, TProperty> Required() =>
            rule.NotNull()
                .WithErrorCode("Required")
                .WithMessage("'{PropertyName}' is mandatory.");
    }
}
