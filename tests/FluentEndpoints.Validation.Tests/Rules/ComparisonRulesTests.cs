using System.Globalization;
using System.Text.Json;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class ComparisonRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(6)]
    [InlineData(int.MaxValue)]
    public async Task GreaterThan_Accepts_Values_Above_The_Limit(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.GreaterThan(5), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MinValue)]
    public async Task GreaterThan_Rejects_The_Limit_And_Values_Below_It(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.GreaterThan(5), quantity);

        result.Errors.ShouldBe([new ValidationError("Quantity", "'Quantity' must be greater than 5.", "GreaterThan")]);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public async Task GreaterThanOrEqualTo_Accepts_The_Limit_And_Values_Above_It(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.GreaterThanOrEqualTo(5), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(int.MinValue)]
    public async Task GreaterThanOrEqualTo_Rejects_Values_Below_The_Limit(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.GreaterThanOrEqualTo(5), quantity);

        result.Errors.ShouldBe(
        [
            new ValidationError("Quantity", "'Quantity' must be greater than or equal to 5.", "GreaterThanOrEqualTo"),
        ]);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(int.MinValue)]
    public async Task LessThan_Accepts_Values_Below_The_Limit(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.LessThan(5), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public async Task LessThan_Rejects_The_Limit_And_Values_Above_It(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.LessThan(5), quantity);

        result.Errors.ShouldBe([new ValidationError("Quantity", "'Quantity' must be less than 5.", "LessThan")]);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(int.MinValue)]
    public async Task LessThanOrEqualTo_Accepts_The_Limit_And_Values_Below_It(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.LessThanOrEqualTo(5), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(int.MaxValue)]
    public async Task LessThanOrEqualTo_Rejects_Values_Above_The_Limit(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.LessThanOrEqualTo(5), quantity);

        result.Errors.ShouldBe(
        [
            new ValidationError("Quantity", "'Quantity' must be less than or equal to 5.", "LessThanOrEqualTo"),
        ]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task InclusiveBetween_Accepts_The_Bounds_And_Values_Between_Them(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.InclusiveBetween(1, 1000), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public async Task InclusiveBetween_Rejects_Values_Outside_The_Bounds(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.InclusiveBetween(1, 1000), quantity);

        result.Errors.ShouldBe(
        [
            new ValidationError("Quantity", "'Quantity' must be between 1 and 1000.", "InclusiveBetween"),
        ]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(9)]
    public async Task ExclusiveBetween_Accepts_Values_Strictly_Between_The_Bounds(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.ExclusiveBetween(1, 10), quantity);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(11)]
    public async Task ExclusiveBetween_Rejects_The_Bounds_And_Values_Outside_Them(int quantity)
    {
        var result = await ValidateQuantity(rule => rule.ExclusiveBetween(1, 10), quantity);

        result.Errors.ShouldBe(
        [
            new ValidationError("Quantity", "'Quantity' must be between 1 and 10 (exclusive).", "ExclusiveBetween"),
        ]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(6)]
    public async Task GreaterThan_On_A_Nullable_Value_Accepts_Null_And_Values_Above_The_Limit(int? rating)
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Rating).GreaterThan(5));

        var result = await validator.ValidateAsync(Order.Valid with { Rating = rating }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(3)]
    public async Task GreaterThan_On_A_Nullable_Value_Rejects_The_Limit_And_Values_Below_It(int rating)
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Rating).GreaterThan(5));

        var result = await validator.ValidateAsync(Order.Valid with { Rating = rating }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Rating", "'Rating' must be greater than 5.", "GreaterThan")]);
    }

    [Fact]
    public async Task Every_Comparison_Works_On_Nullable_Values()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Rating).GreaterThanOrEqualTo(5);
            v.RuleFor(x => x.Rating).LessThan(3);
            v.RuleFor(x => x.Rating).LessThanOrEqualTo(2);
            v.RuleFor(x => x.Rating).InclusiveBetween(4, 9);
            v.RuleFor(x => x.Rating).ExclusiveBetween(3, 9);
        });

        var missing = await validator.ValidateAsync(Order.Valid with { Rating = null }, CancellationToken);
        var outOfRange = await validator.ValidateAsync(Order.Valid with { Rating = 3 }, CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        outOfRange.Errors.Select(e => e.ErrorCode).ShouldBe(
        [
            "GreaterThanOrEqualTo",
            "LessThan",
            "LessThanOrEqualTo",
            "InclusiveBetween",
            "ExclusiveBetween",
        ]);
    }

    [Theory]
    [InlineData("2020-01-02")]
    [InlineData("2030-06-15")]
    public async Task GreaterThan_On_Dates_Accepts_Later_Dates(string shipped)
    {
        var result = await ValidateShipped(shipped);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("2020-01-01")]
    [InlineData("2019-12-31")]
    public async Task GreaterThan_On_Dates_Rejects_The_Limit_And_Earlier_Dates(string shipped)
    {
        var result = await ValidateShipped(shipped);

        result.Errors.ShouldBe(
        [
            new ValidationError("Shipped", "'Shipped' must be greater than 2020-01-01.", "GreaterThan"),
        ]);
    }

    [Fact]
    public async Task Messages_Use_The_Invariant_Culture()
    {
        var culture = CultureInfo.CurrentCulture;
        ValidationResult result;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Total).GreaterThan(0.5m));
            result = await validator.ValidateAsync(Order.Valid with { Total = 0.4m }, CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.Errors.Single().Message.ShouldBe("'Total' must be greater than 0.5.");
    }

    [Fact]
    public void Comparisons_Describe_Typed_Bounds()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .GreaterThanOrEqualTo(5)
                .LessThan(10)
                .LessThanOrEqualTo(10)
                .InclusiveBetween(1, 10)
                .ExclusiveBetween(0, 11));

        var descriptions = validator.Describe();

        descriptions.ShouldBe(
        [
            new RuleDescription("Quantity", new RangeMetadata(5, null, ExclusiveMinimum: true)),
            new RuleDescription("Quantity", new RangeMetadata(5, null)),
            new RuleDescription("Quantity", new RangeMetadata(null, 10, ExclusiveMaximum: true)),
            new RuleDescription("Quantity", new RangeMetadata(null, 10)),
            new RuleDescription("Quantity", new RangeMetadata(1, 10)),
            new RuleDescription("Quantity", new RangeMetadata(0, 11, ExclusiveMinimum: true, ExclusiveMaximum: true)),
        ]);
        ((RangeMetadata)descriptions[0].Metadata).Minimum.ShouldBeOfType<int>();
    }

    [Fact]
    public void Reversed_Ranges_Fail_When_The_Validator_Is_Built()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Order>(v => v.RuleFor(x => x.Quantity).InclusiveBetween(10, 1)))
            .ParamName.ShouldBe("to");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Order>(v => v.RuleFor(x => x.Quantity).ExclusiveBetween(10, 1)))
            .ParamName.ShouldBe("to");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Order>(v => v.RuleFor(x => x.Rating).InclusiveBetween(10, 1)))
            .ParamName.ShouldBe("to");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Order>(v => v.RuleFor(x => x.Rating).ExclusiveBetween(10, 1)))
            .ParamName.ShouldBe("to");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Label>(v => v.RuleFor(x => x.Text).InclusiveBetween("a", "B")))
            .ParamName.ShouldBe("to");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Label>(v => v.RuleFor(x => x.Text).ExclusiveBetween("a", "B")))
            .ParamName.ShouldBe("to");
        Should.NotThrow(() =>
            new TestValidator<Label>(v => v.RuleFor(x => x.Text).InclusiveBetween("B", "b")));
    }

    [Fact]
    public async Task String_Bounds_Are_Ordered_Ordinally()
    {
        var validator = new TestValidator<Label>(v => v.RuleFor(x => x.Text).InclusiveBetween("B", "a"));

        var accepted = await validator.ValidateAsync(new Label("Z"), CancellationToken);
        var rejected = await validator.ValidateAsync(new Label("b"), CancellationToken);

        accepted.ShouldBeSameAs(ValidationResult.Success);
        rejected.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task String_Bounds_Compare_Ordinally()
    {
        var culture = CultureInfo.CurrentCulture;
        var validator = new TestValidator<Label>(v => v.RuleFor(x => x.Text).GreaterThan("B"));
        ValidationResult result;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            result = await validator.ValidateAsync(new Label("a"), CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Every_String_Comparison_Is_Ordinal()
    {
        var validator = new TestValidator<Label>(v =>
        {
            v.RuleFor(x => x.Text).GreaterThanOrEqualTo("b");
            v.RuleFor(x => x.Text).LessThan("A");
            v.RuleFor(x => x.Text).LessThanOrEqualTo("A");
            v.RuleFor(x => x.Text).InclusiveBetween("B", "C");
            v.RuleFor(x => x.Text).ExclusiveBetween("B", "C");
        });

        var lower = await validator.ValidateAsync(new Label("a"), CancellationToken);
        var upper = await validator.ValidateAsync(new Label("B"), CancellationToken);

        lower.Errors.Select(e => e.ErrorCode).ShouldBe(
        [
            "GreaterThanOrEqualTo",
            "LessThan",
            "LessThanOrEqualTo",
            "InclusiveBetween",
            "ExclusiveBetween",
        ]);
        upper.Errors.Select(e => e.ErrorCode).ShouldBe(
        [
            "GreaterThanOrEqualTo",
            "LessThan",
            "LessThanOrEqualTo",
            "ExclusiveBetween",
        ]);
    }

    [Theory]
    [MemberData(nameof(DateLimits))]
    public async Task Date_And_Time_Arguments_Are_Written_In_Iso_8601(Func<Task<string>> message, string expected)
    {
        var actual = await message();

        actual.ShouldBe($"'Value' must be greater than {expected}.");
    }

    public static TheoryData<Func<Task<string>>, string> DateLimits => new()
    {
        { () => GreaterThanMessage(new DateOnly(2026, 1, 31)), "2026-01-31" },
        { () => GreaterThanMessage(new DateTime(2026, 1, 31, 12, 0, 0)), "2026-01-31T12:00:00" },
        { () => GreaterThanMessage(new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc)), "2026-01-31T00:00:00Z" },
        {
            () => GreaterThanMessage(new DateTimeOffset(2026, 1, 31, 12, 0, 0, TimeSpan.FromHours(2))),
            "2026-01-31T12:00:00+02:00"
        },
        { () => GreaterThanMessage(new TimeOnly(14, 30)), "14:30:00" },
    };

    [Fact]
    public async Task String_Ranges_Compare_Ordinally()
    {
        var culture = CultureInfo.CurrentCulture;
        var validator = new TestValidator<Label>(v =>
        {
            v.RuleFor(x => x.Text).InclusiveBetween("A", "Z");
            v.RuleFor(x => x.Text).ExclusiveBetween("A", "Z");
        });
        ValidationResult result;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            result = await validator.ValidateAsync(new Label("b"), CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.Errors.Select(e => e.ErrorCode).ShouldBe(["InclusiveBetween", "ExclusiveBetween"]);
    }

    [Theory]
    [MemberData(nameof(JsonValues))]
    public async Task Date_And_Time_Arguments_Match_System_Text_Json(Func<Task<string>> message, string json)
    {
        var actual = await message();

        actual.ShouldBe($"'Value' must be greater than {json}.");
    }

    public static TheoryData<Func<Task<string>>, string> JsonValues => new()
    {
        { () => GreaterThanMessage(new TimeOnly(14, 30, 5, 500)), Json(new TimeOnly(14, 30, 5, 500)) },
        { () => GreaterThanMessage(new TimeOnly(14, 30)), Json(new TimeOnly(14, 30)) },
        {
            () => GreaterThanMessage(new DateTime(2026, 1, 31, 12, 0, 0, 120)),
            Json(new DateTime(2026, 1, 31, 12, 0, 0, 120))
        },
        {
            () => GreaterThanMessage(new DateTime(2026, 1, 31, 12, 0, 0, 120, DateTimeKind.Utc)),
            Json(new DateTime(2026, 1, 31, 12, 0, 0, 120, DateTimeKind.Utc))
        },
        {
            () => GreaterThanMessage(new DateTimeOffset(2026, 1, 31, 12, 0, 0, 5, TimeSpan.Zero)),
            Json(new DateTimeOffset(2026, 1, 31, 12, 0, 0, 5, TimeSpan.Zero))
        },
    };

    [Fact]
    public async Task GreaterThan_Member_Rejects_Equal_Values()
    {
        var validator = new TestValidator<Period>(v => v.RuleFor(x => x.End).GreaterThan(x => x.Start));

        var result = await validator.ValidateAsync(new Period(Start: 5, End: 5), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("End", "'End' must be greater than 'Start'.", "GreaterThan")]);
    }

    [Fact]
    public async Task GreaterThan_Member_Passes_When_The_Other_Is_Null()
    {
        var validator = new TestValidator<OptionalPeriod>(v => v.RuleFor(x => x.End).GreaterThan(x => x.Start));

        var result = await validator.ValidateAsync(new OptionalPeriod(Start: null, End: 1), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Every_Member_Comparison_Works_On_Nullable_Values()
    {
        var validator = new TestValidator<OptionalPeriod>(v =>
        {
            v.RuleFor(x => x.End).GreaterThanOrEqualTo(x => x.Start);
            v.RuleFor(x => x.End).LessThan(x => x.Start);
            v.RuleFor(x => x.End).LessThanOrEqualTo(x => x.Start);
            v.RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Start);
            v.RuleFor(x => x.End).ExclusiveBetween(x => x.Start, x => x.Start);
        });

        var missing = await validator.ValidateAsync(new OptionalPeriod(Start: null, End: 3), CancellationToken);
        var below = await validator.ValidateAsync(new OptionalPeriod(Start: 5, End: 3), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        below.Errors.Select(e => e.ErrorCode).ShouldBe(
        [
            "GreaterThanOrEqualTo",
            "InclusiveBetween",
            "ExclusiveBetween",
        ]);
    }

    [Fact]
    public async Task Every_Member_Comparison_Works_On_Values()
    {
        var validator = new TestValidator<Period>(v =>
        {
            v.RuleFor(x => x.End).GreaterThanOrEqualTo(x => x.Start);
            v.RuleFor(x => x.End).LessThan(x => x.Start);
            v.RuleFor(x => x.End).LessThanOrEqualTo(x => x.Start);
        });

        var equal = await validator.ValidateAsync(new Period(Start: 5, End: 5), CancellationToken);
        var below = await validator.ValidateAsync(new Period(Start: 5, End: 3), CancellationToken);

        equal.Errors.Select(e => e.ErrorCode).ShouldBe(["LessThan"]);
        below.Errors.Select(e => e.ErrorCode).ShouldBe(["GreaterThanOrEqualTo"]);
    }

    [Fact]
    public async Task Nullable_LessThan_Member_Reports_Its_Code()
    {
        var validator = new TestValidator<OptionalPeriod>(v => v.RuleFor(x => x.End).LessThan(x => x.Start));

        var result = await validator.ValidateAsync(new OptionalPeriod(Start: 3, End: 5), CancellationToken);

        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("LessThan");
    }

    [Fact]
    public async Task String_GreaterThan_Reports_Its_Code()
    {
        var validator = new TestValidator<Label>(v => v.RuleFor(x => x.Text).GreaterThan("B"));

        var result = await validator.ValidateAsync(new Label("B"), CancellationToken);

        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("GreaterThan");
    }

    [Fact]
    public async Task String_LessThan_And_LessThanOrEqualTo_Members_Report_Their_Codes()
    {
        var validator = new TestValidator<FullName>(v =>
        {
            v.RuleFor(x => x.Last).LessThan(x => x.First);
            v.RuleFor(x => x.Last).LessThanOrEqualTo(x => x.First);
        });

        var result = await validator.ValidateAsync(new FullName(First: "A", Last: "B"), CancellationToken);

        result.Errors.Select(e => e.ErrorCode).ShouldBe(["LessThan", "LessThanOrEqualTo"]);
    }

    [Fact]
    public async Task Reference_Member_Comparisons_Pass_When_The_Other_Is_Null()
    {
        var validator = new TestValidator<Release>(v =>
            v.RuleFor(x => x.Current).GreaterThanOrEqualTo(x => x.Minimum));

        var missing = await validator.ValidateAsync(new Release(new Version(1, 0), null), CancellationToken);
        var older = await validator.ValidateAsync(new Release(new Version(1, 0), new Version(2, 0)), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        older.Errors.ShouldBe(
        [
            new ValidationError(
                "Current",
                "'Current' must be greater than or equal to 'Minimum'.",
                "GreaterThanOrEqualTo"),
        ]);
    }

    [Fact]
    public async Task String_Member_Comparisons_Are_Ordinal()
    {
        var culture = CultureInfo.CurrentCulture;
        var validator = new TestValidator<FullName>(v => v.RuleFor(x => x.Last).GreaterThan(x => x.First));
        ValidationResult result;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            result = await validator.ValidateAsync(new FullName(First: "B", Last: "a"), CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Every_String_Member_Comparison_Is_Ordinal_And_Skips_A_Null_Member()
    {
        var validator = new TestValidator<FullName>(v =>
        {
            v.RuleFor(x => x.Last).GreaterThanOrEqualTo(x => x.First);
            v.RuleFor(x => x.Last).LessThan(x => x.First);
            v.RuleFor(x => x.Last).LessThanOrEqualTo(x => x.First);
            v.RuleFor(x => x.Last).InclusiveBetween(x => x.First, x => x.First);
            v.RuleFor(x => x.Last).ExclusiveBetween(x => x.First, x => x.First);
        });

        var missing = await validator.ValidateAsync(new FullName(First: null, Last: "a"), CancellationToken);
        var upper = await validator.ValidateAsync(new FullName(First: "a", Last: "B"), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        upper.Errors.Select(e => e.ErrorCode).ShouldBe(
        [
            "GreaterThanOrEqualTo",
            "InclusiveBetween",
            "ExclusiveBetween",
        ]);
    }

    [Fact]
    public async Task InclusiveBetween_Members()
    {
        var validator = new TestValidator<Stock>(v =>
            v.RuleFor(x => x.Quantity).InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity));

        var result = await validator.ValidateAsync(new Stock(11, MinQuantity: 1, MaxQuantity: 10), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError(
                "Quantity",
                "'Quantity' must be between 'Min Quantity' and 'Max Quantity'.",
                "InclusiveBetween"),
        ]);
    }

    [Fact]
    public async Task ExclusiveBetween_Members_Exclude_The_Bounds()
    {
        var validator = new TestValidator<Stock>(v =>
            v.RuleFor(x => x.Quantity).ExclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity));

        var result = await validator.ValidateAsync(new Stock(10, MinQuantity: 1, MaxQuantity: 10), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError(
                "Quantity",
                "'Quantity' must be between 'Min Quantity' and 'Max Quantity' (exclusive).",
                "ExclusiveBetween"),
        ]);
    }

    [Fact]
    public async Task Reversed_Member_Bounds_Fail_Without_Throwing()
    {
        var validator = new TestValidator<Stock>(v =>
            v.RuleFor(x => x.Quantity).InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity));

        var result = await validator.ValidateAsync(new Stock(5, MinQuantity: 10, MaxQuantity: 1), CancellationToken);

        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("InclusiveBetween");
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(5, 3)]
    public async Task Nullable_GreaterThan_Member_Rejects_Equal_And_Smaller_Values(int start, int end)
    {
        var validator = new TestValidator<OptionalPeriod>(v => v.RuleFor(x => x.End).GreaterThan(x => x.Start));

        var result = await validator.ValidateAsync(new OptionalPeriod(start, end), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("End", "'End' must be greater than 'Start'.", "GreaterThan")]);
    }

    [Theory]
    [InlineData("b", "b")]
    [InlineData("b", "a")]
    public async Task String_GreaterThan_Member_Rejects_Equal_And_Smaller_Values(string first, string last)
    {
        var validator = new TestValidator<FullName>(v => v.RuleFor(x => x.Last).GreaterThan(x => x.First));

        var result = await validator.ValidateAsync(new FullName(first, last), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Last", "'Last' must be greater than 'First'.", "GreaterThan")]);
    }

    [Fact]
    public async Task Nullable_ExclusiveBetween_Members_Fail_On_The_Upper_Bound()
    {
        var validator = new TestValidator<OptionalStock>(v =>
            v.RuleFor(x => x.Quantity).ExclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity));

        var inside = await validator.ValidateAsync(new OptionalStock(9, 1, 10), CancellationToken);
        var upper = await validator.ValidateAsync(new OptionalStock(10, 1, 10), CancellationToken);

        inside.ShouldBeSameAs(ValidationResult.Success);
        upper.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("ExclusiveBetween");
    }

    [Fact]
    public async Task String_Between_Members_Fail_On_The_Upper_Bound()
    {
        var validator = new TestValidator<Shelf>(v =>
        {
            v.RuleFor(x => x.Code).InclusiveBetween(x => x.From, x => x.To);
            v.RuleFor(x => x.Code).ExclusiveBetween(x => x.From, x => x.To);
        });

        var inside = await validator.ValidateAsync(new Shelf("c", "a", "m"), CancellationToken);
        var upper = await validator.ValidateAsync(new Shelf("m", "a", "m"), CancellationToken);
        var above = await validator.ValidateAsync(new Shelf("n", "a", "m"), CancellationToken);

        inside.ShouldBeSameAs(ValidationResult.Success);
        upper.Errors.Select(e => e.ErrorCode).ShouldBe(["ExclusiveBetween"]);
        above.Errors.Select(e => e.ErrorCode).ShouldBe(["InclusiveBetween", "ExclusiveBetween"]);
    }

    [Fact]
    public async Task Nullable_Member_Compares_With_A_Non_Nullable_Member()
    {
        var validator = new TestValidator<Delivery>(v => v.RuleFor(x => x.Delivered).LessThanOrEqualTo(x => x.Limit));

        var missing = await validator.ValidateAsync(new Delivery(null, 5), CancellationToken);
        var over = await validator.ValidateAsync(new Delivery(6, 5), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        over.Errors.ShouldBe(
        [
            new ValidationError("Delivered", "'Delivered' must be less than or equal to 'Limit'.", "LessThanOrEqualTo"),
        ]);
    }

    [Fact]
    public async Task A_Null_Member_Bound_Leaves_The_Other_Bound()
    {
        var validator = new TestValidator<OptionalStock>(v =>
            v.RuleFor(x => x.Quantity).InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity));

        var open = await validator.ValidateAsync(new OptionalStock(50, null, null), CancellationToken);
        var above = await validator.ValidateAsync(new OptionalStock(50, null, MaxQuantity: 10), CancellationToken);

        open.ShouldBeSameAs(ValidationResult.Success);
        above.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("InclusiveBetween");
    }

    [Fact]
    public async Task Items_Compare_With_A_Parent_Member()
    {
        var validator = new TestValidator<Scoreboard>(v => v.RuleForEach(x => x.Scores).LessThanOrEqualTo(x => x.Max));

        var result = await validator.ValidateAsync(new Scoreboard(Max: 5, Scores: [3, 7, 5]), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Scores[1]", "'Scores' must be less than or equal to 'Max'.", "LessThanOrEqualTo"),
        ]);
    }

    [Fact]
    public void Nested_Comparand_Throws_At_Construction()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            new TestValidator<Booking>(v => v.RuleFor(x => x.End).GreaterThan(x => x.Period.Start)));

        exception.ParamName.ShouldBe("other");
        exception.Message.ShouldStartWith("Cannot use 'x => x.Period.Start' as a rule selector.");
    }

    [Fact]
    public void Nested_Between_Comparand_Throws_At_Construction()
    {
        var lower = Should.Throw<ArgumentException>(() =>
            new TestValidator<Booking>(v => v.RuleFor(x => x.End).InclusiveBetween(x => x.Period.Start, x => x.End)));
        var upper = Should.Throw<ArgumentException>(() =>
            new TestValidator<Booking>(v => v.RuleFor(x => x.End).ExclusiveBetween(x => x.End, x => x.Period.Start)));

        lower.ParamName.ShouldBe("fromSelector");
        upper.ParamName.ShouldBe("toSelector");
    }

    [Fact]
    public void Comparand_Without_Its_Source_Text_Throws_At_Construction()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            new TestValidator<Stock>(v => v
                .RuleFor(x => x.Quantity)
                .InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity, toExpression: null)));

        exception.ParamName.ShouldBe("toExpression");
        exception.Message.ShouldStartWith(
            "The selector's source text was not supplied; leave the toExpression argument to the compiler.");
    }

    private static string Json<TValue>(TValue value) =>
        JsonSerializer.SerializeToElement(value).GetString()!;

    private static async Task<string> GreaterThanMessage<TValue>(TValue limit)
        where TValue : IComparable<TValue>
    {
        var validator = new TestValidator<Holder<TValue>>(v => v.RuleFor(x => x.Value).GreaterThan(limit));

        var result = await validator.ValidateAsync(new Holder<TValue>(default!), CancellationToken);

        return result.Errors.Single().Message;
    }

    private sealed record Holder<TValue>(TValue Value);

    private sealed record Label(string Text);

    private sealed record Period(int Start, int End);

    private sealed record OptionalPeriod(int? Start, int? End);

    private sealed record Booking(int End, Period Period);

    private sealed record FullName(string? First, string Last);

    private sealed record Stock(int Quantity, int MinQuantity, int MaxQuantity);

    private sealed record OptionalStock(int? Quantity, int? MinQuantity, int? MaxQuantity);

    private sealed record Release(Version Current, Version? Minimum);

    private sealed record Shelf(string Code, string From, string To);

    private sealed record Delivery(int? Delivered, int Limit);

    private sealed record Scoreboard(int Max, List<int> Scores);

    private static ValueTask<ValidationResult> ValidateQuantity(
        Func<IRuleBuilder<Order, int>, IRuleOptions<Order, int>> rule,
        int quantity)
    {
        var validator = new TestValidator<Order>(v => rule(v.RuleFor(x => x.Quantity)));
        return validator.ValidateAsync(Order.Valid with { Quantity = quantity }, CancellationToken);
    }

    private static ValueTask<ValidationResult> ValidateShipped(string shipped)
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Shipped).GreaterThan(new DateOnly(2020, 1, 1)));
        var order = Order.Valid with { Shipped = DateOnly.Parse(shipped, CultureInfo.InvariantCulture) };
        return validator.ValidateAsync(order, CancellationToken);
    }

    private sealed record Order(int Quantity, int? Rating, decimal Total, DateOnly? Shipped)
    {
        public static Order Valid { get; } = new(1, 1, 1m, null);
    }
}
