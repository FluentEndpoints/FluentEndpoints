using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class RuleScopeAnalyzerTests
{
    [Fact]
    public async Task Rule_On_The_Validator_Inside_A_WhenValid_Block_Reports_FE1004()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(
            TestSources.Validator("WhenValid(r => { RuleFor(x => x.Name).NotEmpty(); });"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe("RuleFor");
    }

    [Fact]
    public async Task Rule_On_The_Validator_Inside_An_Otherwise_Block_Reports_FE1004()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name).NotEmpty())
                .Otherwise(r => { RuleFor(x => x.Name).NotEmpty(); });
            """));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe("RuleFor");
    }

    [Fact]
    public async Task Rule_On_The_Validator_Inside_A_When_Block_Reports_FE1004()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            When(x => x.Name.Length > 0, r => { RuleFor(x => x.Name).NotEmpty(); });
            """));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe("RuleFor");
    }

    [Fact]
    public async Task Rule_On_The_Validator_Inside_ChildRules_Reports_FE1004()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            RuleFor(x => x.Address).ChildRules(a => { RuleFor(x => x.Name).NotEmpty(); });
            """));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe("RuleFor");
    }

    [Theory]
    [InlineData("RuleFor(x => x.Weight).NotNull();", "RuleFor")]
    [InlineData("RuleForEach(x => x.Scores).NotNull();", "RuleForEach")]
    public async Task Nullable_Value_Rule_On_The_Validator_Inside_A_Block_Reports_FE1004(string call, string name)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(
            TestSources.Validator($"When(x => x.Count > 0, r => {{ {call} }});", "Parcel"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe(name);
    }

    [Fact]
    public async Task Condition_On_The_Validator_Inside_A_Block_Reports_FE1004()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            When(x => x.Name.Length > 0, r => When(x => x.Tags.Count > 0).RuleFor(x => x.Name).NotEmpty());
            """));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe("When");
    }

    [Fact]
    public async Task Rules_Through_The_Block_Parameter_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name).NotEmpty());
            RuleFor(x => x.Address).ChildRules(a => a.RuleFor(x => x.City).NotEmpty());
            RuleFor(x => x.Name).Must(name => name.Length > 0);
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rules_On_The_Validator_Outside_Any_Block_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            RuleFor(x => x.Name).NotEmpty();
            When(x => x.Tags.Count > 0).RuleFor(x => x.Name).NotEmpty();
            When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name).NotEmpty());
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rule_On_The_Validator_In_A_Lambda_That_Is_Not_A_Block_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            Action add = () => RuleFor(x => x.Name).NotEmpty();
            add();
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("this.RuleFor(x => x.Name).NotEmpty();", "RuleFor")]
    [InlineData("base.RuleFor(x => x.Name).NotEmpty();", "RuleFor")]
    [InlineData("RuleForEach(x => x.Tags).NotEmpty();", "RuleForEach")]
    [InlineData("Include<PersonValidator>();", "Include")]
    [InlineData("this.Include<PersonValidator>();", "Include")]
    [InlineData("WhenValid().RuleFor(x => x.Name).NotEmpty();", "WhenValid")]
    [InlineData("WhenValid(v => v.RuleFor(x => x.Name).NotEmpty());", "WhenValid")]
    [InlineData("WhenAsync((x, ct) => ValueTask.FromResult(true)).RuleFor(x => x.Name).NotEmpty();", "WhenAsync")]
    [InlineData(
        "WhenAsync((Person x, IDisposable d, CancellationToken ct) => ValueTask.FromResult(true))" +
        ".RuleFor(x => x.Name).NotEmpty();",
        "WhenAsync")]
    public async Task Validator_Call_In_A_Block_Reports_FE1004_At_The_Method_Name(string call, string name)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(
            TestSources.Validator($"When(x => x.Name.Length > 0, r => {{ {call} }});"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1004");
        TestSources.TextOf(diagnostic).ShouldBe(name);
    }

    [Fact]
    public async Task Rule_On_The_Validator_In_A_Lambda_For_Another_Delegate_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            Array.ForEach(new[] { 1 }, i => RuleFor(x => x.Name).NotEmpty());
            """));

        diagnostics.ShouldBeEmpty();
    }
}
