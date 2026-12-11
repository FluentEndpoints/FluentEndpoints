using System.Text.RegularExpressions;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests.Rules;

public class StringRulesTests
{
    private const string ZipPattern = @"^\d{2}-\d{3}$";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Matches_With_A_Pattern_Accepts_A_Matching_Value()
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches(ZipPattern));

        var result = await validator.ValidateAsync(Contact.Valid with { Zip = "12-345" }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12-3456")]
    public async Task Matches_With_A_Pattern_Rejects_Other_Values(string zip)
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches(ZipPattern));

        var result = await validator.ValidateAsync(Contact.Valid with { Zip = zip }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Zip", "'Zip' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Matches_With_A_Regex_Accepts_A_Matching_Value()
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches(new Regex(ZipPattern)));

        var result = await validator.ValidateAsync(Contact.Valid with { Zip = "12-345" }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12-3456")]
    public async Task Matches_With_A_Regex_Rejects_Other_Values(string zip)
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches(new Regex(ZipPattern)));

        var result = await validator.ValidateAsync(Contact.Valid with { Zip = zip }, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Zip", "'Zip' is not in the correct format.", "Matches")]);
    }

    [Theory]
    [InlineData("a@b.c")]
    [InlineData("first.last@example.com")]
    public async Task EmailAddress_Accepts_Values_With_One_Inner_At_Sign(string email)
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Email).EmailAddress());

        var result = await validator.ValidateAsync(Contact.Valid with { Email = email }, CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
    }

    [Theory]
    [InlineData("ab.c")]
    [InlineData("@b.c")]
    [InlineData("a@")]
    [InlineData("a@b@c")]
    public async Task EmailAddress_Rejects_Values_Without_One_Inner_At_Sign(string email)
    {
        var validator = new TestValidator<Contact>(v => v.RuleFor(x => x.Email).EmailAddress());

        var result = await validator.ValidateAsync(Contact.Valid with { Email = email }, CancellationToken);

        result.Errors.ShouldBe(
        [
            new ValidationError("Email", "'Email' is not a valid email address.", "EmailAddress"),
        ]);
    }

    [Fact]
    public void String_Rules_Describe_Pattern_And_Format()
    {
        var validator = new TestValidator<Contact>(v =>
        {
            v.RuleFor(x => x.Zip)
                .Matches(ZipPattern)
                .Matches(new Regex(ZipPattern));
            v.RuleFor(x => x.Email).EmailAddress();
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Zip", new PatternMetadata(ZipPattern)),
            new RuleDescription("Zip", new PatternMetadata(ZipPattern)),
            new RuleDescription("Email", new FormatMetadata("email")),
        ]);
    }

    [Fact]
    public void Missing_Pattern_Fails_When_The_Validator_Is_Built()
    {
        Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches((string)null!)));
        Should.Throw<ArgumentNullException>(() =>
            new TestValidator<Contact>(v => v.RuleFor(x => x.Zip).Matches((Regex)null!)));
    }

    [Fact]
    public async Task Match_That_Times_Out_Fails_The_Rule()
    {
        var regex = new Regex("^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(50));
        var validator = new TestValidator<Token>(v => v.RuleFor(x => x.Code).Matches(regex));

        var result = await validator.ValidateAsync(new Token(new string('a', 40) + "!"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Code", "'Code' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Match_That_Times_Out_Ends_The_Validation()
    {
        var regex = new Regex("^(a+)+$", RegexOptions.None, TimeSpan.FromMilliseconds(50));
        var validator = new TestValidator<Batch>(v =>
        {
            v.RuleForEach(x => x.Codes).Matches(regex);
            v.RuleFor(x => x.Name).NotEmpty();
        });
        var slow = new string('a', 40) + "!";

        var result = await validator.ValidateAsync(new Batch([slow, slow, slow], ""), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Codes[0]", "'Codes' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Pattern_Text_Is_Matched_With_A_Timeout()
    {
        var validator = new TestValidator<Token>(v => v.RuleFor(x => x.Code).Matches("^(a+)+$"));

        var result = await validator.ValidateAsync(new Token(new string('a', 40) + "!"), CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Code", "'Code' is not in the correct format.", "Matches")]);
    }

    [Fact]
    public async Task Pattern_Text_Takes_Regex_Options()
    {
        var validator = new TestValidator<Token>(v =>
            v.RuleFor(x => x.Code).Matches("^abc$", RegexOptions.IgnoreCase));

        var result = await validator.ValidateAsync(new Token("ABC"), CancellationToken);

        result.ShouldBeSameAs(ValidationResult.Success);
        validator.Describe().ShouldBe([new RuleDescription("Code", new PatternMetadata("^abc$"))]);
    }

    private sealed record Token(string Code);

    private sealed record Batch(List<string> Codes, string Name);

    private sealed record Contact(string Zip, string Email)
    {
        public static Contact Valid { get; } = new("12-345", "a@b.c");
    }
}
