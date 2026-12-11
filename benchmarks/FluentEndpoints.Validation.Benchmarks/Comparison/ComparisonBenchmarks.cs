using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;
using Validot;
using MicrosoftErrors = System.Collections.Generic.IReadOnlyDictionary<
    string,
    System.Collections.Generic.IReadOnlyList<Microsoft.Extensions.Validation.ValidationError>>;
using ValidotEmailMode = Validot.EmailValidationMode;

namespace FluentEndpoints.Validation.Benchmarks.Comparison;

[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
public class ComparisonBenchmarks
{
    private readonly OrderValidator _fluentEndpoints = new();
    private readonly FluentOrderValidator _fluentValidation = new();
    private readonly Validot.IValidator<Order> _validot = Validot.Validator.Factory.Create(ValidotSpecifications.Order);
    private readonly IServiceProvider _services;
    private readonly ValidationOptions _microsoftOptions;
    private readonly IValidatableTypeInfo _microsoftOrder;

    private readonly Order _valid = new()
    {
        Name = "Order 42",
        Email = "buyer@example.com",
        Quantity = 3,
        Items =
        [
            new Item { ProductId = "p1", Price = 10m },
            new Item { ProductId = "p2", Price = 20m },
            new Item { ProductId = "p3", Price = 30m },
        ],
        Shipping = new Address { City = "Warsaw", Zip = "00-950" },
        IsGift = true,
        GiftMessage = "Enjoy",
    };

    private readonly Order _invalid = new()
    {
        Name = "",
        Email = "buyer",
        Quantity = 0,
        Items =
        [
            new Item { ProductId = "", Price = 10m },
            new Item { ProductId = "p2", Price = 0m },
        ],
        Shipping = new Address { City = "", Zip = "00-950" },
        IsGift = true,
        GiftMessage = null,
    };

    public ComparisonBenchmarks()
    {
        var services = new ServiceCollection();
        services.AddValidation();
        _services = services.BuildServiceProvider();
        _microsoftOptions = _services.GetRequiredService<IOptions<ValidationOptions>>().Value;
        _microsoftOrder = _microsoftOptions.TryGetValidatableTypeInfo(typeof(Order), out var info)
            ? info!
            : throw new InvalidOperationException("The validations generator did not register Order.");
    }

    [GlobalSetup]
    public void CheckThatEveryLibraryAgrees()
    {
        int[] valid =
        [
            FluentEndpointsValid().Result.Errors.Count,
            FluentValidationValid().Errors.Count,
            FluentValidationValidAsync().Result.Errors.Count,
            ValidotValid().Codes.Count,
            MicrosoftValid().Result?.Count ?? 0,
        ];
        int[] invalid =
        [
            FluentEndpointsInvalid().Result.Errors.Count,
            FluentValidationInvalid().Errors.Count,
            FluentValidationInvalidAsync().Result.Errors.Count,
            ValidotInvalid().Paths.Count(),
            MicrosoftInvalid().Result?.Sum(pair => pair.Value.Count) ?? 0,
        ];

        Console.WriteLine($"// Errors on the valid order: {string.Join(", ", valid)}");
        Console.WriteLine($"// Errors on the invalid order: {string.Join(", ", invalid)}");
        if (valid.Any(count => count != 0) || invalid.Any(count => count == 0))
        {
            throw new InvalidOperationException("The libraries do not agree on the test orders.");
        }
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Valid")]
    public ValueTask<ValidationResult> FluentEndpointsValid() => _fluentEndpoints.ValidateAsync(_valid);

    [Benchmark]
    [BenchmarkCategory("Valid")]
    public FluentValidation.Results.ValidationResult FluentValidationValid() => _fluentValidation.Validate(_valid);

    [Benchmark]
    [BenchmarkCategory("Valid")]
    public Task<FluentValidation.Results.ValidationResult> FluentValidationValidAsync() =>
        _fluentValidation.ValidateAsync(_valid);

    [Benchmark]
    [BenchmarkCategory("Valid")]
    public Validot.Results.IValidationResult ValidotValid() => _validot.Validate(_valid);

    [Benchmark]
    [BenchmarkCategory("Valid")]
    public Task<MicrosoftErrors?> MicrosoftValid() => ValidateWithMicrosoft(_valid);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Invalid")]
    public ValueTask<ValidationResult> FluentEndpointsInvalid() => _fluentEndpoints.ValidateAsync(_invalid);

    [Benchmark]
    [BenchmarkCategory("Invalid")]
    public FluentValidation.Results.ValidationResult FluentValidationInvalid() =>
        _fluentValidation.Validate(_invalid);

    [Benchmark]
    [BenchmarkCategory("Invalid")]
    public Task<FluentValidation.Results.ValidationResult> FluentValidationInvalidAsync() =>
        _fluentValidation.ValidateAsync(_invalid);

    [Benchmark]
    [BenchmarkCategory("Invalid")]
    public Validot.Results.IValidationResult ValidotInvalid() => _validot.Validate(_invalid);

    [Benchmark]
    [BenchmarkCategory("Invalid")]
    public Task<MicrosoftErrors?> MicrosoftInvalid() => ValidateWithMicrosoft(_invalid);

    private async Task<MicrosoftErrors?> ValidateWithMicrosoft(Order order)
    {
        var context = new ValidateContext
        {
            ServiceProvider = _services,
            ValidationOptions = _microsoftOptions,
        };
        await _microsoftOrder.ValidateAsync(order, context, CancellationToken.None);
        return context.ValidationErrors;
    }

    private sealed class OrderValidator : Validator<Order>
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

    private sealed class FluentOrderValidator : AbstractValidator<Order>
    {
        public FluentOrderValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.Email).EmailAddress();
            RuleFor(x => x.Quantity).InclusiveBetween(1, 1000);

            RuleFor(x => x.Items)
                .NotEmpty()
                .Must(items => items.Count <= 50);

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
                    address.RuleFor(a => a.Zip).Length(6);
                });

            When(x => x.IsGift, () => RuleFor(x => x.GiftMessage).NotEmpty());
        }
    }

    private static class ValidotSpecifications
    {
        public static readonly Specification<Address> Address = s => s
            .Member(a => a.City, m => m.NotEmpty())
            .Member(a => a.Zip, m => m.ExactLength(6));

        public static readonly Specification<Item> Item = s => s
            .Member(i => i.ProductId, m => m.NotEmpty())
            .Member(i => i.Price, m => m.GreaterThan(0m));

        public static readonly Specification<Order> Order = s => s
            .Member(o => o.Name, m => m.NotEmpty().MaxLength(100))
            .Member(o => o.Email, m => m.Email(ValidotEmailMode.DataAnnotationsCompatible))
            .Member(o => o.Quantity, m => m.BetweenOrEqualTo(1, 1000))
            .Member(o => o.Items, m => m
                .NotEmptyCollection<List<Item>, Item>()
                .MaxCollectionSize<List<Item>, Item>(50)
                .AsCollection(Item))
            .Member(o => o.Shipping, m => m.AsModel(Address))
            .Member(o => o.GiftMessage, m => m.Optional())
            .Rule(o => !o.IsGift || !string.IsNullOrEmpty(o.GiftMessage));
    }
}
