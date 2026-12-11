using FluentEndpoints.Validation.Tests.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class NestedValidatorTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SetValidator_Prefixes_Nested_Paths()
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Shipping).SetValidator(new AddressValidator()));

        var result = await validator.ValidateAsync(new Order(new Address("", []), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Shipping.City", "'City' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Generic_SetValidator_Uses_A_Shared_Instance()
    {
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Shipping).SetValidator<AddressValidator>());

        var result = await validator.ValidateAsync(new Order(new Address("", []), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Shipping.City", "'City' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Null_Nested_Object_Is_Skipped_Unless_Required()
    {
        var optional = new TestValidator<Order>(v => v.RuleFor(x => x.Shipping).SetValidator(new AddressValidator()));
        var required = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping)
                .NotNull()
                .SetValidator(new AddressValidator()));

        var skipped = await optional.ValidateAsync(new Order(null, []), CancellationToken);
        var missing = await required.ValidateAsync(new Order(null, []), CancellationToken);

        skipped.ShouldBeSameAs(ValidationResult.Success);
        missing.Errors.ShouldBe([new ValidationError("Shipping", "'Shipping' is required.", "NotNull")]);
    }

    [Fact]
    public async Task ChildRules_Apply_To_Collection_Items()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Items).ChildRules(item => item.RuleFor(x => x.Price).GreaterThan(0)));
        var order = new Order(null, [new Line("a", 1), new Line("b", 0)]);

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Items[1].Price", "'Price' must be greater than 0.", "GreaterThan"),
        ]);
    }

    [Fact]
    public async Task Chains_Continued_Inside_ChildRules_Keep_The_Nested_Path()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleFor(x => x.City).NotEmpty()
                    .RuleFor(x => x.Lines).NotEmpty()));

        var result = await validator.ValidateAsync(new Order(new Address("", []), []), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Shipping.City", "'City' must not be empty.", "NotEmpty"),
            new ValidationError("Shipping.Lines", "'Lines' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Recursive_Validators_Follow_The_Tree()
    {
        var tree = new Node("root",
        [
            new Node("a",
            [
                new Node("b", []),
                new Node("", []),
            ]),
        ]);

        var result = await new NodeValidator().ValidateAsync(tree, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Children[1].Name", "'Name' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Cyclic_Graph_Validates_An_Instance_Once_On_Each_Path()
    {
        var root = new Node("", []);
        var child = new Node("", [root]);
        root.Children.Add(child);
        root.Children.Add(root);

        var result = await new NodeValidator().ValidateAsync(root, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Cyclic_Graph_Ends_With_Awaiting_Rules()
    {
        var root = new Node("", []);
        var child = new Node("", [root]);
        root.Children.Add(child);

        var result = await new AwaitingNodeValidator().ValidateAsync(root, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' is invalid."),
            new ValidationError("Children[0].Name", "'Name' is invalid."),
        ]);
    }

    [Fact]
    public async Task Cycle_Below_The_Root_Ends_At_The_Repeated_Object()
    {
        var first = new Node("", []);
        var second = new Node("", [first]);
        first.Children.Add(second);
        var root = new Node("root", [first]);

        var result = await new NodeValidator().ValidateAsync(root, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[0].Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Object_Level_Nesting_Runs_On_The_Same_Object()
    {
        var nested = new TestValidator<Node>(v => v.RuleFor(x => x).SetValidator(new NodeValidator()));
        var childRules = new TestValidator<Node>(v =>
            v.RuleFor(x => x).ChildRules(c => c.RuleFor(x => x.Name).NotEmpty()));

        var nestedResult = await nested.ValidateAsync(new Node("", []), CancellationToken);
        var childRulesResult = await childRules.ValidateAsync(new Node("", []), CancellationToken);

        nestedResult.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
        childRulesResult.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Nesting_A_Validator_In_Itself_At_The_Object_Throws()
    {
        var validator = new TestValidator<Node>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x).SetValidator(v);
        });

        var fromInstance = validator.ValidateAsync(new Node("a", []), CancellationToken).AsTask();
        var fromType = new SelfNestingNodeValidator().ValidateAsync(new Node("a", []), CancellationToken).AsTask();

        var instanceException = await Should.ThrowAsync<InvalidOperationException>(fromInstance);
        var typeException = await Should.ThrowAsync<InvalidOperationException>(fromType);
        instanceException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Node>)));
        typeException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(SelfNestingNodeValidator)));
    }

    [Fact]
    public async Task Nesting_A_Validator_In_Itself_At_The_Object_After_An_Awaiting_Rule_Throws_After_33_Runs()
    {
        var instanceProbe = new Probe(passes: true);
        var typeProbe = new Probe(passes: true);
        var validator = new TestValidator<Subject>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.RuleFor(x => x).SetValidator(v);
        });

        var fromInstance = validator.ValidateAsync(new Subject(instanceProbe), CancellationToken).AsTask();
        var fromType = new AwaitingSelfNestingValidator()
            .ValidateAsync(new Subject(typeProbe), CancellationToken)
            .AsTask();

        var instanceException = await Should.ThrowAsync<InvalidOperationException>(fromInstance);
        var typeException = await Should.ThrowAsync<InvalidOperationException>(fromType);
        instanceException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Subject>)));
        typeException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(AwaitingSelfNestingValidator)));
        instanceProbe.Runs.ShouldBe(33);
        typeProbe.Runs.ShouldBe(33);
    }

    [Fact]
    public async Task Nesting_A_Struct_Validator_In_Itself_At_The_Object_Throws()
    {
        var probe = new Probe(passes: true);
        var synchronous = new TestValidator<Mark>(v =>
        {
            v.RuleFor(x => x.Probe).NotNull();
            v.RuleFor(x => x).SetValidator(v);
        });
        var awaiting = new TestValidator<Mark>(v =>
        {
            v.RuleFor(x => x.Probe).MustAsync((p, _) => p.RunAsync());
            v.RuleFor(x => x).SetValidator(v);
        });

        var fromSynchronous = synchronous.ValidateAsync(new Mark(probe), CancellationToken).AsTask();
        var fromAwaiting = awaiting.ValidateAsync(new Mark(probe), CancellationToken).AsTask();

        var synchronousException = await Should.ThrowAsync<InvalidOperationException>(fromSynchronous);
        var awaitingException = await Should.ThrowAsync<InvalidOperationException>(fromAwaiting);
        synchronousException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Mark>)));
        awaitingException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(TestValidator<Mark>)));
        probe.Runs.ShouldBe(33);
    }

    [Fact]
    public async Task A_Base_Validator_Nesting_A_Derived_One_That_Includes_It_Throws_Only_For_The_Derived_Type()
    {
        var validator = new PersonValidator();

        var employee = validator.ValidateAsync(new Employee("Ann", "Sales"), CancellationToken).AsTask();
        var person = await validator.ValidateAsync(new Person("Ann"), CancellationToken);

        var exception = await Should.ThrowAsync<InvalidOperationException>(employee);
        exception.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(EmployeeValidator)));
        person.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task A_Self_Nesting_Validator_Throws_When_Reached_Through_A_Member_Or_An_Item()
    {
        var throughMember = new TestValidator<Tree>(v =>
            v.RuleFor(x => x.Root).SetValidator<SelfNestingNodeValidator>());
        var throughItem = new TestValidator<Node>(v =>
            v.RuleForEach(x => x.Children).SetValidator<SelfNestingNodeValidator>());

        var fromMember = throughMember.ValidateAsync(new Tree(new Node("a", [])), CancellationToken).AsTask();
        var fromItem = throughItem.ValidateAsync(new Node("a", [new Node("b", [])]), CancellationToken).AsTask();

        var memberException = await Should.ThrowAsync<InvalidOperationException>(fromMember);
        var itemException = await Should.ThrowAsync<InvalidOperationException>(fromItem);
        memberException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(SelfNestingNodeValidator)));
        itemException.Message.ShouldBe(ExpectedMessages.NestedTooDeep(typeof(SelfNestingNodeValidator)));
    }

    [Fact]
    public async Task The_Count_Starts_Again_At_Every_Item_Of_A_Deep_Tree()
    {
        var chain = new Node("", []);
        for (var level = 0; level < 100; level++)
        {
            chain = new Node("node", [chain]);
        }

        var result = await new LayeredNodeValidator().ValidateAsync(chain, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError(
                $"{string.Concat(Enumerable.Repeat("Children[0].", 100))}Name",
                "'Name' must not be empty.",
                "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Object_Level_Nesting_Keeps_The_Paths_Of_Members_And_Items()
    {
        var belowMember = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleFor(x => x).SetValidator(new AddressValidator())));
        var belowItem = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Items).ChildRules(item =>
                item.RuleFor(x => x).ChildRules(line => line.RuleFor(x => x.Price).GreaterThan(0))));
        var twoLevelsDown = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleForEach(x => x.Lines).ChildRules(line =>
                    line.RuleFor(x => x).ChildRules(same =>
                        same.RuleFor(x => x).ChildRules(again => again.RuleFor(x => x.Sku).NotEmpty())))));
        var memberBelowNest = new TestValidator<Order>(v =>
            v.RuleFor(x => x).ChildRules(order =>
                order.RuleFor(x => x.Shipping).ChildRules(shipping =>
                    shipping.RuleFor(x => x).ChildRules(same =>
                        same.RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(x => x.Sku).NotEmpty())))));
        var order = new Order(
            new Address("", [new Line("a", 1), new Line("b", 1), new Line("", 1)]),
            [new Line("a", 1), new Line("b", 0)]);

        var belowMemberResult = await belowMember.ValidateAsync(order, CancellationToken);
        var belowItemResult = await belowItem.ValidateAsync(order, CancellationToken);
        var twoLevelsDownResult = await twoLevelsDown.ValidateAsync(order, CancellationToken);
        var memberBelowNestResult = await memberBelowNest.ValidateAsync(order, CancellationToken);

        belowMemberResult.Errors.ShouldBe(
            [new ValidationError("Shipping.City", "'City' must not be empty.", "NotEmpty")]);
        belowItemResult.Errors.ShouldBe(
            [new ValidationError("Items[1].Price", "'Price' must be greater than 0.", "GreaterThan")]);
        twoLevelsDownResult.Errors.ShouldBe(
            [new ValidationError("Shipping.Lines[2].Sku", "'Sku' must not be empty.", "NotEmpty")]);
        memberBelowNestResult.Errors.ShouldBe(
            [new ValidationError("Shipping.Lines[2].Sku", "'Sku' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Object_Level_Nesting_Is_Not_Charged_To_The_Limits()
    {
        var validator = new TestValidator<Node>(v => v.RuleFor(x => x).SetValidator(new NodeValidator()));

        var result = await validator.ValidateAsync(
            new Node("", []),
            null,
            new ValidationLimits { MaxObjects = 1, MaxDepth = 1 },
            CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Awaiting_Item_Rules_Stop_When_The_Call_Is_Cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Items).MustAsync((_, _) => new ValueTask<bool>(gate.Task)));
        var order = new Order(null, [new Line("a", 1), new Line("b", 1), new Line("c", 1)]);

        var validation = validator.ValidateAsync(order, cancellation.Token).AsTask();
        gate.SetResult(true);

        await Should.ThrowAsync<OperationCanceledException>(validation);
    }

    [Fact]
    public async Task Nesting_Deeper_Than_The_Limit_Fails_The_Call_Once()
    {
        var chain = new Node("", []);
        for (var level = 0; level < 5; level++)
        {
            chain = new Node("", [chain]);
        }

        var result = await new NodeValidator().ValidateAsync(
            chain,
            null,
            new ValidationLimits { MaxDepth = 3 },
            CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[0].Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[0].Children[0].Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("", TooLarge),
        ]);
    }

    [Fact]
    public async Task Nesting_Whose_Rules_Await_On_Every_Level_Passes_The_Stack_Guard_But_Not_The_Depth_Limit()
    {
        var chain = new Node("leaf", []);
        for (var level = 0; level < 20_000; level++)
        {
            chain = new Node("node", [chain]);
        }

        var synchronous = new TestValidator<Node>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleForEach(x => x.Children).SetValidator(v);
        });
        var awaiting = new TestValidator<Node>(v =>
        {
            v.RuleFor(x => x.Name).MustAsync(async (_, _) =>
            {
                await Task.Yield();
                return true;
            });
            v.RuleForEach(x => x.Children).SetValidator(v);
        });

        var guarded = synchronous.ValidateAsync(chain, CancellationToken).AsTask();
        var unbounded = await awaiting.ValidateAsync(chain, CancellationToken);
        var bounded = await awaiting.ValidateAsync(
            chain,
            null,
            new ValidationLimits { MaxDepth = 64 },
            CancellationToken);

        await Should.ThrowAsync<InsufficientExecutionStackException>(guarded);
        unbounded.ShouldBeSameAs(ValidationResult.Success);
        bounded.Errors.ShouldBe([new ValidationError("", TooLarge)]);
    }

    [Fact]
    public async Task More_Nested_Objects_Than_The_Limit_Fail_The_Call_Once()
    {
        var shared = new Node("leaf", []);
        var root = new Node("root", [shared, shared, shared, shared]);

        var within = await new NodeValidator().ValidateAsync(
            root,
            null,
            new ValidationLimits { MaxObjects = 8 },
            CancellationToken);
        var beyond = await new NodeValidator().ValidateAsync(
            root,
            null,
            new ValidationLimits { MaxObjects = 7 },
            CancellationToken);

        within.ShouldBeSameAs(ValidationResult.Success);
        beyond.Errors.ShouldBe([new ValidationError("", TooLarge)]);
    }

    [Fact]
    public async Task Collection_Items_Count_Toward_The_Object_Limit()
    {
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Items).Must(_ => true));
        var order = new Order(null, [new Line("a", 1), new Line("b", 1), new Line("c", 1)]);

        var within = await validator.ValidateAsync(
            order,
            null,
            new ValidationLimits { MaxObjects = 3 },
            CancellationToken);
        var beyond = await validator.ValidateAsync(
            order,
            null,
            new ValidationLimits { MaxObjects = 2 },
            CancellationToken);

        within.ShouldBeSameAs(ValidationResult.Success);
        beyond.Errors.ShouldBe([new ValidationError("", TooLarge)]);
    }

    [Fact]
    public async Task Struct_Nesting_Counts_Toward_The_Depth_Limit()
    {
        List<Cell> cells = [];
        cells.Add(new Cell("a", cells));

        var result = await new CellValidator().ValidateAsync(
            new Cell("root", cells),
            null,
            new ValidationLimits { MaxDepth = 8 },
            CancellationToken);

        result.Errors.ShouldBe([new ValidationError("", TooLarge)]);
    }

    [Fact]
    public async Task A_Bound_Validator_Shares_The_Limits_Of_The_Call()
    {
        var bound = new NodeValidator().WithServices(new ServiceCollection().BuildServiceProvider());
        var validator = new TestValidator<Node>(v => v.RuleForEach(x => x.Children).SetValidator(bound));
        var root = new Node("root", [.. Enumerable.Range(0, 20).Select(_ => new Node("", []))]);

        var result = await validator.ValidateAsync(
            root,
            null,
            new ValidationLimits { MaxObjects = 5 },
            CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[1].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("", TooLarge),
        ]);
    }

    [Fact]
    public async Task Same_Instance_On_Two_Branches_Is_Validated_On_Both()
    {
        var shared = new Node("", []);
        var root = new Node("root", [shared, shared]);

        var result = await new NodeValidator().ValidateAsync(root, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[1].Name", "'Name' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Awaiting_Rules_Stop_When_The_Call_Is_Cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var validator = new TestValidator<Node>(v =>
        {
            v.RuleFor(x => x.Name).MustAsync((_, _) => new ValueTask<bool>(gate.Task));
            v.RuleForEach(x => x.Children).SetValidator<NodeValidator>();
        });

        var validation = validator.ValidateAsync(BranchingTree(), cancellation.Token).AsTask();
        gate.SetResult(true);

        await Should.ThrowAsync<OperationCanceledException>(validation);
    }

    [Fact]
    public async Task Recursive_Validators_Report_Every_Branch_At_Its_Own_Path()
    {
        var result = await new NodeValidator().ValidateAsync(BranchingTree(), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[1].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[1].Children[1].Name", "'Name' must not be empty.", "NotEmpty"),
            new ValidationError("Children[2].Children[0].Children[0].Name", "'Name' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Awaiting_Rules_Report_Every_Branch_At_Its_Own_Path()
    {
        var result = await new AwaitingNodeValidator().ValidateAsync(BranchingTree(), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Children[0].Children[0].Name", "'Name' is invalid."),
            new ValidationError("Children[1].Name", "'Name' is invalid."),
            new ValidationError("Children[1].Children[1].Name", "'Name' is invalid."),
            new ValidationError("Children[2].Children[0].Children[0].Name", "'Name' is invalid."),
        ]);
    }

    [Fact]
    public async Task Paths_Join_Across_Nested_Objects_And_Collections()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleForEach(x => x.Lines).ChildRules(line =>
                    line.RuleFor(x => x.Sku).NotEmpty())));
        var order = new Order(new Address("Paris", [new Line("a", 1), new Line("b", 1), new Line("", 1)]), []);

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Shipping.Lines[2].Sku", "'Sku' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Foreign_Validator_Errors_Are_Prefixed_And_Kept()
    {
        var foreign = new StubValidator(new ValidationError("City", "bad", "C"), new ValidationError("", "whole"));
        var validator = new TestValidator<Order>(v => v.RuleFor(x => x.Shipping).SetValidator(foreign));

        var result = await validator.ValidateAsync(new Order(new Address("Paris", []), []), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Shipping.City", "bad", "C"),
            new ValidationError("Shipping", "whole"),
        ]);
    }

    [Fact]
    public async Task Async_Nested_Rules_Keep_Declaration_Order()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Shipping).ChildRules(shipping =>
                shipping.RuleFor(x => x.City).MustAsync(async (_, _) =>
                {
                    await Task.Yield();
                    return false;
                }));
            v.RuleFor(x => x.Items).Must(_ => false);
        });

        var result = await validator.ValidateAsync(new Order(new Address("Paris", []), []), CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Shipping.City", "Items"]);
    }

    [Fact]
    public async Task StopOnFirstFailure_Skips_The_Nested_Validator()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleFor(x => x.Shipping)
                .Must(_ => false)
                .SetValidator(new ThrowingValidator())
                .StopOnFirstFailure());

        var result = await validator.ValidateAsync(new Order(new Address("Paris", []), []), CancellationToken);

        result.Errors.Count.ShouldBe(1);
    }

    [Fact]
    public void Describe_Leaves_Out_Nested_Rules()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Shipping).ChildRules(shipping => shipping.RuleFor(x => x.City).MaxLength(10));
            v.RuleFor(x => x.Shipping).SetValidator<AddressValidator>();
        });

        validator.Describe().ShouldBeEmpty();
    }

    [Fact]
    public async Task SetValidator_Nests_A_Nullable_Struct_At_Its_Own_Path()
    {
        var validator = new TestValidator<Shape>(v =>
            v.RuleFor(x => x.Origin)
                .NotNull()
                .SetValidator(new PointValidator()));

        var result = await validator.ValidateAsync(new Shape(new Point(-1, 0), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Origin.X", "'X' must be greater than 0.", "GreaterThan")]);
    }

    [Fact]
    public async Task SetValidator_And_ChildRules_Nest_A_Nullable_Struct()
    {
        var validator = new TestValidator<Shape>(v =>
            v.RuleFor(x => x.Origin)
                .SetValidator(new PointValidator())
                .ChildRules(point => point.RuleFor(x => x.Y).GreaterThanOrEqualTo(0)));

        var result = await validator.ValidateAsync(new Shape(new Point(-1, -1), []), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Origin.X", "'X' must be greater than 0.", "GreaterThan"),
            new ValidationError("Origin.Y", "'Y' must be greater than or equal to 0.", "GreaterThanOrEqualTo"),
        ]);
    }

    [Fact]
    public async Task Null_Nullable_Struct_Is_Skipped()
    {
        var validator = new TestValidator<Shape>(v => v.RuleFor(x => x.Origin).SetValidator(new PointValidator()));

        var result = await validator.ValidateAsync(new Shape(null, []), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Nullable_Struct_Items_Nest_At_Their_Index()
    {
        var validator = new TestValidator<Shape>(v => v.RuleForEach(x => x.Corners).SetValidator(new PointValidator()));

        var result = await validator.ValidateAsync(new Shape(null, [null, new Point(-1, 0)]), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Corners[1].X", "'X' must be greater than 0.", "GreaterThan")]);
    }

    [Fact]
    public async Task ChildRules_On_A_Nullable_Struct_Validate_The_Struct_Itself()
    {
        var validator = new TestValidator<Shape>(v =>
            v.RuleFor(x => x.Origin).ChildRules(point => point.RuleFor(x => x).Must(p => p != default)));

        var result = await validator.ValidateAsync(new Shape(new Point(0, 0), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Origin", "'Point' is invalid.")]);
    }

    [Fact]
    public async Task ChildRules_Reach_The_Value_Of_A_Nullable_Strongly_Typed_Id()
    {
        var validator = new TestValidator<Account>(v =>
            v.RuleFor(x => x.Owner).ChildRules(id => id.RuleFor(x => x.Value).NotEmpty()));

        var result = await validator.ValidateAsync(new Account(new UserId(Guid.Empty)), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Owner.Value", "'Value' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Derived_Validator_Runs_For_Its_Runtime_Type()
    {
        var validator = new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Main).SetDerivedValidator<Disc, DiscValidator>());

        var result = await validator.ValidateAsync(new Canvas(new Disc(-1), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Main.Radius", "'Radius' must be greater than 0.", "GreaterThan")]);
    }

    [Fact]
    public async Task Other_Runtime_Types_And_Null_Pass_A_Derived_Validator()
    {
        var validator = new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Main).SetDerivedValidator<Disc, DiscValidator>());

        var other = await validator.ValidateAsync(new Canvas(new Box(0), []), CancellationToken);
        var missing = await validator.ValidateAsync(new Canvas(null, []), CancellationToken);

        other.ShouldBeSameAs(ValidationResult.Success);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Derived_Validators_Run_For_Collection_Items()
    {
        var validator = new TestValidator<Canvas>(v =>
            v.RuleForEach(x => x.Figures)
                .SetDerivedValidator<Disc, DiscValidator>()
                .SetDerivedValidator(new BoxValidator()));
        var canvas = new Canvas(null, [new Disc(1), new Box(0), new Disc(-1)]);

        var result = await validator.ValidateAsync(canvas, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Figures[1].Side", "'Side' must be greater than 0.", "GreaterThan"),
            new ValidationError("Figures[2].Radius", "'Radius' must be greater than 0.", "GreaterThan"),
        ]);
    }

    [Fact]
    public async Task StopOnFirstFailure_Counts_A_Derived_Step()
    {
        var validator = new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Main)
                .StopOnFirstFailure()
                .SetDerivedValidator<Disc, DiscValidator>()
                .Must(_ => false));

        var result = await validator.ValidateAsync(new Canvas(new Disc(-1), []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Main.Radius", "'Radius' must be greater than 0.", "GreaterThan")]);
    }

    [Fact]
    public async Task A_Value_Of_Another_Runtime_Type_Is_Not_Charged_To_The_Limits()
    {
        var validator = new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Main)
                .SetDerivedValidator<Disc, DiscValidator>()
                .SetDerivedValidator<Disc, DiscValidator>()
                .SetDerivedValidator<Disc, DiscValidator>());
        var box = new Canvas(new Box(1), []);
        var disc = new Canvas(new Disc(1), []);
        var limits = new ValidationLimits { MaxObjects = 1 };

        var skipped = await validator.ValidateAsync(box, null, limits, CancellationToken);
        var charged = await validator.ValidateAsync(disc, null, limits, CancellationToken);

        skipped.ShouldBeSameAs(ValidationResult.Success);
        charged.Errors.ShouldBe([new ValidationError("", TooLarge)]);
    }

    [Fact]
    public async Task A_Derived_Validator_Stops_At_A_Cycle()
    {
        var ring = new Ring(-1);
        ring.Inner = ring;
        var validator = new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Main).SetDerivedValidator<Ring, RingValidator>());

        var result = await validator.ValidateAsync(new Canvas(ring, []), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Main.Radius", "'Radius' must be greater than 0.", "GreaterThan")]);
    }

    [Fact]
    public async Task Both_Derived_Forms_Work_Through_A_Covariant_Builder()
    {
        var instance = new TestValidator<Canvas>(v =>
        {
            IRuleBuilder<Canvas, Figure> figure = v.RuleFor(x => x.Round);
            figure.SetDerivedValidator(new DiscValidator());
        });
        var generic = new TestValidator<Canvas>(v =>
        {
            IRuleBuilder<Canvas, Figure> figure = v.RuleFor(x => x.Round);
            figure.SetDerivedValidator<Disc, DiscValidator>();
        });
        var canvas = new Canvas(null, []) { Round = new Disc(-1) };

        var fromInstance = await instance.ValidateAsync(canvas, CancellationToken);
        var fromGeneric = await generic.ValidateAsync(canvas, CancellationToken);

        var expected = new ValidationError("Round.Radius", "'Radius' must be greater than 0.", "GreaterThan");
        fromInstance.Errors.ShouldBe([expected]);
        fromGeneric.Errors.ShouldBe([expected]);
    }

    [Fact]
    public void A_Derived_Type_Must_Derive_From_The_Property_Type()
    {
        var declare = () => new TestValidator<Canvas>(v =>
            v.RuleFor(x => x.Tag).SetDerivedValidator<Disc, DiscValidator>());

        declare.ShouldThrow<InvalidOperationException>().Message
            .ShouldBe($"'{typeof(Disc)}' is not '{typeof(string)}' or a type derived from it.");
    }

    [Fact]
    public void A_Sibling_Type_Throws_Through_A_Covariant_Builder()
    {
        var declare = () => new TestValidator<Canvas>(v =>
        {
            IRuleBuilder<Canvas, Figure> figure = v.RuleFor(x => x.Round);
            figure.SetDerivedValidator(new BoxValidator());
        });

        declare.ShouldThrow<InvalidOperationException>().Message
            .ShouldBe($"'{typeof(Box)}' is not '{typeof(Disc)}' or a type derived from it.");
    }

    private const string TooLarge = "The value is nested too deeply or holds too many objects to validate.";

    private sealed record Line(string Sku, decimal Price);

    private sealed record Address(string City, List<Line> Lines);

    private sealed record Order(Address? Shipping, List<Line> Items);

    private sealed record Node(string Name, List<Node> Children);

    private sealed record Tree(Node Root);

    private sealed record Subject(Probe Probe);

    private readonly record struct Mark(Probe Probe);

    private record Person(string Name);

    private sealed record Employee(string Name, string Department) : Person(Name);

    private readonly record struct Point(int X, int Y);

    private readonly record struct Cell(string Name, List<Cell> Cells);

    private sealed record Shape(Point? Origin, List<Point?> Corners);

    private readonly record struct UserId(Guid Value);

    private sealed record Account(UserId? Owner);

    private abstract record Figure;

    private sealed record Disc(double Radius) : Figure;

    private sealed record Box(double Side) : Figure;

    private sealed record Ring(double Radius) : Figure
    {
        public Figure? Inner { get; set; }
    }

    private sealed record Canvas(Figure? Main, List<Figure> Figures)
    {
        public string Tag { get; } = "";

        public Disc? Round { get; init; }
    }

    private static Node BranchingTree() => new("root",
    [
        new Node("a",
        [
            new Node("", []),
            new Node("b", []),
        ]),
        new Node("",
        [
            new Node("c", []),
            new Node("", []),
        ]),
        new Node("d",
        [
            new Node("e",
            [
                new Node("", []),
            ]),
        ]),
    ]);

    private sealed class AddressValidator : Validator<Address>
    {
        public AddressValidator() => RuleFor(x => x.City).NotEmpty();
    }

    private sealed class CellValidator : Validator<Cell>
    {
        public CellValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleForEach(x => x.Cells).SetValidator<CellValidator>();
        }
    }

    private sealed class DiscValidator : Validator<Disc>
    {
        public DiscValidator() => RuleFor(x => x.Radius).GreaterThan(0);
    }

    private sealed class BoxValidator : Validator<Box>
    {
        public BoxValidator() => RuleFor(x => x.Side).GreaterThan(0);
    }

    private sealed class RingValidator : Validator<Ring>
    {
        public RingValidator()
        {
            RuleFor(x => x.Radius).GreaterThan(0);
            RuleFor(x => x.Inner).SetDerivedValidator<Ring, RingValidator>();
        }
    }

    private sealed class PointValidator : Validator<Point>
    {
        public PointValidator() => RuleFor(x => x.X).GreaterThan(0);
    }

    private sealed class NodeValidator : Validator<Node>
    {
        public NodeValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleForEach(x => x.Children).SetValidator<NodeValidator>();
        }
    }

    private sealed class AwaitingNodeValidator : Validator<Node>
    {
        public AwaitingNodeValidator()
        {
            RuleFor(x => x.Name).MustAsync(async (name, _) =>
            {
                await Task.Yield();
                return name.Length > 0;
            });
            RuleForEach(x => x.Children).SetValidator<AwaitingNodeValidator>();
        }
    }

    private sealed class SelfNestingNodeValidator : Validator<Node>
    {
        public SelfNestingNodeValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x).SetValidator<SelfNestingNodeValidator>();
        }
    }

    private sealed class AwaitingSelfNestingValidator : Validator<Subject>
    {
        public AwaitingSelfNestingValidator()
        {
            RuleFor(x => x.Probe).MustAsync((probe, _) => probe.RunAsync());
            RuleFor(x => x).SetValidator<AwaitingSelfNestingValidator>();
        }
    }

    private sealed class PersonValidator : Validator<Person>
    {
        public PersonValidator()
        {
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x).SetDerivedValidator<Employee, EmployeeValidator>();
        }
    }

    private sealed class EmployeeValidator : Validator<Employee>
    {
        public EmployeeValidator() => Include<PersonValidator>();
    }

    private sealed class LayeredNodeValidator : Validator<Node>
    {
        public LayeredNodeValidator()
        {
            Include<NodeNameRules>();
            RuleFor(x => x).SetValidator<NodeChildrenRules>();
        }
    }

    private sealed class NodeNameRules : Validator<Node>
    {
        public NodeNameRules() => RuleFor(x => x.Name).NotEmpty();
    }

    private sealed class NodeChildrenRules : Validator<Node>
    {
        public NodeChildrenRules() => RuleForEach(x => x.Children).SetValidator<LayeredNodeValidator>();
    }

    private sealed class StubValidator(params ValidationError[] errors) : IValidator<Address>
    {
        public ValueTask<ValidationResult> ValidateAsync(
            Address instance,
            CancellationToken cancellationToken = default) =>
            new(new ValidationResult(errors));
    }

    private sealed class ThrowingValidator : IValidator<Address>
    {
        public ValueTask<ValidationResult> ValidateAsync(
            Address instance,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException();
    }
}
