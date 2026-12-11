using System.Globalization;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class MessageTemplateTests
{
    private static readonly Order Invalid = new("pen", 0, 0m, new DateOnly(2026, 1, 1));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("{PropertyName}", "Quantity")]
    [InlineData("{limit}", "5")]
    [InlineData("{limit:N2}", "5.00")]
    [InlineData("{{PropertyName}}", "{PropertyName}")]
    [InlineData("{{limit}}", "{limit}")]
    [InlineData("{{limit:N2}}", "{limit:N2}")]
    [InlineData("{0}", "{0}")]
    [InlineData("{Name}", "{Name}")]
    [InlineData("{limt}", "{limt}")]
    [InlineData("{Limit}", "{Limit}")]
    [InlineData("{limit,5}", "{limit,5}")]
    [InlineData("{PropertyName:x}", "{PropertyName:x}")]
    [InlineData("{}", "{}")]
    [InlineData("{\"a\":{\"b\":1}}", "{\"a\":{\"b\":1}}")]
    [InlineData("{{x}}", "{{x}}")]
    [InlineData("{{", "{{")]
    [InlineData("}}", "}}")]
    [InlineData("{", "{")]
    [InlineData(
        "{PropertyName} > {limit:N2}; {{limit}} {{PropertyName}} {0} {Name} {\"a\":{\"b\":1}} {limit,5} {{x}} {",
        "Quantity > 5.00; {limit} {PropertyName} {0} {Name} {\"a\":{\"b\":1}} {limit,5} {{x}} {")]
    public async Task Template_Writes_Its_Placeholders_And_Keeps_Everything_Else(string template, string expected)
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage(template));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe(expected);
    }

    [Fact]
    public async Task Explicit_Text_Shows_A_Rule_Argument()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage("{PropertyName} must exceed {limit}"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Quantity", "Quantity must exceed 5", "GreaterThan")]);
    }

    [Fact]
    public async Task Default_Text_Follows_The_Same_Template()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithDefaultMessage("{PropertyName} > {limit:N2}; {{limit}} {0} {"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Quantity", "Quantity > 5.00; {limit} {0} {", "GreaterThan")]);
    }

    [Fact]
    public async Task Placeholder_Keys_Drop_Whitespace_And_The_Verbatim_Prefix()
    {
        var options = new Limits(10);
        var @class = "A";
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{ options . Max } {@class}")
                .WithMessage("{options.Max}|{class}|{@class}"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("10|A|{@class}");
    }

    [Fact]
    public async Task Placeholder_That_Is_Not_A_Name_Keeps_Its_Expression_As_The_Key()
    {
        var limit = 5;
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{limit * 2}")
                .WithMessage("{limit*2} {limit * 2}"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("10 {limit * 2}");
    }

    [Fact]
    public async Task The_First_Of_Two_Placeholders_With_One_Key_Wins()
    {
        var limit = 5;
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{limit} {limit:N1}")
                .WithMessage("{limit}"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("5");
    }

    [Fact]
    public async Task A_Null_Expression_Is_The_Empty_Key_Not_The_Display_Name()
    {
        var message = new RuleMessage(8, 1);
        message.AppendLiteral("must be ");
        message.AppendFormatted(5, null, null);
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(ctx => message));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("must be 5");
    }

    [Fact]
    public async Task Name_Key_Never_Reads_A_Value()
    {
        var PropertyName = 7;
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{PropertyName}")
                .WithMessage("{PropertyName} {PropertyName:N1}"));

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("Quantity {PropertyName:N1}");
    }

    [Fact]
    public async Task Format_The_Value_Rejects_Keeps_The_Placeholder_As_Written()
    {
        var limit = 5;
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage("'{PropertyName}' > {limit:Q}");
            v.RuleFor(x => x.Amount)
                .GreaterThan(1m)
                .WithMessage("{limit:X} {limit:N1}");
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' > {limit:Q} {limit:N1}");
        });

        var first = await validator.ValidateAsync(Invalid, CancellationToken);
        var second = await validator.ValidateAsync(Invalid, CancellationToken);

        first.Errors
            .Select(e => e.Message)
            .ShouldBe(["'Quantity' > {limit:Q}", "{limit:X} 1.0", "'Quantity' > {limit:Q} 5.0"]);
        second.Errors.ShouldBe(first.Errors);
    }

    [Fact]
    public async Task Format_Precision_Above_99_Keeps_The_Placeholder_As_Written()
    {
        var limit = 5;
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage(
                    "{limit:D100} {limit:D0100} {limit:N1000000000} {limit:D100\0} {limit:N1000000000\0} {limit:N2}");
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{limit:D100} {limit:E999999999}");
        });

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors
            .Select(e => e.Message)
            .ShouldBe(
            [
                "{limit:D100} {limit:D0100} {limit:N1000000000} {limit:D100\0} {limit:N1000000000\0} 5.00",
                "{limit:D100} {limit:E999999999}",
            ]);
    }

    [Fact]
    public async Task Format_Precision_Up_To_99_Is_Applied()
    {
        var limit = 5;
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage("{limit:D99}|{limit:D099}|{limit:N2}");
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{limit:D99}");
        });
        var digits = new string('0', 98) + "5";

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors
            .Select(e => e.Message)
            .ShouldBe([$"{digits}|{digits}|5.00", digits]);
    }

    [Fact]
    public async Task Explicit_Text_Without_Keys_Does_Not_Run_The_Default_Message()
    {
        var calls = 0;
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Quantity)
                .Must(_ => false)
                .WithDefaultMessage(ctx =>
                {
                    calls++;
                    return $"'{ctx.PropertyName}' must be odd.";
                })
                .WithMessage("bad"));

        var first = await validator.ValidateAsync(Invalid, CancellationToken);
        var second = await validator.ValidateAsync(Invalid, CancellationToken);

        first.Errors.Single().Message.ShouldBe("bad");
        second.Errors.Single().Message.ShouldBe("bad");
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task Arguments_Are_Written_In_The_Invariant_Culture_Under_Any_Current_Culture()
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Amount).GreaterThan(1234.5m);
            v.RuleFor(x => x.Amount)
                .GreaterThan(1234.5m)
                .WithMessage("{limit:N1}");
            v.RuleFor(x => x.Date).GreaterThan(new DateOnly(2026, 1, 31));
        });
        ValidationResult result;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            result = await validator.ValidateAsync(Invalid, CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }

        result.Errors
            .Select(e => e.Message)
            .ShouldBe(
            [
                "'Amount' must be greater than 1234.5.",
                "1,234.5",
                "'Date' must be greater than 2026-01-31.",
            ]);
    }

    [Fact]
    public async Task Argument_Values_Are_Written_As_Given()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Name).Equal("{PropertyName}");
            v.RuleFor(x => x.Name)
                .Equal("{{PropertyName}} {value}")
                .WithMessage("{value} | {PropertyName}");
        });

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors
            .Select(e => e.Message)
            .ShouldBe(["'Name' must be equal to '{PropertyName}'.", "{{PropertyName}} {value} | Name"]);
    }

    private sealed record Order(string Name, int Quantity, decimal Amount, DateOnly Date);

    private sealed record Limits(int Max);
}
