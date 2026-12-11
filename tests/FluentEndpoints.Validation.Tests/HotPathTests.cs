using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

[Collection<AllocationsCollection>]
public class HotPathTests
{
    private static readonly Profile Valid = new(
        Name: "Alice",
        Email: "alice@example.com",
        Age: 30,
        HasAddress: true,
        Address: new Address("Paris"),
        Previous: [new Address("Lyon"), new Address("Nice"), new Address("Lille")]);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public void Valid_Object_Completes_Synchronously()
    {
        var pending = new ProfileValidator().ValidateAsync(Valid, CancellationToken);

        pending.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task Valid_Object_Allocates_Only_The_Call_State()
    {
        var perCall = await AllocatedPerCall(new ProfileValidator(), Valid);

        perCall.ShouldBeLessThanOrEqualTo(72);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(5)]
    public async Task Valid_Nullable_Value_Member_Without_A_Presence_Rule_Allocates_Only_The_Call_State(int? weight)
    {
        var perCall = await AllocatedPerCall(new ParcelValidator(), new Parcel(weight));

        perCall.ShouldBeLessThanOrEqualTo(72);
    }

    [Fact]
    public async Task Deep_Nesting_Under_Collection_Items_Allocates_The_Same_For_Any_Item_Count()
    {
        var validator = new CatalogValidator();

        var few = await AllocatedPerCall(validator, Catalog.WithProducts(3));
        var many = await AllocatedPerCall(validator, Catalog.WithProducts(30));

        many.ShouldBe(few);
    }

    [Fact]
    public async Task Concurrent_Nested_Calls_Keep_Their_Paths()
    {
        var validator = new OrderValidator();
        var cancellationToken = CancellationToken;

        var results = await Task.WhenAll(Enumerable.Range(0, 64).Select(call => Task.Run(
            async () => await validator.ValidateAsync(Order.WithInvalidItem(call % 4), cancellationToken),
            cancellationToken)));

        for (var call = 0; call < results.Length; call++)
        {
            results[call].Errors.Select(error => error.Path).ShouldBe([$"Items[{call % 4}].Product.Name"]);
        }
    }

    private static async Task<double> AllocatedPerCall<T>(Validator<T> validator, T instance)
    {
        var cancellationToken = CancellationToken;
        for (var i = 0; i < 10; i++)
        {
            (await validator.ValidateAsync(instance, cancellationToken)).IsValid.ShouldBeTrue();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            await validator.ValidateAsync(instance, cancellationToken);
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / 1000.0;
    }

    private sealed record OrderProduct(string Name);

    private sealed record OrderItem(OrderProduct Product);

    private sealed record Order(List<OrderItem> Items)
    {
        public static Order WithInvalidItem(int invalid) =>
            new([.. Enumerable.Range(0, 4).Select(i => new OrderItem(new OrderProduct(i == invalid ? "" : "Name")))]);
    }

    private sealed record Address(string City);

    private sealed record Profile(
        string Name,
        string Email,
        int Age,
        bool HasAddress,
        Address? Address,
        List<Address> Previous);

    private sealed record Parcel(int? Weight);

    private sealed record Supplier(string Name);

    private sealed record Product(Supplier Supplier);

    private sealed record Catalog(List<Product> Products)
    {
        public static Catalog WithProducts(int count) =>
            new([.. Enumerable.Range(0, count).Select(i => new Product(new Supplier($"Supplier {i}")))]);
    }

    private sealed class ProfileValidator : Validator<Profile>
    {
        public ProfileValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaxLength(50);
            RuleFor(x => x.Email).EmailAddress();
            RuleFor(x => x.Age).InclusiveBetween(18, 120);
            When(x => x.HasAddress, r => r.RuleFor(x => x.Address).NotNull());
            RuleFor(x => x.Address).ChildRules(address => address.RuleFor(x => x.City).NotEmpty());
            RuleForEach(x => x.Previous).ChildRules(address => address.RuleFor(x => x.City).NotEmpty());
        }
    }

    private sealed class ParcelValidator : Validator<Parcel>
    {
        public ParcelValidator() => RuleFor(x => x.Weight).GreaterThan(0);
    }

    private sealed class CatalogValidator : Validator<Catalog>
    {
        public CatalogValidator() =>
            RuleForEach(x => x.Products).ChildRules(product =>
                product.RuleFor(x => x.Supplier).ChildRules(supplier =>
                    supplier.RuleFor(x => x.Name).NotEmpty()));
    }

    private sealed class OrderValidator : Validator<Order>
    {
        public OrderValidator() =>
            RuleForEach(x => x.Items).ChildRules(item =>
                item.RuleFor(x => x.Product).ChildRules(product =>
                    product.RuleFor(x => x.Name).MustAsync(async (name, _) =>
                    {
                        await Task.Yield();
                        return name.Length > 0;
                    })));
    }
}
