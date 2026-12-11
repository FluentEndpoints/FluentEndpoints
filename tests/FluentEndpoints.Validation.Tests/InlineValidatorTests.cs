using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class InlineValidatorTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Inline_Validator_Validates()
    {
        var validator = new InlineValidator<Order>(r => r.RuleFor(x => x.Name).NotEmpty());

        var result = await validator.ValidateAsync(new Order("", 1), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Inline_Validator_Passes_A_Valid_Object()
    {
        var validator = new InlineValidator<Order>(r => r.RuleFor(x => x.Name).NotEmpty());

        var result = await validator.ValidateAsync(new Order("a", 1), CancellationToken);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task Inline_Validator_Runs_The_Delegate_Once()
    {
        var calls = 0;
        var validator = new InlineValidator<Order>(r =>
        {
            calls++;
            r.RuleFor(x => x.Name).NotEmpty();
        });

        await validator.ValidateAsync(new Order("", 1), CancellationToken);
        await validator.ValidateAsync(new Order("", 1), CancellationToken);

        calls.ShouldBe(1);
    }

    [Fact]
    public void Inline_Validator_Rejects_A_Null_Delegate()
    {
        Should.Throw<ArgumentNullException>(() => new InlineValidator<Order>(null!));
    }

    [Fact]
    public async Task Inline_Validator_Supports_Collections_And_Includes()
    {
        var included = new InlineValidator<Order>(r => r.RuleFor(x => x.Quantity).GreaterThan(0));
        var validator = new InlineValidator<Order>(r =>
        {
            r.Include(included);
            r.RuleForEach(x => x.Tags).NotEmpty();
        });

        var result = await validator.ValidateAsync(new Order("a", 0, ["x", ""]), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Quantity", "Tags[1]"]);
    }

    [Fact]
    public async Task Inline_Validator_Is_Describable_And_Reusable_As_A_Child_Validator()
    {
        var address = new InlineValidator<Address>(r => r.RuleFor(x => x.City).NotEmpty());
        var validator = new InlineValidator<Customer>(r => r.RuleFor(x => x.Home).SetValidator(address));

        var result = await validator.ValidateAsync(new Customer(new Address("")), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Home.City", "'City' must not be empty.", "NotEmpty")]);
        address.Describe().ShouldBe(
        [
            new RuleDescription("City", new RequiredMetadata()),
            new RuleDescription("City", new LengthMetadata(1, null)),
        ]);
    }

    private sealed record Order(string Name, int Quantity, List<string>? Tags = null);

    private sealed record Address(string City);

    private sealed record Customer(Address Home);
}
