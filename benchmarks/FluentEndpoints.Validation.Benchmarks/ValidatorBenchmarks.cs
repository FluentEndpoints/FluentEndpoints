using BenchmarkDotNet.Attributes;

namespace FluentEndpoints.Validation.Benchmarks;

[MemoryDiagnoser]
public class ValidatorBenchmarks
{
    private readonly OrderValidator _sync = new();
    private readonly IValidator<Order> _withProvider = new OrderValidator().WithServices(new ProviderServices());
    private readonly ComputedNameOrderValidator _computedName = new();
    private readonly IValidator<Order> _withServices =
        new ServiceOrderValidator().WithServices(new Services(new Catalog()));
    private readonly AwaitingOrderValidator _awaiting = new();
    private readonly PointValidator _struct = new();
    private readonly ShippedOrderValidator _nested = new();
    private readonly SearchFilterValidator _nullable = new();
    private readonly IncludingOrderValidator _included = new();

    private readonly Order _valid = new(
        Name: "Order 42",
        Email: "buyer@example.com",
        Quantity: 3,
        Items: [new Item("p1", 10m), new Item("p2", 20m), new Item("p3", 30m)],
        Shipping: new Address("PL", "Warsaw", "00-950"),
        IsGift: true,
        GiftMessage: "Enjoy");

    private readonly Order _invalid = new(
        Name: "",
        Email: "buyer",
        Quantity: 0,
        Items: [new Item("", 10m), new Item("p2", 0m)],
        Shipping: new Address("PL", "", "00-950"),
        IsGift: true,
        GiftMessage: null);

    private readonly Point _point = new(3, 4);

    private readonly ShippedOrder _shipped = new(
        Name: "Order 42",
        Shipping: new Shipment("Warsaw", new Geo(52.2, 21.0)));

    private readonly SearchFilter _validFilter = new(
        MinPrice: 10,
        MaxPrice: null,
        Discount: 0.25m,
        From: new DateOnly(2026, 1, 1),
        Ratings: [5, null, 3, 4, null]);

    private readonly SearchFilter _invalidFilter = new(
        MinPrice: -1,
        MaxPrice: 0,
        Discount: 2m,
        From: null,
        Ratings: [5, 9, null, 0]);

    [Benchmark(Baseline = true)]
    public ValueTask<ValidationResult> Valid() => _sync.ValidateAsync(_valid);

    [Benchmark]
    public ValueTask<ValidationResult> Invalid() => _sync.ValidateAsync(_invalid);

    [Benchmark]
    public ValueTask<ValidationResult> InvalidWithProvider() => _withProvider.ValidateAsync(_invalid);

    [Benchmark]
    public ValueTask<ValidationResult> InvalidComputedName() => _computedName.ValidateAsync(_invalid);

    [Benchmark]
    public ValueTask<ValidationResult> ValidWithServices() => _withServices.ValidateAsync(_valid);

    [Benchmark]
    public ValueTask<ValidationResult> ValidWithAwaitingRule() => _awaiting.ValidateAsync(_valid);

    [Benchmark]
    public ValueTask<ValidationResult> ValidStruct() => _struct.ValidateAsync(_point);

    [Benchmark]
    public ValueTask<ValidationResult> ValidNested() => _nested.ValidateAsync(_shipped);

    [Benchmark]
    public ValueTask<ValidationResult> ValidNullable() => _nullable.ValidateAsync(_validFilter);

    [Benchmark]
    public ValueTask<ValidationResult> InvalidNullable() => _nullable.ValidateAsync(_invalidFilter);

    [Benchmark]
    public ValueTask<ValidationResult> ValidIncluded() => _included.ValidateAsync(_valid);

    private sealed record Order(
        string Name,
        string Email,
        int Quantity,
        List<Item> Items,
        Address? Shipping,
        bool IsGift,
        string? GiftMessage);

    private sealed record SearchFilter(
        int? MinPrice,
        int? MaxPrice,
        decimal? Discount,
        DateOnly? From,
        List<int?> Ratings);

    private sealed record Item(string ProductId, decimal Price);

    private sealed record Address(string Country, string City, string Zip);

    private readonly record struct Point(int X, int Y);

    private sealed record ShippedOrder(string Name, Shipment Shipping);

    private sealed record Shipment(string City, Geo Geo);

    private sealed record Geo(double Latitude, double Longitude);

    private interface ICatalog
    {
        bool Exists(string productId);

        ValueTask<bool> IsAvailableAsync(string productId, CancellationToken cancellationToken);
    }

    private sealed class Catalog : ICatalog
    {
        public bool Exists(string productId) => productId.Length > 0;

        public ValueTask<bool> IsAvailableAsync(string productId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(true);
    }

    private sealed class Services(ICatalog catalog) : IServiceProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(ICatalog) ? catalog : null;
    }

    private sealed class ProviderServices : IServiceProvider, IValidationMessageProvider
    {
        public object? GetService(Type serviceType) => serviceType == typeof(IValidationMessageProvider) ? this : null;

        public string? GetMessage(string errorCode) => errorCode switch
        {
            "NotEmpty" => "'{PropertyName}' darf nicht leer sein.",
            "EmailAddress" => "'{PropertyName}' ist keine gültige E-Mail-Adresse.",
            "InclusiveBetween" => "'{PropertyName}' muss zwischen {from} und {to} liegen.",
            "GreaterThan" => "'{PropertyName}' muss größer als {limit} sein.",
            _ => null,
        };
    }

    private sealed class ComputedNameOrderValidator : Validator<Order>
    {
        public ComputedNameOrderValidator()
        {
            RuleFor(x => x.Name)
                .WithName(order => $"Name of {order.Email}")
                .NotEmpty()
                .MaxLength(100);

            RuleFor(x => x.Email)
                .WithName(order => $"Email of {order.Quantity}")
                .EmailAddress();

            RuleFor(x => x.Quantity)
                .WithName(order => $"Quantity of {order.Email}")
                .InclusiveBetween(1, 1000);

            RuleFor(x => x.Items)
                .NotEmpty()
                .MaxLength(50);

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId)
                    .WithName(i => $"Product of {i.Price}")
                    .NotEmpty();

                item.RuleFor(i => i.Price)
                    .WithName(i => $"Price of {i.ProductId}")
                    .GreaterThan(0);
            });

            RuleFor(x => x.Shipping)
                .NotNull()
                .ChildRules(address =>
                {
                    address.RuleFor(a => a.City)
                        .WithName(a => $"City of {a.Zip}")
                        .NotEmpty();

                    address.RuleFor(a => a.Zip).Length(6, 6);
                });

            When(
                x => x.IsGift,
                r => r.RuleFor(x => x.GiftMessage)
                    .WithName(order => $"Gift message of {order.Email}")
                    .NotEmpty());
        }
    }

    private class OrderValidator : Validator<Order>
    {
        public OrderValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaxLength(100);

            RuleFor(x => x.Email).EmailAddress();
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
                .ChildRules(address =>
                {
                    address.RuleFor(a => a.City).NotEmpty();
                    address.RuleFor(a => a.Zip).Length(6, 6);
                });

            When(x => x.IsGift, r => r.RuleFor(x => x.GiftMessage).NotEmpty());
        }
    }

    private sealed class ServiceOrderValidator : OrderValidator
    {
        public ServiceOrderValidator()
        {
            RuleForEach(x => x.Items)
                .Must((Item item, ICatalog catalog) => catalog.Exists(item.ProductId))
                .MustAsync((Item item, ICatalog catalog, CancellationToken ct) =>
                    catalog.IsAvailableAsync(item.ProductId, ct));
        }
    }

    private sealed class AwaitingOrderValidator : OrderValidator
    {
        public AwaitingOrderValidator()
        {
            RuleFor(x => x.Name).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return true;
            });
        }
    }

    private sealed class PointValidator : Validator<Point>
    {
        public PointValidator()
        {
            RuleFor(x => x.X).InclusiveBetween(0, 100);
            RuleFor(x => x.Y).InclusiveBetween(0, 100);
        }
    }

    private sealed class SearchFilterValidator : Validator<SearchFilter>
    {
        public SearchFilterValidator()
        {
            RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0);
            RuleFor(x => x.MaxPrice).GreaterThan(0);
            RuleFor(x => x.Discount).InclusiveBetween(0m, 1m);
            RuleFor(x => x.From).NotNull();
            RuleForEach(x => x.Ratings).InclusiveBetween(1, 5);
        }
    }

    private sealed class OrderItemRules : Validator<Order>
    {
        public OrderItemRules() =>
            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.ProductId).NotEmpty();
                item.RuleFor(i => i.Price).GreaterThan(0);
            });
    }

    private sealed class OrderShippingRules : Validator<Order>
    {
        public OrderShippingRules() =>
            RuleFor(x => x.Shipping)
                .NotNull()
                .ChildRules(address =>
                {
                    address.RuleFor(a => a.City).NotEmpty();
                    address.RuleFor(a => a.Zip).Length(6, 6);
                });
    }

    private sealed class IncludingOrderValidator : Validator<Order>
    {
        public IncludingOrderValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaxLength(100);

            RuleFor(x => x.Email).EmailAddress();
            Include<OrderItemRules>();
            RuleFor(x => x).SetValidator<OrderShippingRules>();
        }
    }

    private sealed class ShippedOrderValidator : Validator<ShippedOrder>
    {
        public ShippedOrderValidator() =>
            RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleFor(x => x.Geo).ChildRules(geo =>
                {
                    geo.RuleFor(x => x.Latitude).InclusiveBetween(-90d, 90d);
                    geo.RuleFor(x => x.Longitude).InclusiveBetween(-180d, 180d);
                }));
    }
}
