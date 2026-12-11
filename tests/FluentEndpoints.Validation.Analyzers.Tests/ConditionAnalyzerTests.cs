using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class ConditionAnalyzerTests
{
    [Fact]
    public async Task Condition_Without_Rules_Reports_FE1003()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("When(x => x.Tags.Count > 0);"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1003");
        diagnostic.GetMessage().ShouldBe("No rule follows this When, so its condition applies to nothing");
        TestSources.TextOf(diagnostic).ShouldBe("When(x => x.Tags.Count > 0)");
    }

    [Fact]
    public async Task Discarded_WhenValid_Is_Reported()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("WhenValid();"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1003");
        diagnostic.GetMessage().ShouldBe("No rule follows this WhenValid, so its condition applies to nothing");
        TestSources.TextOf(diagnostic).ShouldBe("WhenValid()");
    }

    [Theory]
    [InlineData("WhenAsync((x, ct) => ValueTask.FromResult(true))")]
    [InlineData("WhenAsync((Person x, IDisposable d, CancellationToken ct) => ValueTask.FromResult(true))")]
    public async Task Discarded_WhenAsync_Is_Reported(string call)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(call + ";"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1003");
        diagnostic.GetMessage().ShouldBe("No rule follows this WhenAsync, so its condition applies to nothing");
        TestSources.TextOf(diagnostic).ShouldBe(call);
    }

    [Fact]
    public async Task WhenAsync_With_Rules_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            WhenAsync((x, ct) => ValueTask.FromResult(true)).RuleFor(x => x.Name).NotEmpty();
            var strict = WhenAsync((Person x, IDisposable d, CancellationToken ct) => ValueTask.FromResult(true));
            strict.RuleFor(x => x.Name).NotEmpty();
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task WhenValid_With_Rules_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            WhenValid().RuleFor(x => x.Name).NotEmpty();
            var valid = WhenValid();
            valid.RuleFor(x => x.Name).NotEmpty();
            WhenValid(r => r.RuleFor(x => x.Name).NotEmpty());
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Conditions_With_Rules_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            When(x => x.Tags.Count > 0).RuleFor(x => x.Name).NotEmpty();
            var named = When(x => x.Name.Length > 0);
            named.RuleFor(x => x.Name).NotEmpty();
            When(x => x.Tags.Count > 0, r => r.RuleFor(x => x.Name).NotEmpty());
            """));

        diagnostics.ShouldBeEmpty();
    }
}
