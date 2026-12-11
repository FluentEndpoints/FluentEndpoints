using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class IncludeTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Included_Rules_Run_At_The_Same_Path()
    {
        var validator = new TestValidator<Address>(v => v.Include(new CityRules()));

        var result = await validator.ValidateAsync(new Address("PL", "", "12-345"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("City", "'City' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Synchronous_Self_Include_Throws_After_33_Runs()
    {
        var runs = 0;
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.City).Must(_ => ++runs > 0);
            v.Include(v);
        });

        var validation = validator.ValidateAsync(new Address("PL", "Warsaw", "12-345"), CancellationToken).AsTask();

        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Address>)));
        runs.ShouldBe(33);
    }

    [Fact]
    public async Task Self_Include_After_A_Passing_Awaiting_Rule_Throws_After_33_Runs()
    {
        var probe = new Probe(passes: true);
        var validator = new TestValidator<Subject>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.Include(v);
        });

        var validation = validator.ValidateAsync(new Subject(probe), CancellationToken).AsTask();

        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Subject>)));
        probe.Runs.ShouldBe(33);
    }

    [Fact]
    public async Task Self_Include_After_A_Failing_Awaiting_Rule_Throws_After_33_Runs()
    {
        var probe = new Probe(passes: false);
        var validator = new TestValidator<Subject>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.Include(v);
        });

        var validation = validator.ValidateAsync(new Subject(probe), CancellationToken).AsTask();

        await Should.ThrowAsync<InvalidOperationException>(validation);
        probe.Runs.ShouldBe(33);
    }

    [Fact]
    public async Task Self_Include_Before_An_Awaiting_Rule_Throws_Before_The_Rule_Runs()
    {
        var probe = new Probe(passes: true);
        var validator = new TestValidator<Subject>(v =>
        {
            v.Include(v);
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
        });

        var validation = validator.ValidateAsync(new Subject(probe), CancellationToken).AsTask();

        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Subject>)));
        probe.Runs.ShouldBe(0);
    }

    [Fact]
    public async Task Generic_Self_Include_Throws()
    {
        var validation = new SelfIncludingRules()
            .ValidateAsync(new Address("PL", "Warsaw", "12-345"), CancellationToken)
            .AsTask();

        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(SelfIncludingRules)));
    }

    [Fact]
    public async Task Mutual_Includes_Throw_And_Name_The_Validator_Entered_Past_The_Limit()
    {
        var probe = new Probe(passes: true);

        var synchronous = new PingRules()
            .ValidateAsync(new Address("PL", "Warsaw", "12-345"), CancellationToken)
            .AsTask();
        var awaiting = new AwaitingPingRules()
            .ValidateAsync(new Subject(probe), CancellationToken)
            .AsTask();

        var synchronousException = await Should.ThrowAsync<InvalidOperationException>(synchronous);
        var awaitingException = await Should.ThrowAsync<InvalidOperationException>(awaiting);
        synchronousException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(PongRules)));
        awaitingException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(AwaitingPongRules)));
        probe.Runs.ShouldBe(17);
    }

    [Fact]
    public async Task Self_Include_Throws_Only_When_Its_Condition_Holds()
    {
        var skipped = new TestValidator<Address>(v => v.When(_ => false).Include(v));
        var entered = new TestValidator<Address>(v => v.When(_ => true).Include(v));
        var address = new Address("PL", "Warsaw", "12-345");

        var result = await skipped.ValidateAsync(address, CancellationToken);
        var validation = entered.ValidateAsync(address, CancellationToken).AsTask();

        result.ShouldBeSameAs(ValidationResult.Success);
        await Should.ThrowAsync<InvalidOperationException>(validation);
    }

    [Fact]
    public async Task A_Chain_Of_32_Includes_Passes_And_A_Chain_Of_33_Throws()
    {
        var address = new Address("PL", "", "12-345");

        var result = await IncludeChain(32).ValidateAsync(address, CancellationToken);
        var validation = IncludeChain(33).ValidateAsync(address, CancellationToken).AsTask();

        result.Errors.ShouldBe([new ValidationError("City", "'City' must not be empty.", "NotEmpty")]);
        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(CityRules)));
    }

    [Fact]
    public async Task A_Validator_Included_Twice_In_A_Row_And_A_Diamond_Pass()
    {
        var city = new CityRules();
        var twice = new TestValidator<Address>(v =>
        {
            v.Include(city);
            v.Include(city);
        });
        var left = new TestValidator<Address>(v => v.Include(city));
        var right = new TestValidator<Address>(v => v.Include(city));
        var diamond = new TestValidator<Address>(v =>
        {
            v.Include(left);
            v.Include(right);
        });
        var address = new Address("PL", "", "12-345");

        var twiceResult = await twice.ValidateAsync(address, CancellationToken);
        var diamondResult = await diamond.ValidateAsync(address, CancellationToken);

        var expected = new ValidationError("City", "'City' must not be empty.", "NotEmpty");
        twiceResult.Errors.ShouldBe([expected, expected]);
        diamondResult.Errors.ShouldBe([expected, expected]);
    }

    [Fact]
    public async Task Self_Include_Under_Endpoint_Limits_Throws_Instead_Of_Failing_The_Call()
    {
        var probe = new Probe(passes: true);
        var validator = new TestValidator<Subject>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.Include(v);
        });
        var limits = new ValidationLimits { MaxErrors = 201, MaxDepth = 64, MaxObjects = 100_000 };

        var validation = validator.ValidateAsync(new Subject(probe), null, limits, CancellationToken).AsTask();

        var exception = await Should.ThrowAsync<InvalidOperationException>(validation);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Subject>)));
    }

    [Fact]
    public async Task Self_Include_With_A_Failing_Rule_Ends_At_The_Error_Cap_When_It_Comes_First()
    {
        var probe = new Probe(passes: false);
        var validator = new TestValidator<Subject>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.Include(v);
        });

        var result = await validator.ValidateAsync(
            new Subject(probe),
            null,
            new ValidationLimits { MaxErrors = 5 },
            CancellationToken);

        result.Errors.ShouldBe([.. Enumerable.Repeat(new ValidationError("Probe", "'Probe' is invalid."), 5)]);
        probe.Runs.ShouldBe(5);
    }

    [Fact]
    public async Task A_Foreign_Validator_In_A_Chain_Starts_The_Count_Again()
    {
        var validator = IncludeChain(20, new ForwardingValidator(IncludeChain(20)));

        var result = await validator.ValidateAsync(new Address("PL", "", "12-345"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("City", "'City' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public void Describing_A_Self_Including_Validator_Throws_Instead_Of_Overflowing_The_Stack()
    {
        var validator = new TestValidator<Address>(v => v.Include(v));

        var describe = validator.Describe;

        Should.Throw<InsufficientExecutionStackException>(describe);
    }

    [Fact]
    public async Task Generic_Include_Uses_A_Shared_Instance()
    {
        var validator = new TestValidator<Address>(v => v.Include<CityRules>());

        var result = await validator.ValidateAsync(new Address("PL", "", "12-345"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("City", "'City' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Conditional_Include_Runs_When_The_Condition_Holds()
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Country == "PL").Include<PolishAddressRules>());

        var result = await validator.ValidateAsync(new Address("PL", "Warsaw", "123"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Zip", "'Zip' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Conditional_Include_Is_Skipped_When_The_Condition_Fails()
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Country == "PL").Include<PolishAddressRules>());

        var result = await validator.ValidateAsync(new Address("US", "Boston", "123"), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Include_Inside_ChildRules_Uses_The_Nested_Path()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping => shipping.Include<PolishAddressRules>()));

        var result = await validator.ValidateAsync(new Order(new Address("PL", "Warsaw", "123")), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Shipping.Zip", "'Zip' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Foreign_Validator_Errors_Are_Merged_At_The_Current_Path()
    {
        var foreign = new StubValidator(new ValidationError("Zip", "bad", "C"), new ValidationError("", "whole"));
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping => shipping.Include(foreign)));

        var result = await validator.ValidateAsync(new Order(new Address("PL", "Warsaw", "12-345")), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Shipping.Zip", "bad", "C"),
            new ValidationError("Shipping", "whole"),
        ]);
    }

    [Fact]
    public void Describe_Lists_Unconditional_Included_Rules()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.Include<CityRules>();
            v.When(x => x.Country == "PL").Include<PolishAddressRules>();
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("City", new RequiredMetadata()),
            new RuleDescription("City", new LengthMetadata(1, null)),
        ]);
    }

    [Fact]
    public void Describe_Includes_Rules_From_A_Base_Type_Validator()
    {
        var validator = new TestValidator<Employee>(v => v.Include<PersonRules>());

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Name", new RequiredMetadata()),
            new RuleDescription("Name", new LengthMetadata(1, null)),
        ]);
    }

    [Fact]
    public void Describe_Lists_The_Rules_Of_An_Included_Bound_Validator()
    {
        var inner = new CityRules();
        var validator = new TestValidator<Address>(v => v.Include(inner.WithServices(new ServiceProviderStub())));

        validator.Describe().ShouldBe(
        [
            new RuleDescription("City", new RequiredMetadata()),
            new RuleDescription("City", new LengthMetadata(1, null)),
        ]);
    }

    [Fact]
    public async Task Base_Type_Validator_Rules_Run_At_The_Same_Path()
    {
        var validator = new TestValidator<Employee>(v => v.Include<PersonRules>());

        var result = await validator.ValidateAsync(new Employee("", "Sales"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    private static IValidator<Address> IncludeChain(int includes, IValidator<Address>? innermost = null)
    {
        var validator = innermost ?? new CityRules();
        for (var level = 0; level < includes; level++)
        {
            var inner = validator;
            validator = new TestValidator<Address>(v => v.Include(inner));
        }

        return validator;
    }

    private sealed record Address(string Country, string City, string Zip);

    private sealed record Order(Address Shipping);

    private sealed record Subject(Probe Probe);

    private record Person(string Name);

    private sealed record Employee(string Name, string Department) : Person(Name);

    private sealed class CityRules : Validator<Address>
    {
        public CityRules() => RuleFor(x => x.City).NotEmpty();
    }

    private sealed class PolishAddressRules : Validator<Address>
    {
        public PolishAddressRules() => RuleFor(x => x.Zip).Matches(@"^\d{2}-\d{3}$");
    }

    private sealed class PersonRules : Validator<Person>
    {
        public PersonRules() => RuleFor(x => x.Name).NotEmpty();
    }

    private sealed class SelfIncludingRules : Validator<Address>
    {
        public SelfIncludingRules()
        {
            RuleFor(x => x.City).NotEmpty();
            Include<SelfIncludingRules>();
        }
    }

    private sealed class PingRules : Validator<Address>
    {
        public PingRules()
        {
            RuleFor(x => x.City).NotEmpty();
            Include<PongRules>();
        }
    }

    private sealed class PongRules : Validator<Address>
    {
        public PongRules() => Include<PingRules>();
    }

    private sealed class AwaitingPingRules : Validator<Subject>
    {
        public AwaitingPingRules()
        {
            RuleFor(x => x.Probe).MustAsync((probe, _) => probe.RunAsync());
            Include<AwaitingPongRules>();
        }
    }

    private sealed class AwaitingPongRules : Validator<Subject>
    {
        public AwaitingPongRules() => Include<AwaitingPingRules>();
    }

    private sealed class StubValidator(params ValidationError[] errors) : IValidator<Address>
    {
        public ValueTask<ValidationResult> ValidateAsync(
            Address instance,
            CancellationToken cancellationToken = default) =>
            new(new ValidationResult(errors));
    }

    private sealed class ForwardingValidator(IValidator<Address> inner) : IValidator<Address>
    {
        public ValueTask<ValidationResult> ValidateAsync(
            Address instance,
            CancellationToken cancellationToken = default) =>
            inner.ValidateAsync(instance, cancellationToken);
    }
}
