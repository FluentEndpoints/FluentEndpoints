using System.Collections;
using System.Collections.Immutable;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class CollectionTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Item_Failures_Carry_The_Item_Index()
    {
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(Order.Valid with { Tags = ["ok", "", "x"] }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags[1]", "'Tags' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Null_Collection_Is_Skipped()
    {
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(Order.Valid with { Tags = null! }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Null_Items_Reach_Only_Presence_Rules()
    {
        var order = Order.Valid with { Lines = [new Line("sku"), null] };
        var skipped = new TestValidator<Order>(v => v.RuleForEach(x => x.Lines).Must(_ => true));
        var required = new TestValidator<Order>(v => v.RuleForEach(x => x.Lines).NotNull());

        var skippedResult = await skipped.ValidateAsync(order, CancellationToken);
        var requiredResult = await required.ValidateAsync(order, CancellationToken);

        skippedResult.ShouldBeSameAs(ValidationResult.Success);
        requiredResult.Errors.ShouldBe([new ValidationError("Lines[1]", "'Lines' is required.", "NotNull")]);
    }

    [Fact]
    public async Task Nullable_Items_Give_A_Non_Nullable_Builder()
    {
        var validator = new TestValidator<Order>(v =>
        {
            IRuleBuilder<Order, string> notes = v.RuleForEach(x => x.Notes);
            notes.NotEmpty();
        });

        var result = await validator.ValidateAsync(Order.Valid with { Notes = ["a", null, ""] }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Notes[1]", "'Notes' must not be empty.", "NotEmpty"),
            new ValidationError("Notes[2]", "'Notes' must not be empty.", "NotEmpty"),
        ]);
    }

    [Fact]
    public async Task Collection_Is_Enumerated_Once_And_Disposed()
    {
        var codes = new TrackingEnumerable("a", "", "c");
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Codes).NotEmpty());

        var result = await validator.ValidateAsync(Order.Valid with { Codes = codes }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Codes[1]", "'Codes' must not be empty.", "NotEmpty")]);
        codes.Enumerations.ShouldBe(1);
        codes.Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task Collection_Is_Disposed_After_Async_Items()
    {
        var codes = new TrackingEnumerable("a", "bad", "c");
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Codes).MustAsync(async (code, _) =>
        {
            await Task.Yield();
            return code != "bad";
        }));

        var result = await validator.ValidateAsync(Order.Valid with { Codes = codes }, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Codes[1]"]);
        codes.Enumerations.ShouldBe(1);
        codes.Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task Async_Item_Rules_Keep_Item_Order()
    {
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Tags).MustAsync(async (tag, _) =>
        {
            await Task.Yield();
            return tag != "bad";
        }));

        var result = await validator.ValidateAsync(Order.Valid with { Tags = ["bad", "ok", "bad"] }, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Tags[0]", "Tags[2]"]);
    }

    [Fact]
    public async Task Where_Validates_Only_Matching_Items_At_Their_Own_Index()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Tags)
                .Where(tag => tag.StartsWith('x'))
                .Must(_ => false));
        var order = Order.Valid with { Tags = ["a", "x1", "b", "x2"] };

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Tags[1]", "Tags[3]"]);
    }

    [Fact]
    public async Task Where_Applies_After_An_Item_Awaits()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Tags)
                .Where(tag => tag.StartsWith('x'))
                .MustAsync(async (_, _) =>
                {
                    await Task.Yield();
                    return false;
                }));

        var result = await validator.ValidateAsync(Order.Valid with { Tags = ["x1", "a", "x2"] }, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Tags[0]", "Tags[2]"]);
    }

    [Fact]
    public async Task Where_Applies_To_Sequences_That_Are_Not_Lists()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Codes)
                .Where(code => code.StartsWith('x'))
                .Must(_ => false));
        var order = Order.Valid with { Codes = new TrackingEnumerable("a", "x1", "x2") };

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Codes[1]", "Codes[2]"]);
    }

    [Fact]
    public async Task Where_Applies_To_Sequences_After_An_Item_Awaits()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Codes)
                .Where(code => code.StartsWith('x'))
                .MustAsync(async (_, _) =>
                {
                    await Task.Yield();
                    return false;
                }));
        var order = Order.Valid with { Codes = new TrackingEnumerable("x1", "a", "x2") };

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.Select(e => e.Path).ShouldBe(["Codes[0]", "Codes[2]"]);
    }

    [Fact]
    public async Task Null_Items_Bypass_Where_And_Reach_Presence_Rules()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Lines)
                .Where(line => line.Sku.Length > 0)
                .NotNull());
        var order = Order.Valid with { Lines = [new Line("a"), null] };

        var result = await validator.ValidateAsync(order, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Lines[1]", "'Lines' is required.", "NotNull")]);
    }

    [Fact]
    public void Describe_Leaves_Out_Filtered_Item_Rules()
    {
        var validator = new TestValidator<Order>(v =>
            v.RuleForEach(x => x.Tags)
                .Where(tag => tag.Length > 0)
                .MaxLength(20));

        validator.Describe().ShouldBeEmpty();
    }

    [Fact]
    public void Item_Rules_Are_Described_As_Collection_Items()
    {
        var validator = new TestValidator<Order>(v => v.RuleForEach(x => x.Tags).MaxLength(20));

        validator.Describe().ShouldBe([new RuleDescription("Tags", new LengthMetadata(null, 20), true)]);
    }

    [Fact]
    public async Task RuleForEach_Skips_A_Default_ImmutableArray()
    {
        var validator = new TestValidator<Basket>(v => v.RuleForEach(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Basket(default), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task RuleForEach_Validates_The_Items_Of_An_ImmutableArray()
    {
        var validator = new TestValidator<Basket>(v => v.RuleForEach(x => x.Tags).NotEmpty());

        var result = await validator.ValidateAsync(new Basket(["a", ""]), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags[1]", "'Tags' must not be empty.", "NotEmpty")]);
    }

    private sealed record Basket(ImmutableArray<string> Tags);

    private sealed record Line(string Sku);

    private sealed record Order(
        IReadOnlyList<string> Tags,
        List<string?> Notes,
        List<Line?> Lines,
        IEnumerable<string> Codes)
    {
        public static Order Valid { get; } = new(["a"], ["a"], [new Line("a")], ["a"]);
    }

    private sealed class TrackingEnumerable(params string[] items) : IEnumerable<string>
    {
        public int Enumerations { get; private set; }

        public bool Disposed { get; private set; }

        public IEnumerator<string> GetEnumerator()
        {
            Enumerations++;
            return new Enumerator(this, ((IEnumerable<string>)items).GetEnumerator());
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Enumerator(TrackingEnumerable owner, IEnumerator<string> inner) : IEnumerator<string>
        {
            public string Current => inner.Current;

            object IEnumerator.Current => Current;

            public bool MoveNext() => inner.MoveNext();

            public void Reset() => inner.Reset();

            public void Dispose()
            {
                owner.Disposed = true;
                inner.Dispose();
            }
        }
    }
}
