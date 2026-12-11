using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class RuleOptionsTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WithMessage_And_WithErrorCode_Apply_To_The_Last_Rule()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .Must(_ => false)
                .WithMessage("Second")
                .WithErrorCode("Code2"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' is invalid."),
            new ValidationError("Name", "Second", "Code2"),
        ]);
    }

    [Fact]
    public async Task Placeholder_Is_Replaced_And_Other_Braces_Are_Kept()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithMessage("{0} {Name} {PropertyName} {\"a\":1}"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.Single().Message.ShouldBe("{0} {Name} Name {\"a\":1}");
    }

    [Fact]
    public async Task Message_Factory_Receives_The_Instance_And_The_Value()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithMessage((person, name) => $"{name} is {person.Age}"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.Single().Message.ShouldBe("Bob is 30");
    }

    [Fact]
    public async Task Factory_Message_Is_Reported_As_Given()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithMessage((_, _) => "{PropertyName} bad"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.Single().Message.ShouldBe("{PropertyName} bad");
    }

    [Fact]
    public async Task Escaped_Name_Is_Written_As_Text()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithMessage("{{PropertyName}} is {PropertyName}"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.Single().Message.ShouldBe("{PropertyName} is Name");
    }

    [Fact]
    public async Task WithName_Applies_To_The_Whole_Chain()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .Must(_ => false)
                .WithName("Full name"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["'Full name' is invalid.", "'Full name' is invalid."]);
    }

    [Fact]
    public async Task WithName_Can_Come_Before_The_Rules()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .WithName("Full name")
                .Must(_ => false));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Full name' is invalid.")]);
    }

    [Fact]
    public async Task WithName_Factory_Can_Come_Before_The_Rules()
    {
        var validator = new TestValidator<Payment>(v =>
            v.RuleFor(x => x.Amount)
                .WithName(x => x.Currency)
                .GreaterThan(0));

        var result = await validator.ValidateAsync(new Payment(0, "EUR"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Amount", "'EUR' must be greater than 0.", "GreaterThan"),
        ]);
    }

    [Fact]
    public async Task Rule_Options_Can_Follow_WithName()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithName("Full name")
                .WithMessage("{PropertyName} is bad")
                .WithErrorCode("Bad"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "Full name is bad", "Bad")]);
    }

    [Fact]
    public async Task Rule_Options_Can_Follow_StopOnFirstFailure()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .StopOnFirstFailure()
                .WithErrorCode("First")
                .Must(_ => false)
                .WithErrorCode("Second"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' is invalid.", "First")]);
    }

    [Fact]
    public async Task Must_With_Context_Sees_Instance_Path_And_Display_Name()
    {
        var person = new Person("Bob");
        (Person Instance, string Path, string Name) seen = default;
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must((_, context) =>
        {
            seen = (context.Instance, context.PropertyPath, context.DisplayName);
            return true;
        }));

        await validator.ValidateAsync(person, CancellationToken);

        seen.ShouldBe((person, "Name", "Name"));
    }

    [Fact]
    public async Task Async_Rule_In_The_Middle_Of_A_Chain_Keeps_The_Order()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name)
                .Must(_ => false)
                .WithMessage("1")
                .MustAsync(async (_, context, _) =>
                {
                    await Task.Yield();
                    return context.Instance.Age < 0;
                })
                .WithMessage("2")
                .WithErrorCode("Async")
                .Must(_ => false)
                .WithMessage("3"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "1"),
            new ValidationError("Name", "2", "Async"),
            new ValidationError("Name", "3"),
        ]);
    }

    [Fact]
    public async Task Options_After_A_Continued_Chain_Apply_To_That_Chain()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name).Must(_ => false)
                .RuleFor(x => x.Age)
                    .Must(_ => false)
                    .WithName("Years"));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' is invalid."),
            new ValidationError("Age", "'Years' is invalid."),
        ]);
    }

    [Fact]
    public void Options_Before_Any_Rule_Throw()
    {
        Should.Throw<InvalidOperationException>(() => new TestValidator<Person>(v =>
            ((IRuleOptions<Person, string>)v.RuleFor(x => x.Name)).WithMessage("No rule")));
    }

    [Fact]
    public async Task Message_Factory_Is_Not_Called_Without_A_Value()
    {
        var validator = new TestValidator<Member>(v =>
            v.RuleFor(x => x.Nickname)
                .NotNull()
                .WithMessage((x, value) => $"'{value}' has {value.Length} characters."));

        var result = await validator.ValidateAsync(new Member(null), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Nickname", "'Nickname' is required.", "NotNull")]);
    }

    [Fact]
    public async Task Text_Message_Covers_A_Missing_Value_Next_To_A_Factory()
    {
        var validator = new TestValidator<Member>(v =>
            v.RuleFor(x => x.Nickname)
                .NotEmpty()
                .WithMessage("Nickname is required.")
                .WithMessage((x, value) => $"'{value}' is blank."));

        var missing = await validator.ValidateAsync(new Member(null), CancellationToken);
        var blank = await validator.ValidateAsync(new Member("  "), CancellationToken);

        missing.Errors.Single().Message.ShouldBe("Nickname is required.");
        blank.Errors.Single().Message.ShouldBe("'  ' is blank.");
    }

    [Fact]
    public async Task WithName_Factory_Names_The_Failure()
    {
        var validator = new TestValidator<Payment>(v =>
            v.RuleFor(x => x.Amount)
                .GreaterThan(0)
                .WithName(x => $"Amount in {x.Currency}"));

        var result = await validator.ValidateAsync(new Payment(0, "EUR"), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Amount", "'Amount in EUR' must be greater than 0.", "GreaterThan"),
        ]);
    }

    [Fact]
    public async Task WithName_Factory_Runs_Only_When_A_Failure_Is_Recorded()
    {
        var calls = 0;
        var validator = new TestValidator<Payment>(v =>
            v.RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThan(100)
                .WithName(x =>
                {
                    calls++;
                    return x.Currency;
                }));

        await validator.ValidateAsync(new Payment(5, "EUR"), CancellationToken);
        var callsWhenValid = calls;
        await validator.ValidateAsync(new Payment(-1, "EUR"), CancellationToken);

        callsWhenValid.ShouldBe(0);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Computed_Name_Is_Read_Only_When_The_Text_Shows_It()
    {
        var calls = 0;
        var invalid = new Payment(0, "EUR");
        Func<Payment, string> name = x =>
        {
            calls++;
            return x.Currency;
        };
        var explicitText = new TestValidator<Payment>(v =>
            v.RuleFor(x => x.Amount)
                .GreaterThan(0)
                .WithMessage("bad")
                .WithName(name));
        var defaultText = new TestValidator<Payment>(v =>
            v.RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThan(-1)
                .WithName(name));

        await explicitText.ValidateAsync(invalid, CancellationToken);
        var afterExplicitText = calls;
        await defaultText.ValidateAsync(invalid, CancellationToken);

        afterExplicitText.ShouldBe(0);
        calls.ShouldBe(2);
    }

    [Fact]
    public async Task WithName_Factory_Sees_The_Parent_Of_Each_Item()
    {
        var validator = new TestValidator<Payment>(v =>
            v.RuleForEach(x => x.Tags)
                .NotEmpty()
                .WithName(x => $"{x.Currency} tag"));

        var result = await validator.ValidateAsync(new Payment(1, "USD", ["a", ""]), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags[1]", "'USD tag' must not be empty.", "NotEmpty")]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_Last_WithName_Wins(bool factoryLast)
    {
        var validator = new TestValidator<Payment>(v =>
        {
            var rule = v.RuleFor(x => x.Amount).GreaterThan(0);
            if (factoryLast)
            {
                rule.WithName("Text").WithName(_ => "Factory");
            }
            else
            {
                rule.WithName(_ => "Factory").WithName("Text");
            }
        });

        var result = await validator.ValidateAsync(new Payment(0, "EUR"), CancellationToken);

        result.Errors.Single().Message.ShouldBe(factoryLast
            ? "'Factory' must be greater than 0."
            : "'Text' must be greater than 0.");
    }

    private sealed record Person(string Name, int Age = 30);

    private sealed record Member(string? Nickname);

    private sealed record Payment(decimal Amount, string Currency, IReadOnlyList<string>? Tags = null);
}
