using FluentEndpoints.Validation.Tests.Helpers;
using System.Collections.Immutable;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class ValidatorTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Valid_Object_Returns_The_Shared_Success_Result()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(name => name.Length > 0));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Failing_Rule_Reports_The_Member_Path_And_The_Default_Message()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(name => name.Length > 3));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' is invalid.")]);
    }

    [Fact]
    public async Task Object_Level_Rule_Uses_The_Empty_Path_And_The_Type_Name()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x).Must(_ => false));

        var result = await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("", "'Person' is invalid.")]);
    }

    [Fact]
    public async Task Rules_Do_Not_Run_On_Null_Values()
    {
        var validator = new TestValidator<Person>(v =>
        {
            v.RuleFor(x => x.Nickname).Must(_ => throw new InvalidOperationException());
            v.RuleFor(x => x.Name).Must(name => name.Length > 0);
        });

        var result = await validator.ValidateAsync(new Person(null!), CancellationToken);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ValidateAsync_Throws_For_A_Null_Instance()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(_ => true));

        Should.Throw<ArgumentNullException>(() => validator.ValidateAsync(null!, CancellationToken));
    }

    [Fact]
    public void Synchronous_Rules_Complete_Synchronously()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(name => name.Length > 3));

        var pending = validator.ValidateAsync(new Person("Bob"), CancellationToken);

        pending.IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task Async_Rule_Keeps_Declaration_Order_With_Sync_Rules()
    {
        var validator = new TestValidator<Person>(v =>
        {
            v.RuleFor(x => x.Name).Must(_ => false);
            v.RuleFor(x => x.Nickname).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return false;
            });
            v.RuleFor(x => x.Age).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Person("Bob", "B"), CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Name", "Nickname", "Age"]);
    }

    [Fact]
    public async Task Async_Rule_Receives_The_Cancellation_Token()
    {
        using var source = new CancellationTokenSource();
        CancellationToken received = default;
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).MustAsync((_, ct) =>
        {
            received = ct;
            return ValueTask.FromResult(true);
        }));

        await validator.ValidateAsync(new Person("Bob"), source.Token);

        received.ShouldBe(source.Token);
    }

    [Fact]
    public async Task Exception_From_A_Rule_Faults_The_Returned_Task()
    {
        var validator = new TestValidator<Person>(v =>
            v.RuleFor(x => x.Name).Must(_ => throw new InvalidOperationException("boom")));

        var pending = validator.ValidateAsync(new Person("Bob"), CancellationToken);

        pending.IsFaulted.ShouldBeTrue();
        var exception = await Should.ThrowAsync<InvalidOperationException>(pending.AsTask());
        exception.Message.ShouldBe("boom");
    }

    [Fact]
    public async Task Exception_After_An_Async_Rule_Faults_The_Returned_Task()
    {
        var validator = new TestValidator<Person>(v =>
        {
            v.RuleFor(x => x.Name).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return true;
            });
            v.RuleFor(x => x.Age).Must(_ => throw new InvalidOperationException("late"));
        });

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            validator.ValidateAsync(new Person("Bob"), CancellationToken).AsTask());

        exception.Message.ShouldBe("late");
    }

    [Fact]
    public async Task One_Instance_Validates_Concurrently()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(name => name.Length > 3));

        var validations = Enumerable.Range(0, 1000).Select(i => Task.Run(
            async () =>
            {
                var valid = i % 2 == 0;
                var result = await validator.ValidateAsync(new Person(valid ? "Alice" : "Bob"), CancellationToken);
                return (Valid: valid, Result: result);
            },
            CancellationToken));
        var results = await Task.WhenAll(validations);

        foreach (var (valid, result) in results)
        {
            result.IsValid.ShouldBe(valid);
            result.Errors.Count.ShouldBe(valid ? 0 : 1);
        }
    }

    [Fact]
    public async Task Rules_Cannot_Be_Added_After_The_First_Validation()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(_ => true));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        var exception = Should.Throw<InvalidOperationException>(() => validator.RuleFor(x => x.Name));

        exception.Message.ShouldBe(ExpectedMessages.Frozen);
        Should.Throw<InvalidOperationException>(() => validator.RuleForEach(x => x.Tags));
        Should.Throw<InvalidOperationException>(() => validator.When(_ => true));
        Should.Throw<InvalidOperationException>(() => validator.When(_ => true, _ => { }));
        Should.Throw<InvalidOperationException>(() => validator.Include(new TestValidator<Person>(_ => { })));
        Should.Throw<InvalidOperationException>(() => validator.Include<TestIncluded>());
    }

    [Fact]
    public async Task Kept_Rule_Builder_Cannot_Change_After_The_First_Validation()
    {
        IRuleBuilder<Person, string> builder = null!;
        var validator = new TestValidator<Person>(v => builder = v.RuleFor(x => x.Name));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => builder.MaxLength(1));
        Should.Throw<InvalidOperationException>(() => builder.Must(_ => true));
        Should.Throw<InvalidOperationException>(() => builder.StopOnFirstFailure());
        Should.Throw<InvalidOperationException>(() => builder.WithName("x"));
        Should.Throw<InvalidOperationException>(() => builder.WithName(_ => "x"));
        Should.Throw<InvalidOperationException>(() => builder.Custom((_, _) => { }));
        Should.Throw<InvalidOperationException>(() => builder.SetValidator<TestNameValidator>());
        Should.Throw<InvalidOperationException>(() => builder.NotEmpty());
        Should.Throw<InvalidOperationException>(() => builder.RuleFor(x => x.Age));
    }

    [Fact]
    public async Task Kept_Rule_Options_Cannot_Change_After_The_First_Validation()
    {
        IRuleOptions<Person, string> options = null!;
        var validator = new TestValidator<Person>(v => options = v.RuleFor(x => x.Name).Must(_ => true));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => options.WithMessage("x"));
        Should.Throw<InvalidOperationException>(() => options.WithMessage((_, _) => "x"));
        Should.Throw<InvalidOperationException>(() => options.WithErrorCode("x"));
    }

    [Fact]
    public async Task Kept_Item_Rule_Builder_Cannot_Filter_After_The_First_Validation()
    {
        ICollectionRuleBuilder<Person, string> builder = null!;
        var validator = new TestValidator<Person>(v => builder = v.RuleForEach(x => x.Tags));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => builder.Where(_ => true));
    }

    [Fact]
    public async Task Rules_Cannot_Be_Added_To_A_Kept_Condition_Block_After_The_First_Validation()
    {
        IValidationRules<Person> block = null!;
        var validator = new TestValidator<Person>(v => block = v.When(_ => true));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => block.RuleFor(x => x.Name));
        Should.Throw<InvalidOperationException>(() => block.RuleForEach(x => x.Tags));
        Should.Throw<InvalidOperationException>(() => block.Include<TestIncluded>());
    }

    [Fact]
    public void Rules_Cannot_Be_Added_After_Describe()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).MaxLength(5));
        validator.Describe();

        var exception = Should.Throw<InvalidOperationException>(() => validator.RuleFor(x => x.Name));

        exception.Message.ShouldBe(ExpectedMessages.Frozen);
    }

    [Fact]
    public async Task Inline_Rules_Freeze_With_Their_First_Run()
    {
        IValidationRules<Wrapper> block = null!;
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Wrapper).ChildRules(rules => block = rules));
        await validator.ValidateAsync(new Person("Bob", Wrapper: new Wrapper("x")), CancellationToken);

        Should.Throw<InvalidOperationException>(() => block.RuleFor(x => x.Value));
    }

    [Fact]
    public async Task Nullable_Struct_Additions_Are_Refused_After_The_First_Validation()
    {
        IRuleBuilder<Person, Corner> builder = null!;
        var validator = new TestValidator<Person>(v => builder = v.RuleFor(x => x.Corner));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => builder.ChildRules(rules => rules.RuleFor(x => x.X)));
        Should.Throw<InvalidOperationException>(() => builder.SetValidator(new TestValidator<Corner>(_ => { })));
    }

    [Fact]
    public async Task Immutable_Array_Additions_Are_Refused_After_The_First_Validation()
    {
        IRuleBuilder<Person, ImmutableArray<string>> builder = null!;
        var validator = new TestValidator<Person>(v => builder = v.RuleFor(x => x.Items));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => builder.NotEmpty());
        Should.Throw<InvalidOperationException>(() => builder.MaxLength(1));
    }

    [Fact]
    public async Task A_Validator_Included_In_Another_Freezes_When_The_Outer_One_Runs()
    {
        var included = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Must(_ => true));
        var validator = new TestValidator<Person>(v => v.Include(included));
        await validator.ValidateAsync(new Person("Bob"), CancellationToken);

        Should.Throw<InvalidOperationException>(() => included.RuleFor(x => x.Name));
    }

    [Fact]
    public async Task Validation_Stops_Collecting_At_The_Error_Limit()
    {
        var calls = 0;
        var validator = new TestValidator<Batch>(v => v.RuleForEach(x => x.Items).Must(_ =>
        {
            calls++;
            return false;
        }));

        var result = await validator.ValidateAsync(
            Batch.OfSize(1000),
            null,
            new ValidationLimits { MaxErrors = 5 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(Enumerable.Range(0, 5).Select(i => $"Items[{i}]"));
        calls.ShouldBe(5);
    }

    [Fact]
    public async Task Awaiting_Rules_Stop_At_The_Error_Limit()
    {
        var calls = 0;
        var validator = new TestValidator<Batch>(v => v.RuleForEach(x => x.Items).MustAsync(async (_, _) =>
        {
            calls++;
            await Task.Yield();
            return false;
        }));

        var result = await validator.ValidateAsync(
            Batch.OfSize(1000),
            null,
            new ValidationLimits { MaxErrors = 5 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(Enumerable.Range(0, 5).Select(i => $"Items[{i}]"));
        calls.ShouldBe(5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Error_Limit_Holds_Across_Nested_And_Included_Validators(bool awaiting)
    {
        var calls = 0;
        var included = new TestValidator<Person>(v => v.RuleFor(x => x.Age).Must(_ =>
        {
            calls++;
            return false;
        }));
        var validator = new TestValidator<Person>(v =>
        {
            v.RuleFor(x => x.Wrapper).ChildRules(wrapper => wrapper.RuleFor(x => x.Value).MustAsync(async (_, _) =>
            {
                if (awaiting)
                {
                    await Task.Yield();
                }

                return false;
            }));
            v.RuleFor(x => x.Corner).ChildRules(corner =>
            {
                corner.RuleFor(x => x.X).Must(_ => false);
                corner.RuleFor(x => x.Y).Must(_ =>
                {
                    calls++;
                    return false;
                });
            });
            v.Include(included);
        });
        var person = new Person("Bob", Wrapper: new Wrapper("x"), Corner: new Corner(1, 2));

        var result = await validator.ValidateAsync(
            person,
            null,
            new ValidationLimits { MaxErrors = 2 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Wrapper.Value", "Corner.X"]);
        calls.ShouldBe(0);
    }

    [Fact]
    public async Task Error_Limit_Holds_For_A_Validator_Bound_To_Its_Own_Services()
    {
        var calls = 0;
        var bound = new TestValidator<Batch>(v => v.RuleForEach(x => x.Items).Must(_ =>
        {
            calls++;
            return false;
        }));
        var validator = new TestValidator<Batch>(v => v.Include(bound.WithServices(new ServiceProviderStub())));

        var result = await validator.ValidateAsync(
            Batch.OfSize(1000),
            null,
            new ValidationLimits { MaxErrors = 3 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Items[0]", "Items[1]", "Items[2]"]);
        calls.ShouldBe(3);
    }

    [Fact]
    public async Task Error_Limit_Drops_The_Failures_Of_Another_Validator_Past_It()
    {
        var validator = new TestValidator<Batch>(v => v.Include(new FailingEveryItem()));

        var result = await validator.ValidateAsync(
            Batch.OfSize(1000),
            null,
            new ValidationLimits { MaxErrors = 3 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Items[0]", "Items[1]", "Items[2]"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Error_Limit_Stops_A_Chain_Before_Its_Next_Rule(bool awaiting)
    {
        var calls = 0;
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name)
            .MustAsync(async (_, _) =>
            {
                if (awaiting)
                {
                    await Task.Yield();
                }

                return false;
            })
            .Must(_ =>
            {
                calls++;
                return false;
            }));

        var result = await validator.ValidateAsync(
            new Person("Bob"),
            null,
            new ValidationLimits { MaxErrors = 1 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Name"]);
        calls.ShouldBe(0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Error_Limit_Stops_Enumerating_A_Sequence(bool awaiting)
    {
        var feed = new Feed();
        var validator = new TestValidator<Feed>(v => v.RuleForEach(x => x.Items).MustAsync(async (_, _) =>
        {
            if (awaiting)
            {
                await Task.Yield();
            }

            return false;
        }));

        var result = await validator.ValidateAsync(
            feed,
            null,
            new ValidationLimits { MaxErrors = 3 },
            CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Items[0]", "Items[1]", "Items[2]"]);
        feed.Enumerated.ShouldBe(3);
    }

    [Fact]
    public async Task Error_Limit_Drops_The_Failures_A_Rule_Adds_Past_It()
    {
        var validator = new TestValidator<Person>(v => v.RuleFor(x => x.Name).Custom((_, context) =>
        {
            context.AddFailure("a");
            context.AddFailure("b");
        }));

        var result = await validator.ValidateAsync(
            new Person("Bob"),
            null,
            new ValidationLimits { MaxErrors = 1 },
            CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "a")]);
    }

    [Fact]
    public void Limits_Below_One_Are_Rejected()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new ValidationLimits { MaxErrors = 0 });
        Should.Throw<ArgumentOutOfRangeException>(() => new ValidationLimits { MaxDepth = 0 });
        Should.Throw<ArgumentOutOfRangeException>(() => new ValidationLimits { MaxObjects = 0 });
    }

    private sealed record Wrapper(string Value);

    private readonly record struct Corner(int X, int Y);

    private sealed record Batch(List<int> Items)
    {
        public static Batch OfSize(int count) => new([.. Enumerable.Range(0, count)]);
    }

    private sealed class Feed
    {
        public int Enumerated { get; private set; }

        public IEnumerable<int> Items
        {
            get
            {
                for (var i = 0; i < 1000; i++)
                {
                    Enumerated++;
                    yield return i;
                }
            }
        }
    }

    private sealed class FailingEveryItem : IValidator<Batch>
    {
        public ValueTask<ValidationResult> ValidateAsync(
            Batch instance,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(new ValidationResult(
                instance.Items.Select(item => new ValidationError($"Items[{item}]", "'Item' is invalid."))));
    }

    private sealed class TestIncluded : Validator<Person>;

    private sealed class TestNameValidator : Validator<string>;

    private sealed record Person(
        string Name,
        string? Nickname = null,
        int Age = 30,
        List<string>? Tags = null,
        Wrapper? Wrapper = null,
        Corner? Corner = null,
        ImmutableArray<string> Items = default);
}
