using System.Text.RegularExpressions;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public partial class SpecExampleTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Valid_Request_Passes()
    {
        var validator = new CreateOrderValidator();
        var request = RequestShippedTo(new Address("PL", "Warsaw", "00-950"));

        var result = await validator.WithServices(Services("Existing")).ValidateAsync(request, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Invalid_Request_Reports_Every_Failure_In_Declaration_Order()
    {
        var validator = new CreateOrderValidator();
        var request = new CreateOrderRequest(
            Name: "",
            Quantity: 0,
            Items: [new OrderItem("", 0m)],
            Shipping: null,
            Billing: null,
            IsInternational: false);

        var result = await validator.WithServices(Services("")).ValidateAsync(request, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Quantity", "'Quantity' must be between 1 and 1000.", "InclusiveBetween"),
            new ValidationError("Items[0].ProductId", "'Product Id' must not be empty.", "NotEmpty"),
            new ValidationError("Items[0].Price", "'Price' must be greater than 0.", "GreaterThan"),
            new ValidationError("Shipping", "'Shipping' is required.", "NotNull"),
            new ValidationError("Name", "An order with this name already exists.", "DuplicateName"),
        ]);
    }

    [Fact]
    public async Task Polish_Zip_Format_Is_Enforced_For_Poland()
    {
        var validator = new CreateOrderValidator();
        var request = RequestShippedTo(new Address("PL", "Warsaw", "123"));

        var result = await validator.WithServices(Services("Existing")).ValidateAsync(request, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Shipping.Zip", "'Zip' is not in the correct format.", "Matches"),
        ]);
    }

    [Fact]
    public async Task Polish_Zip_Format_Is_Not_Enforced_Elsewhere()
    {
        var validator = new CreateOrderValidator();
        var request = RequestShippedTo(new Address("US", "Boston", "123"));

        var result = await validator.WithServices(Services("Existing")).ValidateAsync(request, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    private static CreateOrderRequest RequestShippedTo(Address shipping) => new(
        Name: "New",
        Quantity: 2,
        Items: [new OrderItem("p1", 10m)],
        Shipping: shipping,
        Billing: null,
        IsInternational: false);

    private static ServiceProviderStub Services(params string[] takenNames) =>
        new(new OrderRepositoryStub(takenNames));

    private sealed record CreateOrderRequest(
        string Name,
        int Quantity,
        List<OrderItem> Items,
        Address? Shipping,
        Address? Billing,
        bool IsInternational);

    private sealed record OrderItem(string ProductId, decimal Price);

    private sealed record Address(string Country, string City, string Zip);

    private interface IOrderRepository
    {
        ValueTask<bool> IsNameAvailableAsync(string name, CancellationToken cancellationToken);
    }

    private sealed class OrderRepositoryStub(params string[] takenNames) : IOrderRepository
    {
        public ValueTask<bool> IsNameAvailableAsync(string name, CancellationToken cancellationToken) =>
            ValueTask.FromResult(!takenNames.Contains(name));
    }

    private sealed class CreateOrderValidator : Validator<CreateOrderRequest>
    {
        public CreateOrderValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaxLength(100);

            RuleFor(x => x.Quantity).InclusiveBetween(1, 1000);

            RuleFor(x => x.Items)
                .NotEmpty()
                .MaxLength(50);

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId).NotEmpty();
                item.RuleFor(i => i.Price).GreaterThan(0);
            });

            RuleFor(x => x.Shipping)
                .NotNull()
                .SetValidator<AddressValidator>();

            When(x => x.IsInternational)
                .RuleFor(x => x.Billing)
                    .NotNull()
                    .SetValidator<InternationalAddressValidator>();

            RuleFor(x => x.Name)
                .MustAsync((string name, IOrderRepository orders, CancellationToken ct) =>
                    orders.IsNameAvailableAsync(name, ct))
                .WithMessage("An order with this name already exists.")
                .WithErrorCode("DuplicateName");
        }
    }

    private sealed class AddressValidator : Validator<Address>
    {
        public AddressValidator()
        {
            RuleFor(x => x.City)
                .NotEmpty()
                .MaxLength(50);

            When(x => x.Country == "PL").Include<PolishAddressRules>();
            When(x => x.Country == "DE").Include<GermanAddressRules>();
        }
    }

    private sealed partial class PolishAddressRules : Validator<Address>
    {
        public PolishAddressRules() => RuleFor(x => x.Zip).Matches(Zip());

        [GeneratedRegex(@"^\d{2}-\d{3}$")]
        private static partial Regex Zip();
    }

    private sealed class GermanAddressRules : Validator<Address>
    {
        public GermanAddressRules() => RuleFor(x => x.Zip).Length(5, 5);
    }

    private sealed class InternationalAddressValidator : Validator<Address>
    {
        public InternationalAddressValidator() => RuleFor(x => x.Country).NotEmpty();
    }
}
