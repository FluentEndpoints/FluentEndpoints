using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class ConditionTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task When_Applies_To_Rules_Added_Through_It(bool check, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleFor(x => x.Zip).Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(errors);
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 0)]
    public async Task When_Applies_To_Item_Rules_Added_Through_It(bool check, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleForEach(x => x.Tags).Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(errors);
    }

    [Theory]
    [InlineData(true, new[] { "Tags[0]", "Tags[1]", "Tags[2]" })]
    [InlineData(false, new string[0])]
    public async Task Item_Rules_Continued_From_A_Chain_Stay_Under_The_Condition(bool check, string[] keys)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleFor(x => x.Zip).Must(_ => true)
                .RuleForEach(x => x.Tags).Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(keys);
    }

    [Theory]
    [InlineData(true, new[] { "Scores[1]", "Tags[0]", "Tags[1]", "Tags[2]" })]
    [InlineData(false, new string[0])]
    public async Task Nullable_Item_Rules_Added_Through_A_Condition_Run_Only_When_It_Holds(bool check, string[] keys)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleForEach(x => x.Scores).NotNull()
                .RuleForEach(x => x.Tags).Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(keys);
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 0)]
    public async Task Chains_Continued_After_A_Rule_Stay_Under_The_Condition(bool check, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleFor(x => x.Zip).Must(_ => false)
                .RuleFor(x => x.Country).Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(errors);
    }

    [Fact]
    public async Task Rules_Added_Through_A_Condition_Keep_Declaration_Order()
    {
        var validator = new TestValidator<Address>(v =>
        {
            var poland = v.When(x => x.Country == "PL");
            v.RuleFor(x => x.Zip)
                .Must(_ => false)
                .WithMessage("first");
            poland.RuleFor(x => x.Zip)
                .Must(_ => false)
                .WithMessage("second");
        });

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Message).ShouldBe(["first", "second"]);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task When_Block_Runs_Only_When_The_Condition_Holds(bool check, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check, r => r.RuleFor(x => x.Zip).Must(_ => false)));

        var result = await validator.ValidateAsync(new Address("z", check, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(errors);
    }

    [Fact]
    public async Task Condition_On_A_Collection_Runs_Once()
    {
        var calls = 0;
        var validator = new TestValidator<Address>(v =>
            v.When(_ => ++calls > 0)
                .RuleForEach(x => x.Tags).Must(_ => true));

        await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        calls.ShouldBe(1);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Selector_Does_Not_Run_When_The_Condition_Fails(bool check, int reads)
    {
        var address = new Address("z", check, "PL");
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check)
                .RuleFor(x => x.Zip).Must(_ => true));

        await validator.ValidateAsync(address, CancellationToken);

        address.ZipReads.ShouldBe(reads);
    }

    [Fact]
    public async Task StopOnFirstFailure_Stops_The_Chain()
    {
        var validator = new TestValidator<Address>(v =>
            v.RuleFor(x => x.Zip)
                .Must(_ => false)
                .Must(_ => throw new InvalidOperationException())
                .StopOnFirstFailure());

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Without_StopOnFirstFailure_Every_Rule_Runs()
    {
        var validator = new TestValidator<Address>(v =>
            v.RuleFor(x => x.Zip)
                .Must(_ => false)
                .Must(_ => false));

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(2);
    }

    [Fact]
    public async Task StopOnFirstFailure_Stops_After_An_Async_Failure()
    {
        var validator = new TestValidator<Address>(v =>
            v.RuleFor(x => x.Zip)
                .MustAsync(async (_, _) =>
                {
                    await Task.Yield();
                    return false;
                })
                .Must(_ => throw new InvalidOperationException())
                .StopOnFirstFailure());

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public void Describe_Leaves_Out_Conditional_Rules()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip)
                .Must(_ => true)
                .WithMetadata(new PatternMetadata("kept"));
            v.When(x => x.Check)
                .RuleFor(x => x.Zip)
                    .Must(_ => true)
                    .WithMetadata(new PatternMetadata("when"));
            v.When(x => x.Check, r =>
                r.RuleFor(x => x.Zip)
                    .Must(_ => true)
                    .WithMetadata(new PatternMetadata("block")));
        });

        validator.Describe().ShouldBe([new RuleDescription("Zip", new PatternMetadata("kept"))]);
    }

    [Fact]
    public async Task WhenValid_Rules_Skip_After_A_Failure()
    {
        var calls = 0;
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.WhenValid().RuleFor(x => x.Country).MustAsync((_, _) =>
            {
                calls++;
                return ValueTask.FromResult(false);
            });
        });

        var result = await validator.ValidateAsync(new Address("", true, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(1);
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task WhenValid_Rules_Run_On_Valid_Input()
    {
        var calls = 0;
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.WhenValid().RuleFor(x => x.Country).MustAsync((_, _) =>
            {
                calls++;
                return ValueTask.FromResult(false);
            });
        });

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Country"]);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task WhenValid_Counts_Failures_Recorded_Before_It_Only()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.WhenValid().RuleFor(x => x.Zip).Must(_ => false);
            v.WhenValid().RuleFor(x => x.Country).Must(_ => false);
            v.RuleFor(x => x.Tags).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Zip", "Tags"]);
    }

    [Fact]
    public async Task WhenValid_Block_Runs_Its_Rules_Only_On_Valid_Input()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.WhenValid(r => r.RuleFor(x => x.Country).Must(_ => false));
        });

        var valid = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);
        var invalid = await validator.ValidateAsync(new Address("", true, "PL"), CancellationToken);

        valid.Errors.Select(error => error.Path).ShouldBe(["Country"]);
        invalid.Errors.Select(error => error.Path).ShouldBe(["Zip"]);
    }

    [Fact]
    public async Task WhenValid_Applies_To_Item_Rules()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.WhenValid().RuleForEach(x => x.Tags).Must(_ => false);
        });

        var valid = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);
        var invalid = await validator.ValidateAsync(new Address("", true, "PL"), CancellationToken);

        valid.Errors.Count.ShouldBe(3);
        invalid.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public async Task WhenValid_Applies_To_Includes()
    {
        var included = new TestValidator<Address>(v => v.RuleFor(x => x.Country).Must(_ => false));
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.WhenValid().Include(included);
        });

        var valid = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);
        var invalid = await validator.ValidateAsync(new Address("", true, "PL"), CancellationToken);

        valid.Errors.Select(error => error.Path).ShouldBe(["Country"]);
        invalid.Errors.Select(error => error.Path).ShouldBe(["Zip"]);
    }

    [Fact]
    public async Task WhenValid_Counts_Only_The_Nested_Run()
    {
        var child = new TestValidator<Address>(v => v.WhenValid().RuleFor(x => x.Country).Must(_ => false));
        var validator = new TestValidator<Wrapper>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Address).SetValidator(child);
        });

        var result = await validator.ValidateAsync(new Wrapper("", new Address("z", true, "PL")), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Name", "Address.Country"]);
    }

    [Fact]
    public async Task WhenValid_Counts_Only_The_Included_Run()
    {
        var included = new TestValidator<Address>(v => v.WhenValid().RuleFor(x => x.Country).Must(_ => false));
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).NotEmpty();
            v.Include(included);
        });

        var result = await validator.ValidateAsync(new Address("", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Zip", "Country"]);
    }

    [Fact]
    public async Task WhenValid_Counts_Failures_Of_Child_Rules()
    {
        var validator = new TestValidator<Wrapper>(v =>
        {
            v.RuleFor(x => x.Address).ChildRules(a => a.RuleFor(x => x.Zip).NotEmpty());
            v.WhenValid().RuleFor(x => x.Name).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Wrapper("n", new Address("", true, "PL")), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Address.Zip"]);
    }

    [Fact]
    public async Task WhenValid_Restores_The_Outer_Run_After_A_Nested_One()
    {
        var child = new TestValidator<Address>(v => v.WhenValid().RuleFor(x => x.Country).Must(_ => true));
        var validator = new TestValidator<Wrapper>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Address).SetValidator(child);
            v.WhenValid().RuleFor(x => x.Name).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Wrapper("", new Address("z", true, "PL")), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Name"]);
    }

    [Fact]
    public async Task WhenValid_Keeps_The_Nested_Start_Across_Awaits()
    {
        var child = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return true;
            });
            v.WhenValid().RuleFor(x => x.Country).Must(_ => false);
        });
        var validator = new TestValidator<Wrapper>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Address).SetValidator(child);
        });

        var result = await validator.ValidateAsync(new Wrapper("", new Address("z", true, "PL")), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Name", "Address.Country"]);
    }

    [Fact]
    public async Task WhenValid_Counts_Failures_Of_Async_Rules()
    {
        var calls = 0;
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return false;
            });
            v.WhenValid().RuleFor(x => x.Country).Must(_ =>
            {
                calls++;
                return false;
            });
        });

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Zip"]);
        calls.ShouldBe(0);
    }

    [Fact]
    public void WhenValid_Rules_Are_Described()
    {
        var validator = new TestValidator<Address>(v =>
        {
            v.RuleFor(x => x.Zip).Must(_ => true).WithMetadata(new PatternMetadata("kept"));
            v.WhenValid().RuleFor(x => x.Zip).Must(_ => true).WithMetadata(new PatternMetadata("valid"));
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Zip", new PatternMetadata("kept")),
            new RuleDescription("Zip", new PatternMetadata("valid")),
        ]);
    }

    [Fact]
    public void WhenValid_After_The_First_Run_Throws()
    {
        var validator = new TestValidator<Address>(v => v.RuleFor(x => x.Zip).NotEmpty());
        validator.Describe();

        Should.Throw<InvalidOperationException>(() => validator.WhenValid());
        Should.Throw<InvalidOperationException>(() => validator.WhenValid(_ => { }));
    }

    [Fact]
    public void WhenValid_Block_Rejects_A_Null_Block()
    {
        var validator = new TestValidator<Address>(_ => { });

        Should.Throw<ArgumentNullException>(() => validator.WhenValid(null!));
    }

    [Fact]
    public async Task Otherwise_Runs_When_The_Condition_Fails()
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check, r => r.RuleFor(x => x.Zip).Must(_ => false))
                .Otherwise(r => r.RuleFor(x => x.Country).Must(_ => false)));

        var result = await validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Country"]);
    }

    [Fact]
    public async Task Otherwise_Skips_When_The_Condition_Holds()
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check, r => r.RuleFor(x => x.Zip).Must(_ => false))
                .Otherwise(r => r.RuleFor(x => x.Country).Must(_ => false)));

        var result = await validator.ValidateAsync(new Address("z", true, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Zip"]);
    }

    [Fact]
    public async Task Otherwise_Keeps_Declaration_Order()
    {
        var validator = new TestValidator<Address>(v =>
        {
            var builder = v.When(x => x.Check, r => r.RuleFor(x => x.Zip).Must(_ => false));
            v.RuleFor(x => x.Tags).Must(_ => false);
            builder.Otherwise(r => r.RuleFor(x => x.Country).Must(_ => false));
            v.RuleFor(x => x.Check).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        result.Errors.Select(error => error.Path).ShouldBe(["Tags", "Country", "Check"]);
    }

    [Fact]
    public void Otherwise_Rejects_A_Null_Block()
    {
        var builder = new TestValidator<Address>(_ => { }).When(x => x.Check, _ => { });

        Should.Throw<ArgumentNullException>(() => builder.Otherwise(null!));
    }

    [Fact]
    public void Otherwise_After_The_First_Run_Throws()
    {
        IConditionBuilder<Address>? builder = null;
        var validator = new TestValidator<Address>(v => builder = v.When(x => x.Check, _ => { }));
        validator.Describe();

        Should.Throw<InvalidOperationException>(() => builder.ShouldNotBeNull().Otherwise(_ => { }));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task WhenAsync_Runs_Rules_Only_When_The_Condition_Holds(bool enabled, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((Address _, Flag flag, CancellationToken _) => ValueTask.FromResult(flag.On))
                .RuleFor(x => x.Zip).Must(_ => false));

        var result = await validator
            .WithServices(new ServiceProviderStub(new Flag(enabled)))
            .ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        result.Errors.Count.ShouldBe(errors);
    }

    [Fact]
    public async Task WhenAsync_Receives_The_Object_And_The_Token()
    {
        Address? received = null;
        CancellationToken token = default;
        using var cancellation = new CancellationTokenSource();
        var address = new Address("z", false, "PL");
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((x, ct) =>
            {
                received = x;
                token = ct;
                return ValueTask.FromResult(true);
            }).RuleFor(x => x.Zip).Must(_ => true));

        await validator.ValidateAsync(address, cancellation.Token);

        received.ShouldBeSameAs(address);
        token.ShouldBe(cancellation.Token);
    }

    [Fact]
    public async Task WhenAsync_Receives_Two_Services()
    {
        (Flag?, Region?) received = default;
        var flag = new Flag(true);
        var region = new Region("PL");
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((Address _, Flag f, Region r, CancellationToken _) =>
            {
                received = (f, r);
                return ValueTask.FromResult(true);
            }).RuleFor(x => x.Zip).Must(_ => false));

        var result = await validator
            .WithServices(new ServiceProviderStub(flag, region))
            .ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        received.ShouldBe((flag, region));
        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public async Task WhenAsync_Receives_Three_Services()
    {
        (Flag?, Region?, Quota?) received = default;
        var flag = new Flag(true);
        var region = new Region("PL");
        var quota = new Quota(3);
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((Address _, Flag f, Region r, Quota q, CancellationToken _) =>
            {
                received = (f, r, q);
                return ValueTask.FromResult(true);
            }).RuleFor(x => x.Zip).Must(_ => false));

        var result = await validator
            .WithServices(new ServiceProviderStub(flag, region, quota))
            .ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        received.ShouldBe((flag, region, quota));
        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public async Task WhenAsync_Without_Services_Reports_The_Missing_Service()
    {
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((Address _, Flag flag, CancellationToken _) => ValueTask.FromResult(flag.On))
                .RuleFor(x => x.Zip).Must(_ => false));

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken).AsTask());

        exception.Message.ShouldContain($"'{typeof(Flag)}'");
    }

    [Fact]
    public async Task WhenAsync_Evaluates_Once_For_Every_Chain_It_Applies_To()
    {
        var evaluations = 0;
        var validator = new TestValidator<Address>(v =>
        {
            var strict = v.WhenAsync((_, _) =>
            {
                evaluations++;
                return ValueTask.FromResult(true);
            });
            strict.RuleFor(x => x.Zip).Must(_ => true);
            strict.RuleForEach(x => x.Tags).Must(_ => true);
            strict.RuleFor(x => x.Country).Must(_ => true);
        });

        await validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken);

        evaluations.ShouldBe(3);
    }

    [Fact]
    public async Task WhenAsync_Waits_For_A_Condition_That_Has_Not_Completed()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => new ValueTask<bool>(gate.Task))
                .RuleFor(x => x.Zip).Must(_ => false));

        var pending = validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken);
        var completedBeforeGate = pending.IsCompleted;
        gate.SetResult(true);
        var result = await pending;

        completedBeforeGate.ShouldBeFalse();
        result.Errors.Select(error => error.Path).ShouldBe(["Zip"]);
    }

    [Fact]
    public async Task WhenAsync_Skips_The_Rules_When_A_Pending_Condition_Fails()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => new ValueTask<bool>(gate.Task))
                .RuleFor(x => x.Zip).Must(_ => false));

        var pending = validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken);
        gate.SetResult(false);
        var result = await pending;

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task WhenAsync_Stops_When_The_Call_Is_Cancelled_While_The_Condition_Awaits()
    {
        using var cancellation = new CancellationTokenSource();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => new ValueTask<bool>(gate.Task))
                .RuleFor(x => x.Zip).Must(_ =>
                {
                    calls++;
                    return false;
                }));

        var validation = validator.ValidateAsync(new Address("z", false, "PL"), cancellation.Token).AsTask();
        await cancellation.CancelAsync();
        gate.SetResult(true);

        await Should.ThrowAsync<OperationCanceledException>(validation);
        calls.ShouldBe(0);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task WhenAsync_With_A_Completed_Condition_Stays_Synchronous(bool holds, int errors)
    {
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => ValueTask.FromResult(holds))
                .RuleFor(x => x.Zip).Must(_ => false));
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var pending = validator.ValidateAsync(new Address("z", false, "PL"), cancellation.Token);
        var completed = pending.IsCompletedSuccessfully;
        var result = await pending;

        completed.ShouldBeTrue();
        result.Errors.Count.ShouldBe(errors);
    }

    [Fact]
    public async Task WhenAsync_Propagates_A_Failing_Condition()
    {
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => ValueTask.FromException<bool>(new FormatException()))
                .RuleFor(x => x.Zip).Must(_ => false));

        await Should.ThrowAsync<FormatException>(
            validator.ValidateAsync(new Address("z", false, "PL"), CancellationToken).AsTask());
    }

    [Fact]
    public void WhenAsync_Rules_Are_Not_Described()
    {
        var validator = new TestValidator<Address>(v =>
            v.WhenAsync((_, _) => ValueTask.FromResult(true))
                .RuleFor(x => x.Zip).Must(_ => true).WithMetadata(new PatternMetadata("conditional")));

        validator.Describe().ShouldBeEmpty();
    }

    [Fact]
    public void Otherwise_Rules_Are_Not_Described()
    {
        var validator = new TestValidator<Address>(v =>
            v.When(x => x.Check, _ => { })
                .Otherwise(r => r.RuleFor(x => x.Zip).Must(_ => true).WithMetadata(new PatternMetadata("other"))));

        validator.Describe().ShouldBeEmpty();
    }

    [Fact]
    public void WhenAsync_After_The_First_Run_Throws()
    {
        var validator = new TestValidator<Address>(v => v.RuleFor(x => x.Zip).NotEmpty());
        validator.Describe();

        Should.Throw<InvalidOperationException>(() => validator.WhenAsync((_, _) => ValueTask.FromResult(true)));
        Should.Throw<InvalidOperationException>(() =>
            validator.WhenAsync((Address _, Flag _, CancellationToken _) => ValueTask.FromResult(true)));
    }

    [Fact]
    public void WhenAsync_Rejects_A_Null_Condition()
    {
        var validator = new TestValidator<Address>(_ => { });

        Should.Throw<ArgumentNullException>(() => validator.WhenAsync(null!));
        Should.Throw<ArgumentNullException>(() =>
            validator.WhenAsync((Func<Address, Flag, CancellationToken, ValueTask<bool>>)null!));
        Should.Throw<ArgumentNullException>(() =>
            validator.WhenAsync((Func<Address, Flag, Region, CancellationToken, ValueTask<bool>>)null!));
        Should.Throw<ArgumentNullException>(() =>
            validator.WhenAsync((Func<Address, Flag, Region, Quota, CancellationToken, ValueTask<bool>>)null!));
    }

    private sealed record Flag(bool On);

    private sealed record Region(string Code);

    private sealed record Quota(int Limit);

    private sealed record Wrapper(string Name, Address Address);

    private sealed class Address(string zip, bool check, string country)
    {
        public int ZipReads { get; private set; }

        public string Zip
        {
            get
            {
                ZipReads++;
                return zip;
            }
        }

        public bool Check { get; } = check;

        public string Country { get; } = country;

        public List<string> Tags { get; } = ["a", "b", "c"];

        public List<int?> Scores { get; } = [1, null, 3];
    }
}
