using System.Globalization;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class DefaultMessageTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Default_Message_Is_Built_Only_On_Failure()
    {
        var calls = 0;
        var length = 8;
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Sku)
                .Must(value => value.Length == 8)
                .WithDefaultMessage(ctx =>
                {
                    calls++;
                    return $"'{ctx.PropertyName}' must have {length} characters.";
                }));

        var valid = await validator.ValidateAsync(new Product("ABCD1234"), CancellationToken);
        var callsWhenValid = calls;
        var invalid = await validator.ValidateAsync(new Product("abc"), CancellationToken);
        var invalidAgain = await validator.ValidateAsync(new Product("xyz"), CancellationToken);

        valid.IsValid.ShouldBeTrue();
        callsWhenValid.ShouldBe(0);
        invalid.Errors.ShouldBe([new ValidationError("Sku", "'Sku' must have 8 characters.")]);
        invalidAgain.Errors.ShouldBe([new ValidationError("Sku", "'Sku' must have 8 characters.")]);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Explicit_Message_Wins_Over_The_Default()
    {
        var validator = new TestValidator<Product>(v =>
        {
            v.RuleFor(x => x.Number)
                .GreaterThan(5)
                .WithMessage("custom");
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithMessage("custom")
                .WithDefaultMessage("default");
        });

        var result = await validator.ValidateAsync(new Product("abc"), CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["custom", "custom"]);
    }

    [Fact]
    public async Task The_Last_Default_Wins()
    {
        var count = 1;
        var validator = new TestValidator<Product>(v =>
        {
            v.RuleFor(x => x.Sku)
                .NotEmpty()
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' needs {count} character.");
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"function {count}")
                .WithDefaultMessage("text");
        });

        var result = await validator.ValidateAsync(new Product(""), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Sku", "'Sku' needs 1 character.", "NotEmpty"),
            new ValidationError("Number", "text"),
        ]);
    }

    [Fact]
    public async Task Explicit_Factory_Wins_Over_The_Default()
    {
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Number)
                .GreaterThan(5)
                .WithMessage((_, value) => $"got {value}"));

        var result = await validator.ValidateAsync(new Product("abc"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Number", "got 3", "GreaterThan")]);
    }

    [Fact]
    public async Task Default_Text_Without_Arguments()
    {
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Number)
                .Must(value => value % 2 == 0)
                .WithDefaultMessage("'{PropertyName}' is odd."));

        var result = await validator.ValidateAsync(new Product("abc"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Number", "'Number' is odd.")]);
    }

    [Fact]
    public async Task Arguments_Use_RuleArgument_Format()
    {
        var date = new DateTime(2026, 1, 31, 12, 0, 0);
        string? text = null;
        var validator = new TestValidator<Product>(v =>
        {
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{date}");
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"[{text}]");
        });

        var result = await validator.ValidateAsync(new Product("abc"), CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["2026-01-31T12:00:00", "[]"]);
    }

    [Fact]
    public async Task Format_Specifiers_Use_The_Invariant_Culture()
    {
        var culture = CultureInfo.CurrentCulture;
        var value = 1234.5m;
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => $"{value:N1}"));
        ValidationResult result;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            result = await validator.ValidateAsync(new Product("abc"), CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.Errors.Single().Message.ShouldBe("1,234.5");
    }

    [Fact]
    public async Task WithDefaultMessage_Refuses_Changes_After_The_First_Run()
    {
        IRuleOptions<Product, string> options = null!;
        var validator = new TestValidator<Product>(v => options = v.RuleFor(x => x.Sku).Must(_ => true));
        await validator.ValidateAsync(new Product("abc"), CancellationToken);

        var text = Should.Throw<InvalidOperationException>(() => options.WithDefaultMessage("x"));
        var function = Should.Throw<InvalidOperationException>(
            () => options.WithDefaultMessage(static ctx => $"'{ctx.PropertyName}'"));

        text.Message.ShouldBe(ExpectedMessages.Frozen);
        function.Message.ShouldBe(ExpectedMessages.Frozen);
    }

    [Fact]
    public void WithDefaultMessage_Rejects_Null()
    {
        var text = Should.Throw<ArgumentNullException>(() => new TestValidator<Product>(v =>
            v.RuleFor(x => x.Sku)
                .Must(_ => true)
                .WithDefaultMessage((string)null!)));
        var function = Should.Throw<ArgumentNullException>(() => new TestValidator<Product>(v =>
            v.RuleFor(x => x.Sku)
                .Must(_ => true)
                .WithDefaultMessage((Func<RuleMessageContext, RuleMessage>)null!)));

        text.ParamName.ShouldBe("message");
        function.ParamName.ShouldBe("message");
    }

    [Fact]
    public async Task Default_Message_That_Returns_Null_Falls_Back_To_The_Generic_Text()
    {
        var validator = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => null!)
                .WithMessage("{limit}"));
        var fallback = new TestValidator<Product>(v =>
            v.RuleFor(x => x.Number)
                .Must(_ => false)
                .WithDefaultMessage(_ => null!));

        var explicitText = await validator.ValidateAsync(new Product("abc"), CancellationToken);
        var defaultText = await fallback.ValidateAsync(new Product("abc"), CancellationToken);

        explicitText.Errors.Single().Message.ShouldBe("{limit}");
        defaultText.Errors.Single().Message.ShouldBe("'Number' is invalid.");
    }

    private sealed record Product(string Sku, int Number = 3);
}
