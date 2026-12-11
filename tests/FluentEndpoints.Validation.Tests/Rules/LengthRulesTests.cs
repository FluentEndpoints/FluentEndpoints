using System.Collections.Immutable;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class LengthRulesTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("ab")]
    [InlineData("abcdef")]
    public async Task MinLength_Accepts_Strings_Of_At_Least_The_Minimum_Length(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).MinLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    public async Task MinLength_Rejects_Shorter_Strings(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).MinLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Title", "'Title' must be at least 2 characters long.", "MinLength"),
        ]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    public async Task MaxLength_Accepts_Strings_Up_To_The_Maximum_Length(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).MaxLength(3));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("abcd")]
    [InlineData("abcdef")]
    public async Task MaxLength_Rejects_Longer_Strings(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).MaxLength(3));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Title", "'Title' must be at most 3 characters long.", "MaxLength"),
        ]);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("abc")]
    public async Task Length_Accepts_Strings_Within_The_Bounds(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).Length(2, 3));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("abcd")]
    public async Task Length_Rejects_Strings_Outside_The_Bounds(string title)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Title).Length(2, 3));

        var result = await validator.ValidateAsync(Post.Valid with { Title = title }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Title", "'Title' must be between 2 and 3 characters long.", "Length"),
        ]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public async Task MinLength_Accepts_Collections_With_At_Least_The_Minimum_Count(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MinLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task MinLength_Rejects_Smaller_Collections(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MinLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must contain at least 2 items.", "MinLength")]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task MaxLength_Accepts_Collections_Up_To_The_Maximum_Count(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MaxLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public async Task MaxLength_Rejects_Larger_Collections(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MaxLength(2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must contain at most 2 items.", "MaxLength")]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Length_Accepts_Collections_Within_The_Bounds(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).Length(1, 2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task Length_Rejects_Collections_Outside_The_Bounds(int count)
    {
        var validator = new TestValidator<Post>(v => v.RuleFor(x => x.Tags).Length(1, 2));

        var result = await validator.ValidateAsync(Post.Valid with { Tags = Tags(count) }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Tags", "'Tags' must contain between 1 and 2 items.", "Length")]);
    }

    [Fact]
    public async Task Counting_Stops_At_The_Limit()
    {
        var atMost = new TestValidator<Post>(v => v.RuleFor(x => x.Numbers).MaxLength(3));
        var atLeast = new TestValidator<Post>(v => v.RuleFor(x => x.Numbers).MinLength(2));
        var post = Post.Valid with { Numbers = Infinite() };

        var tooMany = await atMost.ValidateAsync(post, CancellationToken);
        var enough = await atLeast.ValidateAsync(post, CancellationToken);

        tooMany.Errors.ShouldBe(
        [
            new ValidationError("Numbers", "'Numbers' must contain at most 3 items.", "MaxLength"),
        ]);
        enough.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public void Length_Rules_Describe_Their_Bounds()
    {
        var validator = new TestValidator<Post>(v =>
        {
            v.RuleFor(x => x.Title)
                .MinLength(1)
                .MaxLength(10)
                .Length(2, 5);
            v.RuleFor(x => x.Tags)
                .MinLength(1)
                .MaxLength(10)
                .Length(2, 5);
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Title", new LengthMetadata(1, null)),
            new RuleDescription("Title", new LengthMetadata(null, 10)),
            new RuleDescription("Title", new LengthMetadata(2, 5)),
            new RuleDescription("Tags", new LengthMetadata(1, null)),
            new RuleDescription("Tags", new LengthMetadata(null, 10)),
            new RuleDescription("Tags", new LengthMetadata(2, 5)),
        ]);
    }

    [Fact]
    public void Invalid_Bounds_Fail_When_The_Validator_Is_Built()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Title).MinLength(-1)));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Title).MaxLength(-1)));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Title).Length(5, 2)))
            .ParamName.ShouldBe("max");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MinLength(-1)));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Tags).MaxLength(-1)));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Post>(v => v.RuleFor(x => x.Tags).Length(5, 2)))
            .ParamName.ShouldBe("max");
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).Length(5, 2)))
            .ParamName.ShouldBe("max");
    }

    private static List<string> Tags(int count) => [.. Enumerable.Repeat("tag", count)];

    private static IEnumerable<int> Infinite()
    {
        for (var i = 0; ; i++)
        {
            yield return i;
        }
    }

    [Fact]
    public async Task Length_Rules_Count_ImmutableArray_Items()
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).MaxLength(1));

        var tooMany = await validator.ValidateAsync(new Basket(["a", "b"]), CancellationToken);
        var missing = await validator.ValidateAsync(new Basket(default), CancellationToken);

        tooMany.Errors.ShouldBe(
        [
            new ValidationError("Tags", "'Tags' must contain at most 1 items.", "MaxLength"),
        ]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task MinLength_And_Length_Count_ImmutableArray_Items()
    {
        var validator = new TestValidator<Basket>(v =>
        {
            v.RuleFor(x => x.Tags).MinLength(2);
            v.RuleFor(x => x.Tags).Length(2, 3);
        });

        var tooFew = await validator.ValidateAsync(new Basket(["a"]), CancellationToken);
        var missing = await validator.ValidateAsync(new Basket(default), CancellationToken);

        tooFew.Errors.ShouldBe(
        [
            new ValidationError("Tags", "'Tags' must contain at least 2 items.", "MinLength"),
            new ValidationError("Tags", "'Tags' must contain between 2 and 3 items.", "Length"),
        ]);
        missing.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Length_Rules_On_ImmutableArray_Accept_Items_At_The_Limits()
    {
        var validator = new TestValidator<Basket>(v =>
        {
            v.RuleFor(x => x.Tags).MinLength(2);
            v.RuleFor(x => x.Tags).MaxLength(3);
            v.RuleFor(x => x.Tags).Length(2, 3);
        });

        var atMinimum = await validator.ValidateAsync(new Basket(["a", "b"]), CancellationToken);
        var atMaximum = await validator.ValidateAsync(new Basket(["a", "b", "c"]), CancellationToken);

        atMinimum.ShouldBeSameAs(ValidationResult.Success);
        atMaximum.ShouldBeSameAs(ValidationResult.Success);
    }

    [Fact]
    public async Task Length_On_ImmutableArray_Rejects_Too_Many_Items()
    {
        var validator = new TestValidator<Basket>(v => v.RuleFor(x => x.Tags).Length(1, 2));

        var result = await validator.ValidateAsync(new Basket(["a", "b", "c"]), CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Tags", "'Tags' must contain between 1 and 2 items.", "Length"),
        ]);
    }

    [Fact]
    public void Length_Rules_On_ImmutableArray_Describe_Their_Bounds()
    {
        var validator = new TestValidator<Basket>(v =>
        {
            v.RuleFor(x => x.Tags).MinLength(2);
            v.RuleFor(x => x.Tags).MaxLength(3);
            v.RuleFor(x => x.Tags).Length(2, 3);
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Tags", new LengthMetadata(2, null)),
            new RuleDescription("Tags", new LengthMetadata(null, 3)),
            new RuleDescription("Tags", new LengthMetadata(2, 3)),
        ]);
    }

    [Fact]
    public async Task Length_Rules_On_A_Nullable_ImmutableArray_Skip_Null_And_Default()
    {
        var validator = new TestValidator<Crate>(v =>
        {
            v.RuleFor(x => x.Tags).MinLength(2);
            v.RuleFor(x => x.Tags).MaxLength(3);
            v.RuleFor(x => x.Tags).Length(2, 3);
        });

        var missing = await validator.ValidateAsync(new Crate(null), CancellationToken);
        var unset = await validator.ValidateAsync(new Crate(default(ImmutableArray<string>)), CancellationToken);
        var tooFew = await validator.ValidateAsync(new Crate(ImmutableArray.Create("a")), CancellationToken);
        var tooMany = await validator.ValidateAsync(new Crate(["a", "b", "c", "d"]), CancellationToken);

        missing.ShouldBeSameAs(ValidationResult.Success);
        unset.ShouldBeSameAs(ValidationResult.Success);
        tooFew.Errors.Select(e => e.ErrorCode).ShouldBe(["MinLength", "Length"]);
        tooMany.Errors.Select(e => e.ErrorCode).ShouldBe(["MaxLength", "Length"]);
    }

    private sealed record Crate(ImmutableArray<string>? Tags);

    private sealed record Basket(ImmutableArray<string> Tags);

    private sealed record Post(string Title, List<string> Tags, IEnumerable<int> Numbers)
    {
        public static Post Valid { get; } = new("Title", ["a"], [1]);
    }
}
