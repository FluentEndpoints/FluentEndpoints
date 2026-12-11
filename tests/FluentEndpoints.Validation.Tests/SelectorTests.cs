using System.ComponentModel;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class SelectorTests
{
    private static readonly Person Sample = new("Bob", new Address("Paris"), ["a"], "first");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Static_Lambda_Selects_The_Member()
    {
        var path = await PathOf(v => v.RuleFor(static x => x.Name).Must(_ => false));

        path.ShouldBe("Name");
    }

    [Fact]
    public async Task Typed_Parameter_Selects_The_Member()
    {
        var path = await PathOf(v => v.RuleFor((Person person) => person.Name).Must(_ => false));

        path.ShouldBe("Name");
    }

    [Fact]
    public async Task Line_Breaks_And_Comments_Are_Ignored()
    {
        var path = await PathOf(v => v.RuleFor(person => person // the name
            /* really */ .Name).Must(_ => false));

        path.ShouldBe("Name");
    }

    [Fact]
    public async Task Verbatim_Identifiers_Lose_Their_Prefix()
    {
        var path = await PathOf(v => v.RuleFor(@x => @x.@class).Must(_ => false));

        path.ShouldBe("class");
    }

    [Fact]
    public async Task Parameter_Attributes_Are_Skipped()
    {
        var path = await PathOf(v => v.RuleFor(([Description("a, b")] Person p) => p.Name).Must(_ => false));

        path.ShouldBe("Name");
    }

    [Fact]
    public async Task Typed_Parameters_With_Commas_Select_The_Member()
    {
        var dictionary = new TestValidator<Dictionary<string, int>>(v =>
            v.RuleFor((Dictionary<string, int> d) => d.Count).Must(_ => false));
        var tuple = new TestValidator<(int A, int B)>(v =>
            v.RuleFor(((int A, int B) t) => t.A).Must(_ => false));

        var dictionaryResult = await dictionary.ValidateAsync([], CancellationToken);
        var tupleResult = await tuple.ValidateAsync((1, 2), CancellationToken);

        dictionaryResult.Errors.Single().Path.ShouldBe("Count");
        tupleResult.Errors.Single().Path.ShouldBe("A");
    }

    [Fact]
    public async Task Unspaced_Array_Parameter_Types_Are_Skipped()
    {
        var validator = new TestValidator<string[]>(v => v.RuleFor((string[]items) => items.Length).Must(_ => false));

        var result = await validator.ValidateAsync(["a"], CancellationToken);

        result.Errors.Single().Path.ShouldBe("Length");
    }

    [Fact]
    public async Task Parameter_Itself_Selects_The_Object()
    {
        var path = await PathOf(v => v.RuleFor(x => x).Must(_ => false));

        path.ShouldBe("");
    }

    [Fact]
    public void Member_Chains_Are_Rejected()
    {
        ShouldReject(v => v.RuleFor(x => x.Address.City), "x => x.Address.City");
        ShouldReject(v => v.RuleFor(x => x.Address!.City), "x => x.Address!.City");
        ShouldReject(v => v.RuleFor(x => x.Address?.City), "x => x.Address?.City");
    }

    [Fact]
    public void Method_Calls_And_Indexers_Are_Rejected()
    {
        ShouldReject(v => v.RuleFor(x => x.Name.Trim()), "x => x.Name.Trim()");
        ShouldReject(v => v.RuleFor(x => x.Tags[0]), "x => x.Tags[0]");
    }

    [Fact]
    public void Null_Forgiving_And_Parentheses_Are_Rejected()
    {
        ShouldReject(v => v.RuleFor(x => x.Name!), "x => x.Name!");
        ShouldReject(v => v.RuleFor(x => (x.Name)), "x => (x.Name)");
    }

    [Fact]
    public void Other_Variables_Are_Rejected()
    {
        var other = Sample;
        Func<Person, string> selector = x => x.Name;

        ShouldReject(v => v.RuleFor(x => other.Name), "x => other.Name");
        ShouldReject(v => v.RuleFor(selector), "selector");
    }

    [Fact]
    public void Missing_Source_Text_Is_Rejected()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            new TestValidator<Person>(v => v.RuleFor(x => x.Name, null)));

        exception.Message.ShouldStartWith(
            "The selector's source text was not supplied; leave the expression argument to the compiler.");
    }

    private static async Task<string> PathOf(Action<TestValidator<Person>> configure)
    {
        var result = await new TestValidator<Person>(configure).ValidateAsync(Sample, CancellationToken);
        return result.Errors.Single().Path;
    }

    private static void ShouldReject(Action<TestValidator<Person>> configure, string selector)
    {
        var exception = Should.Throw<ArgumentException>(() => new TestValidator<Person>(configure));

        exception.ParamName.ShouldBe("selector");
        exception.Message.ShouldStartWith(
            $"Cannot use '{selector}' as a rule selector. " +
            "Use a lambda that returns its parameter or one of its properties or fields, such as 'x => x.Name'; " +
            "validate nested objects with SetValidator or ChildRules.");
    }

    private sealed record Address(string City);

    private sealed record Person(string Name, Address Address, List<string> Tags, string @class);
}
