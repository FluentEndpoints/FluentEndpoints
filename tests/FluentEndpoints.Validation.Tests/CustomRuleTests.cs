using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class CustomRuleTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Custom_Adds_Several_Failures_At_The_Current_Path()
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Note).Custom((_, context) =>
        {
            context.AddFailure("first", "A");
            context.AddFailure("second", "B");
        }));

        var result = await validator.ValidateAsync(Order.Valid, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Note", "first", "A"),
            new ValidationError("Note", "second", "B"),
        ]);
    }

    [Fact]
    public async Task Failure_Paths_Are_Relative_To_The_Current_Property()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Line).Custom((_, context) => context.AddFailure("bad", "C", "ProductId"));
            v.RuleFor(x => x.Lines).Custom((_, context) => context.AddFailure("dup", null, "[2].ProductId"));
        });

        var result = await validator.ValidateAsync(Order.Valid, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Line.ProductId", "bad", "C"),
            new ValidationError("Lines[2].ProductId", "dup"),
        ]);
    }

    [Fact]
    public async Task Object_Level_Custom_Rule_Reports_At_A_Member()
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x).Custom((order, context) =>
        {
            if (order.Email is null && order.Phone is null)
            {
                context.AddFailure("Either email or phone is required.", "ContactRequired", "Email");
            }
        }));

        var result = await validator.ValidateAsync(Order.Valid with { Email = null, Phone = null }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Email", "Either email or phone is required.", "ContactRequired")]);
    }

    [Fact]
    public async Task AddFailure_Reports_Its_Text_As_Given()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Note).Custom((_, context) => context.AddFailure("'{PropertyName}' is odd.")));

        var result = await validator.ValidateAsync(Order.Valid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("'{PropertyName}' is odd.");
    }

    [Fact]
    public async Task CustomAsync_Keeps_Declaration_Order()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Note)
                .Must(_ => false)
                .WithMessage("1")
                .CustomAsync(async (_, context, _) =>
                {
                    await Task.Yield();
                    context.AddFailure("2");
                })
                .Must(_ => false)
                .WithMessage("3"));

        var result = await validator.ValidateAsync(Order.Valid, CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["1", "2", "3"]);
    }

    [Fact]
    public async Task Custom_Is_Skipped_On_Null()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Email).Custom((_, _) => throw new InvalidOperationException()));

        var result = await validator.ValidateAsync(Order.Valid with { Email = null }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Custom_Failure_Stops_The_Chain_When_Asked()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Note)
                .Custom((_, context) => context.AddFailure("custom"))
                .Must(_ => throw new InvalidOperationException())
                .StopOnFirstFailure());

        var result = await validator.ValidateAsync(Order.Valid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Note", "custom")]);
    }

    private sealed record Line(string ProductId);

    private sealed record Order(Line Line, List<Line> Lines, string? Email, string? Phone, string Note)
    {
        public static Order Valid { get; } = new(new Line("p"), [new Line("p")], "a@b.c", null, "note");
    }
}
