using FluentEndpoints.Validation.Tests.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class ServiceTests
{
    private static readonly FixedClock Clock = new(new DateOnly(2026, 1, 10));

    private static readonly Holidays NoHolidays = new();

    private static readonly OpeningHours AlwaysOpen = new();

    private static readonly ServiceProviderStub Services = new(Clock, NoHolidays, AlwaysOpen);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Must_Receives_The_Registered_Service()
    {
        IClock? received = null;
        var validator = new TestValidator<Booking>(v => v.RuleFor(x => x.Date).Must((DateOnly _, IClock clock) =>
        {
            received = clock;
            return true;
        }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBeSameAs(Clock);
    }

    [Fact]
    public async Task Must_Receives_Two_Services()
    {
        (IClock?, IHolidays?) received = default;
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).Must((DateOnly _, IClock clock, IHolidays holidays) =>
            {
                received = (clock, holidays);
                return false;
            }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBe((Clock, NoHolidays));
        result.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task Must_Receives_Three_Services()
    {
        (IClock?, IHolidays?, IOpeningHours?) received = default;
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).Must((DateOnly _, IClock clock, IHolidays holidays, IOpeningHours hours) =>
            {
                received = (clock, holidays, hours);
                return false;
            }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBe((Clock, NoHolidays, AlwaysOpen));
        result.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task MustAsync_Receives_The_Registered_Service()
    {
        IClock? received = null;
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).MustAsync((DateOnly _, IClock clock, CancellationToken _) =>
            {
                received = clock;
                return ValueTask.FromResult(true);
            }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBeSameAs(Clock);
    }

    [Fact]
    public async Task MustAsync_Receives_Two_Services()
    {
        (IClock?, IHolidays?) received = default;
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).MustAsync((DateOnly _, IClock clock, IHolidays holidays, CancellationToken _) =>
            {
                received = (clock, holidays);
                return ValueTask.FromResult(false);
            }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBe((Clock, NoHolidays));
        result.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task MustAsync_Receives_Three_Services()
    {
        (IClock?, IHolidays?, IOpeningHours?) received = default;
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).MustAsync(
                (DateOnly _, IClock clock, IHolidays holidays, IOpeningHours hours, CancellationToken _) =>
                {
                    received = (clock, holidays, hours);
                    return ValueTask.FromResult(false);
                }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        received.ShouldBe((Clock, NoHolidays, AlwaysOpen));
        result.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public void The_Rule_Builder_Declares_No_Service_Typed_Overloads()
    {
        var generic = typeof(IRuleBuilder<,>)
            .GetMethods()
            .Where(m => m.Name is "Must" or "MustAsync" && m.IsGenericMethodDefinition);

        generic.ShouldBeEmpty();
    }

    [Fact]
    public async Task MustAsync_Passes_The_Token_To_Every_Arity()
    {
        var tokens = new List<CancellationToken>();
        var validator = new TestValidator<Booking>(v =>
        {
            v.RuleFor(x => x.Date).MustAsync((DateOnly _, IClock clock, CancellationToken token) =>
            {
                tokens.Add(token);
                return ValueTask.FromResult(clock == Clock);
            });
            v.RuleFor(x => x.Date).MustAsync((DateOnly _, IClock clock, IHolidays holidays, CancellationToken token) =>
            {
                tokens.Add(token);
                return ValueTask.FromResult(clock == Clock && holidays == NoHolidays);
            });
            v.RuleFor(x => x.Date).MustAsync(
                (DateOnly _, IClock clock, IHolidays holidays, IOpeningHours hours, CancellationToken token) =>
                {
                    tokens.Add(token);
                    return ValueTask.FromResult(clock == Clock && holidays == NoHolidays && hours == AlwaysOpen);
                });
        });
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
        tokens.ShouldBe([CancellationToken, CancellationToken, CancellationToken]);
    }

    [Fact]
    public async Task Service_Rules_Chain_After_Another_Rule_And_Take_Options()
    {
        var validator = new TestValidator<Booking>(v => v.RuleFor(x => x.Date)
            .Must(_ => true)
            .WithMessage("first")
            .Must((DateOnly date, IClock clock) => date > clock.Today)
            .WithMessage("not in the future")
            .WithErrorCode("Past"));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Date", "not in the future", "Past")]);
    }

    [Fact]
    public void Service_Rule_Predicates_Are_Required()
    {
        Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Booking>(v => v.RuleFor(x => x.Date).Must((Func<DateOnly, IClock, bool>)null!)));
        Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Booking>(v => v.RuleFor(x => x.Date).MustAsync(
                (Func<DateOnly, IClock, CancellationToken, ValueTask<bool>>)null!)));
    }

    [Fact]
    public async Task Custom_Rules_Resolve_Services_From_The_Context()
    {
        var validator = new TestValidator<Booking>(v => v.RuleFor(x => x.Date).Custom((date, context) =>
        {
            if (date < context.GetRequiredService<IClock>().Today)
            {
                context.AddFailure("past");
            }
        }));
        var booking = new Booking(new DateOnly(2026, 1, 9));

        var result = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Date", "past")]);
    }

    [Fact]
    public async Task Custom_Rules_Resolve_Keyed_Services_From_The_Context()
    {
        var services = new ServiceCollection()
            .AddKeyedSingleton<IClock>("warehouse", new FixedClock(new DateOnly(2026, 1, 20)))
            .BuildServiceProvider();
        var validator = new TestValidator<Booking>(v => v.RuleFor(x => x.Date).Custom((date, context) =>
        {
            if (date < context.GetRequiredKeyedService<IClock>("warehouse").Today)
            {
                context.AddFailure("before the warehouse opens");
            }
        }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var result = await validator.WithServices(services).ValidateAsync(booking, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Date", "before the warehouse opens")]);
    }

    [Fact]
    public async Task Binding_Services_Leaves_The_Validator_Unbound()
    {
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).Must((DateOnly date, IClock clock) => date >= clock.Today));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var bound = await validator.WithServices(Services).ValidateAsync(booking, CancellationToken);

        bound.ShouldBeSameAs(ValidationResult.Success);
        await Should.ThrowAsync<InvalidOperationException>(
            validator.ValidateAsync(booking, CancellationToken).AsTask());
    }

    [Fact]
    public async Task Endpoint_Entry_Point_Uses_The_Given_Services()
    {
        IClock? received = null;
        var validator = new TestValidator<Booking>(v => v.RuleFor(x => x.Date).Must((DateOnly _, IClock clock) =>
        {
            received = clock;
            return true;
        }));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        await validator.ValidateAsync(booking, Services, new ValidationLimits(), CancellationToken);

        received.ShouldBeSameAs(Clock);
    }

    [Fact]
    public async Task AddValidator_Binds_The_Validator_To_The_Scope_It_Is_Resolved_From()
    {
        var services = new ServiceCollection()
            .AddScoped<RequestClock>()
            .AddValidator<Booking, BookingValidator>()
            .BuildServiceProvider(validateScopes: true);
        using var early = services.CreateScope();
        using var late = services.CreateScope();
        early.ServiceProvider.GetRequiredService<RequestClock>().Today = new DateOnly(2026, 1, 1);
        late.ServiceProvider.GetRequiredService<RequestClock>().Today = new DateOnly(2026, 1, 20);
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var accepted = await early.ServiceProvider
            .GetRequiredService<IValidator<Booking>>()
            .ValidateAsync(booking, CancellationToken);
        var rejected = await late.ServiceProvider
            .GetRequiredService<IValidator<Booking>>()
            .ValidateAsync(booking, CancellationToken);

        accepted.ShouldBeSameAs(ValidationResult.Success);
        rejected.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task AddValidator_Injects_Singleton_Services_Into_The_Validator()
    {
        var services = new ServiceCollection()
            .AddSingleton(new BookingLimits(new DateOnly(2026, 1, 31)))
            .AddValidator<Booking, LimitedBookingValidator>()
            .BuildServiceProvider(validateScopes: true);
        using var scope = services.CreateScope();
        var booking = new Booking(new DateOnly(2026, 2, 1));

        var result = await scope.ServiceProvider
            .GetRequiredService<IValidator<Booking>>()
            .ValidateAsync(booking, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Date", "'Date' must be less than or equal to 2026-01-31.", "LessThanOrEqualTo"),
        ]);
    }

    [Fact]
    public async Task Validators_With_Dependencies_Nest_Through_The_Constructor()
    {
        var services = new ServiceCollection()
            .AddSingleton(new BookingLimits(new DateOnly(2026, 1, 31)))
            .AddValidator<Booking, LimitedBookingValidator>()
            .AddValidator<Trip, TripValidator>()
            .BuildServiceProvider(validateScopes: true);
        using var scope = services.CreateScope();
        var trip = new Trip(new Booking(new DateOnly(2026, 2, 1)));

        var result = await scope.ServiceProvider
            .GetRequiredService<IValidator<Trip>>()
            .ValidateAsync(trip, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError(
                "Outbound.Date",
                "'Date' must be less than or equal to 2026-01-31.",
                "LessThanOrEqualTo"),
        ]);
    }

    [Fact]
    public void AddValidator_Builds_The_Validator_Once()
    {
        var services = new ServiceCollection()
            .AddSingleton(new BookingLimits(new DateOnly(2026, 1, 31)))
            .AddValidator<Booking, LimitedBookingValidator>()
            .BuildServiceProvider(validateScopes: true);
        using var first = services.CreateScope();
        using var second = services.CreateScope();

        var firstValidator = first.ServiceProvider.GetRequiredService<LimitedBookingValidator>();
        var secondValidator = second.ServiceProvider.GetRequiredService<LimitedBookingValidator>();

        firstValidator.ShouldBeSameAs(secondValidator);
    }

    [Fact]
    public void AddValidator_Registers_The_Validator_For_Its_Type()
    {
        var services = new ServiceCollection()
            .AddSingleton(new BookingLimits(new DateOnly(2026, 1, 31)))
            .AddValidator<Booking, LimitedBookingValidator>()
            .BuildServiceProvider(validateScopes: true);

        var validator = services.GetRequiredService<Validator<Booking>>();

        validator.ShouldBeSameAs(services.GetRequiredService<LimitedBookingValidator>());
    }

    [Fact]
    public async Task The_Last_Validator_Registered_For_A_Type_Wins()
    {
        var services = new ServiceCollection()
            .AddSingleton(new BookingLimits(new DateOnly(2026, 1, 31)))
            .AddValidator<Booking, BookingValidator>()
            .AddValidator<Booking, LimitedBookingValidator>()
            .BuildServiceProvider(validateScopes: true);
        using var scope = services.CreateScope();
        var booking = new Booking(new DateOnly(2026, 2, 1));

        var validator = services.GetRequiredService<Validator<Booking>>();
        var result = await scope.ServiceProvider
            .GetRequiredService<IValidator<Booking>>()
            .ValidateAsync(booking, CancellationToken);

        validator.ShouldBeOfType<LimitedBookingValidator>();
        result.Errors.ShouldBe(
        [
            new ValidationError("Date", "'Date' must be less than or equal to 2026-01-31.", "LessThanOrEqualTo"),
        ]);
    }

    [Fact]
    public async Task Injected_IValidator_Nested_With_SetValidator_Uses_The_Callers_Scope()
    {
        var services = new ServiceCollection()
            .AddScoped<RequestClock>()
            .AddValidator<Booking, BookingValidator>()
            .AddValidator<Trip, InjectedTripValidator>()
            .BuildServiceProvider(validateScopes: false);
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<RequestClock>().Today = new DateOnly(2026, 1, 10);
        var trip = new Trip(new Booking(new DateOnly(2026, 1, 5)));

        var result = await scope.ServiceProvider
            .GetRequiredService<IValidator<Trip>>()
            .ValidateAsync(trip, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Outbound.Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task Injected_IValidator_Included_Uses_The_Callers_Scope()
    {
        var services = new ServiceCollection()
            .AddScoped<RequestClock>()
            .AddValidator<Booking, BookingValidator>()
            .AddSingleton<InjectedBookingRules>()
            .BuildServiceProvider(validateScopes: false);
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<RequestClock>().Today = new DateOnly(2026, 1, 10);
        var booking = new Booking(new DateOnly(2026, 1, 5));

        var result = await services
            .GetRequiredService<InjectedBookingRules>()
            .WithServices(scope.ServiceProvider)
            .ValidateAsync(booking, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task Bound_Validator_Nested_In_A_Call_Without_Services_Uses_Its_Own()
    {
        var provider = new ServiceCollection()
            .AddSingleton(new RequestClock { Today = new DateOnly(2026, 1, 10) })
            .BuildServiceProvider();
        var validator = new TestValidator<Trip>(v =>
            v.RuleFor(x => x.Outbound).SetValidator(new BookingValidator().WithServices(provider)));
        var trip = new Trip(new Booking(new DateOnly(2026, 1, 5)));

        var result = await validator.ValidateAsync(trip, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Outbound.Date", "'Date' is invalid.")]);
    }

    [Fact]
    public async Task Missing_Provider_Is_Reported()
    {
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).Must((DateOnly date, IClock clock) => date >= clock.Today));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            validator.ValidateAsync(booking, CancellationToken).AsTask());

        exception.Message.ShouldContain($"'{typeof(IClock)}'");
    }

    [Fact]
    public async Task Missing_Service_Is_Reported()
    {
        var validator = new TestValidator<Booking>(v =>
            v.RuleFor(x => x.Date).Must((DateOnly date, IClock clock) => date >= clock.Today));
        var booking = new Booking(new DateOnly(2026, 1, 10));

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            validator
                .WithServices(new ServiceProviderStub())
                .ValidateAsync(booking, CancellationToken)
                .AsTask());

        exception.Message.ShouldContain($"'{typeof(IClock)}'");
    }

    private interface IClock
    {
        DateOnly Today { get; }
    }

    private interface IHolidays;

    private interface IOpeningHours;

    private sealed class FixedClock(DateOnly today) : IClock
    {
        public DateOnly Today { get; } = today;
    }

    private sealed class Holidays : IHolidays;

    private sealed class OpeningHours : IOpeningHours;

    private sealed class RequestClock
    {
        public DateOnly Today { get; set; }
    }

    private sealed record Booking(DateOnly Date);

    private sealed record BookingLimits(DateOnly Latest);

    private sealed record Trip(Booking Outbound);

    private sealed class BookingValidator : Validator<Booking>
    {
        public BookingValidator() =>
            RuleFor(x => x.Date).Must((DateOnly date, RequestClock clock) => date >= clock.Today);
    }

    private sealed class LimitedBookingValidator : Validator<Booking>
    {
        public LimitedBookingValidator(BookingLimits limits) =>
            RuleFor(x => x.Date).LessThanOrEqualTo(limits.Latest);
    }

    private sealed class TripValidator : Validator<Trip>
    {
        public TripValidator(LimitedBookingValidator booking) =>
            RuleFor(x => x.Outbound).SetValidator(booking);
    }

    private sealed class InjectedTripValidator : Validator<Trip>
    {
        public InjectedTripValidator(IValidator<Booking> booking) =>
            RuleFor(x => x.Outbound).SetValidator(booking);
    }

    private sealed class InjectedBookingRules : Validator<Booking>
    {
        public InjectedBookingRules(IValidator<Booking> rules) => Include(rules);
    }
}
