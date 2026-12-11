using System.Collections.Immutable;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class NullableNarrowingTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public void RuleFor_On_A_Nullable_Value_Member_Returns_The_Narrowed_Builder()
    {
        _ = new TestValidator<Model>(v =>
        {
            var nullableInt = v.RuleFor(x => x.NullableInt);
            var nullableEnum = v.RuleFor(x => x.NullableStatus);
            var nullableDecimal = v.RuleFor(x => x.NullableAmount);
            var nullablePoint = v.RuleFor(x => x.NullablePoint);
            var nullableArray = v.RuleFor(x => x.NullableTags);
            var underlying = v.RuleFor<int>(x => x.NullableInt);
            var chained = v.RuleFor(x => x.Int)
                .GreaterThan(0)
                .RuleFor(x => x.NullableInt);
            var scoped = v.When(x => x.Flag).RuleFor(x => x.NullableInt);
            var plainInt = v.RuleFor(x => x.Int);
            var text = v.RuleFor(x => x.Text);
            var optionalText = v.RuleFor(x => x.OptionalText);
            var array = v.RuleFor(x => x.Tags);
            var escapeHatch = v.RuleFor<int?>(x => x.NullableInt);
            var stopped = v.RuleFor(x => x.NullableInt).StopOnFirstFailure();
            var named = v.RuleFor(x => x.NullableInt).WithName("N");
            var computedName = v.RuleFor(x => x.NullableInt).WithName(x => x.Text);
            v.RuleFor(x => x.Point).ChildRules(point =>
            {
                var inner = point.RuleFor(x => x.Scale);

                Exact<INullableRuleBuilder<Point, int>>(ref inner);
            });

            Exact<INullableRuleBuilder<Model, int>>(ref nullableInt);
            Exact<INullableRuleBuilder<Model, Status>>(ref nullableEnum);
            Exact<INullableRuleBuilder<Model, decimal>>(ref nullableDecimal);
            Exact<INullableRuleBuilder<Model, Point>>(ref nullablePoint);
            Exact<INullableRuleBuilder<Model, ImmutableArray<string>>>(ref nullableArray);
            Exact<INullableRuleBuilder<Model, int>>(ref underlying);
            Exact<INullableRuleBuilder<Model, int>>(ref chained);
            Exact<INullableRuleBuilder<Model, int>>(ref scoped);
            Exact<IRuleBuilder<Model, int>>(ref plainInt);
            Exact<IRuleBuilder<Model, string>>(ref text);
            Exact<IRuleBuilder<Model, string>>(ref optionalText);
            Exact<IRuleBuilder<Model, ImmutableArray<string>>>(ref array);
            Exact<IRuleBuilder<Model, int?>>(ref escapeHatch);
            Exact<INullableRuleBuilder<Model, int>>(ref stopped);
            Exact<INullableRuleBuilder<Model, int>>(ref named);
            Exact<INullableRuleBuilder<Model, int>>(ref computedName);
        });
    }

    [Fact]
    public void RuleForEach_Over_Nullable_Value_Items_Returns_The_Narrowed_Builder()
    {
        _ = new TestValidator<Model>(v =>
        {
            var list = v.RuleForEach(x => x.NullableInts);
            var array = v.RuleForEach(x => x.NullableIntArray);
            var immutable = v.RuleForEach(x => x.ImmutableNullableInts);
            var optional = v.RuleForEach(x => x.OptionalNullablePoints);
            var filtered = v.RuleForEach(x => x.NullableInts).Where(item => item > 1);
            var chained = v.RuleFor(x => x.Int)
                .GreaterThan(0)
                .RuleForEach(x => x.NullableInts);
            var plain = v.RuleForEach(x => x.Ints);
            var texts = v.RuleForEach(x => x.OptionalTexts);
            var escapeHatch = v.RuleForEach<int?>(x => x.NullableInts);

            Exact<INullableCollectionRuleBuilder<Model, int>>(ref list);
            Exact<INullableCollectionRuleBuilder<Model, int>>(ref array);
            Exact<INullableCollectionRuleBuilder<Model, int>>(ref immutable);
            Exact<INullableCollectionRuleBuilder<Model, Point>>(ref optional);
            Exact<INullableRuleBuilder<Model, int>>(ref filtered);
            Exact<INullableCollectionRuleBuilder<Model, int>>(ref chained);
            Exact<ICollectionRuleBuilder<Model, int>>(ref plain);
            Exact<ICollectionRuleBuilder<Model, string>>(ref texts);
            Exact<ICollectionRuleBuilder<Model, int?>>(ref escapeHatch);
        });
    }

    [Theory]
    [InlineData(null, "NotEmpty")]
    [InlineData(0, "NotEmpty")]
    [InlineData(5, null)]
    public async Task NotEmpty_Means_The_Same_At_Any_Position(int? rating, string? expectedCode)
    {
        var first = new TestValidator<Model>(v => v.RuleFor(x => x.NullableInt).NotEmpty());
        var afterRule = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .GreaterThan(-1)
                .NotEmpty());
        var afterOption = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .WithName("N")
                .NotEmpty());
        var model = new Model { NullableInt = rating };

        ValidationResult[] results =
        [
            await first.ValidateAsync(model, CancellationToken),
            await afterRule.ValidateAsync(model, CancellationToken),
            await afterOption.ValidateAsync(model, CancellationToken),
        ];

        foreach (var result in results)
        {
            result.Errors.Select(e => e.ErrorCode).ShouldBe(expectedCode is null ? [] : [expectedCode]);
        }

        first.Describe().ShouldBe([new RuleDescription("NullableInt", new RequiredMetadata())]);
        afterRule.Describe()
            .Select(d => d.Metadata)
            .ShouldContain(new RequiredMetadata());
        afterOption.Describe().ShouldBe([new RuleDescription("NullableInt", new RequiredMetadata())]);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(5, false)]
    public async Task Empty_Means_The_Same_At_Any_Position(int? rating, bool valid)
    {
        var first = new TestValidator<Model>(v => v.RuleFor(x => x.NullableInt).Empty());
        var afterRule = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .GreaterThan(-1)
                .Empty());
        var model = new Model { NullableInt = rating };

        var firstResult = await first.ValidateAsync(model, CancellationToken);
        var afterRuleResult = await afterRule.ValidateAsync(model, CancellationToken);

        firstResult.IsValid.ShouldBe(valid);
        afterRuleResult.IsValid.ShouldBe(valid);
        first.Describe().ShouldBeEmpty();
    }

    [Fact]
    public async Task Nullable_ImmutableArray_Keeps_The_Array_Rules_At_Any_Position()
    {
        var first = new TestValidator<Model>(v => v.RuleFor(x => x.NullableTags).NotEmpty());
        var afterRule = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableTags)
                .MaxLength(5)
                .NotEmpty());
        var empty = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableTags)
                .MaxLength(5)
                .Empty());
        var length = new TestValidator<Model>(v => v.RuleFor(x => x.NullableTags).MinLength(1));
        ImmutableArray<string>?[] tags = [null, default(ImmutableArray<string>), [], ["a"]];

        var firstCodes = await ErrorCodes(first, tags);
        var afterRuleCodes = await ErrorCodes(afterRule, tags);
        var emptyCodes = await ErrorCodes(empty, tags);
        var lengthCodes = await ErrorCodes(length, tags);

        firstCodes.ShouldBe(["NotEmpty", "NotEmpty", "NotEmpty", ""]);
        afterRuleCodes.ShouldBe(["NotEmpty", "NotEmpty", "NotEmpty", ""]);
        emptyCodes.ShouldBe(["", "", "", "Empty"]);
        lengthCodes.ShouldBe(["", "", "MinLength", ""]);
        first.Describe().ShouldBe(
        [
            new RuleDescription("NullableTags", new RequiredMetadata()),
            new RuleDescription("NullableTags", new LengthMetadata(1, null)),
        ]);
    }

    [Fact]
    public void NotEmpty_On_A_Plain_Struct_Describes_Nothing()
    {
        var validator = new TestValidator<Model>(v => v.RuleFor(x => x.Int).NotEmpty());

        var descriptions = validator.Describe();

        descriptions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Nullable_Presence_Failure_On_Null_Skips_The_Message_Factory_And_Honours_The_Cascade()
    {
        var factory = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .NotEmpty()
                .WithMessage((Model _, int value) => $"got {value}"));
        var both = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .NotNull()
                .GreaterThan(3)
                .NotEmpty());
        var stopped = new TestValidator<Model>(v =>
            v.RuleFor(x => x.NullableInt)
                .StopOnFirstFailure()
                .NotNull()
                .GreaterThan(3)
                .NotEmpty());

        var factoryMissing = await factory.ValidateAsync(new Model { NullableInt = null }, CancellationToken);
        var factoryZero = await factory.ValidateAsync(new Model { NullableInt = 0 }, CancellationToken);
        var bothMissing = await both.ValidateAsync(new Model { NullableInt = null }, CancellationToken);
        var bothZero = await both.ValidateAsync(new Model { NullableInt = 0 }, CancellationToken);
        var stoppedMissing = await stopped.ValidateAsync(new Model { NullableInt = null }, CancellationToken);

        factoryMissing.Errors.Single().Message.ShouldBe("'Nullable Int' must not be empty.");
        factoryZero.Errors.Single().Message.ShouldBe("got 0");
        bothMissing.Errors.Select(e => e.ErrorCode).ShouldBe(["NotNull", "NotEmpty"]);
        bothZero.Errors.Select(e => e.ErrorCode).ShouldBe(["GreaterThan", "NotEmpty"]);
        stoppedMissing.Errors.Select(e => e.ErrorCode).ShouldBe(["NotNull"]);
    }

    [Fact]
    public async Task Nullable_Items_Report_Null_And_Filter_Only_Values()
    {
        var validator = new TestValidator<Model>(v =>
        {
            v.RuleForEach(x => x.NullableInts)
                .NotNull()
                .GreaterThan(0);
            v.RuleForEach(x => x.NullableInts)
                .Where(item => item > 100)
                .NotNull()
                .Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Model { NullableInts = [null, 0, 5] }, CancellationToken);

        result.Errors.Select(e => (e.Path, e.ErrorCode)).ShouldBe(
        [
            ("NullableInts[0]", "NotNull"),
            ("NullableInts[1]", "GreaterThan"),
            ("NullableInts[0]", "NotNull"),
        ]);
    }

    [Fact]
    public async Task Members_Compare_With_Nullable_Members_Either_Way()
    {
        var validator = new TestValidator<Model>(v =>
        {
            v.RuleFor(x => x.Int).GreaterThan(x => x.NullableInt);
            v.RuleFor(x => x.Int).Equal(x => x.OtherNullableInt);
            v.RuleFor(x => x.Int).NotEqual(x => x.OtherNullableInt);
            v.RuleFor(x => x.NullableInt).Equal(x => x.Int);
        });

        var missing = await validator.ValidateAsync(new Model { Int = 1 }, CancellationToken);
        var present = await validator.ValidateAsync(
            new Model { Int = 1, NullableInt = 1, OtherNullableInt = 1 },
            CancellationToken);

        missing.Errors.Select(e => (e.Path, e.ErrorCode)).ShouldBe([("Int", "Equal")]);
        present.Errors.Select(e => (e.Path, e.ErrorCode)).ShouldBe([("Int", "GreaterThan"), ("Int", "NotEqual")]);
    }

    [Fact]
    public async Task Default_On_A_Narrowed_Member_Is_The_Default_Of_The_Value_Type()
    {
        var validator = new TestValidator<Model>(v => v.RuleFor(x => x.NullableInt).Equal(default));

        var one = await validator.ValidateAsync(new Model { NullableInt = 1 }, CancellationToken);
        var zero = await validator.ValidateAsync(new Model { NullableInt = 0 }, CancellationToken);
        var missing = await validator.ValidateAsync(new Model { NullableInt = null }, CancellationToken);

        one.Errors.ShouldBe([new ValidationError("NullableInt", "'Nullable Int' must be equal to '0'.", "Equal")]);
        zero.ShouldBeSameAs(ValidationResult.Success);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Generic_SetValidator_Nests_A_Nullable_Struct()
    {
        var validator = new TestValidator<Model>(v =>
        {
            v.RuleFor(x => x.NullablePoint).SetValidator(new PointValidator());
            v.RuleFor(x => x.NullablePoint).SetValidator<PointValidator>();
            v.RuleForEach(x => x.OptionalNullablePoints).SetValidator<PointValidator>();
        });
        var model = new Model
        {
            NullablePoint = new Point(0, null),
            OptionalNullablePoints = [null, new Point(0, null)],
        };

        var result = await validator.ValidateAsync(model, CancellationToken);
        var missing = await validator.ValidateAsync(new Model(), CancellationToken);

        result.Errors
            .Select(e => e.Path)
            .ShouldBe(["NullablePoint.X", "NullablePoint.X", "OptionalNullablePoints[1].X"]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, false)]
    [InlineData(5, true)]
    public async Task Escape_Hatch_Keeps_The_Nullable_Type(int? rating, bool valid)
    {
        var validator = new TestValidator<Model>(rules => rules
            .RuleFor<int?>(x => x.NullableInt)
            .Must(v => v.HasValue && v > 0));

        var result = await validator.ValidateAsync(new Model { NullableInt = rating }, CancellationToken);

        result.IsValid.ShouldBe(valid);
    }

    private static void Exact<TExpected>(ref TExpected value)
    {
    }

    private static async Task<string[]> ErrorCodes(TestValidator<Model> validator, ImmutableArray<string>?[] tags)
    {
        var codes = new string[tags.Length];
        for (var i = 0; i < tags.Length; i++)
        {
            var result = await validator.ValidateAsync(new Model { NullableTags = tags[i] }, CancellationToken);
            codes[i] = string.Join(",", result.Errors.Select(e => e.ErrorCode));
        }

        return codes;
    }

    private enum Status
    {
        Open,
    }

    private readonly record struct Point(int X, int? Scale);

    private sealed class PointValidator : Validator<Point>
    {
        public PointValidator() => RuleFor(x => x.X).GreaterThan(0);
    }

    private sealed record Model
    {
        public int Int { get; init; }

        public int? NullableInt { get; init; }

        public int? OtherNullableInt { get; init; }

        public string Text { get; init; } = "";

        public string? OptionalText { get; init; }

        public bool Flag { get; init; }

        public Status? NullableStatus { get; init; }

        public decimal? NullableAmount { get; init; }

        public Point Point { get; init; }

        public Point? NullablePoint { get; init; }

        public ImmutableArray<string> Tags { get; init; }

        public ImmutableArray<string>? NullableTags { get; init; }

        public List<int?> NullableInts { get; init; } = [];

        public List<int> Ints { get; init; } = [];

        public List<string?> OptionalTexts { get; init; } = [];

        public int?[] NullableIntArray { get; init; } = [];

        public ImmutableArray<int?> ImmutableNullableInts { get; init; } = [];

        public IReadOnlyList<Point?>? OptionalNullablePoints { get; init; }
    }
}
