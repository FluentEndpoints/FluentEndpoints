using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class DisplayNameTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Member_Names_Are_Split_Into_Words()
    {
        var validator = new TestValidator<Shipment>(v =>
        {
            v.RuleFor(x => x.ProductId).Must(_ => false);
            v.RuleFor(x => x.IPAddress).Must(_ => false);
            v.RuleFor(x => x.Item2Price).Must(_ => false);
            v.RuleFor(x => x.URL).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Shipment("p", "i", "2", "u"), CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(
        [
            "'Product Id' is invalid.",
            "'IP Address' is invalid.",
            "'Item2 Price' is invalid.",
            "'URL' is invalid.",
        ]);
    }

    [Fact]
    public async Task Type_Names_Are_Split_Into_Words()
    {
        var validator = new TestValidator<CreateOrderRequest>(v => v.RuleFor(x => x).Must(_ => false));

        var result = await validator.ValidateAsync(new CreateOrderRequest("n"), CancellationToken);

        result.Errors.Single().Message.ShouldBe("'Create Order Request' is invalid.");
    }

    [Fact]
    public async Task Generic_Type_Names_Drop_Their_Arity()
    {
        var validator = new TestValidator<Wrapper<int>>(v => v.RuleFor(x => x).Must(_ => false));

        var result = await validator.ValidateAsync(new Wrapper<int>(1), CancellationToken);

        result.Errors.Single().Message.ShouldBe("'Wrapper' is invalid.");
    }

    [Fact]
    public async Task Object_Level_Name_Of_A_Nullable_Type_Is_The_Underlying_Type()
    {
        var validator = new TestValidator<Slot?>(v => v.RuleFor(x => x).Must(_ => false));

        var result = await validator.ValidateAsync(new Slot(9), CancellationToken);

        result.Errors.Single().Message.ShouldBe("'Slot' is invalid.");
    }

    private sealed record Shipment(string ProductId, string IPAddress, string Item2Price, string URL);

    private sealed record CreateOrderRequest(string Name);

    private sealed record Wrapper<TValue>(TValue Value);

    private readonly record struct Slot(int Hour);
}
