using System.Globalization;
using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class SelectorAnalyzerTests
{
    [Fact]
    public async Task Member_Selectors_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x).Must(p => p.Name.Length > 0);
            RuleFor(static x => x.Name).NotEmpty();
            RuleFor((Person p) => p.Name).NotEmpty();
            RuleForEach(x => x.Tags).NotEmpty();
            RuleForEach(x => x.Tags).Where(t => t.Length > 0).NotEmpty();
            When(x => x.Name.Length > 0, r => r.RuleFor(x => x.Name).NotEmpty());
            RuleFor(x => x.Address).ChildRules(c => c.RuleFor(a => a.City).NotEmpty());
            RuleFor(x => x.Name).NotEmpty().RuleFor(x => x.Tags).NotEmpty();
            """));

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("RuleFor(x => x.Address.City);", "x => x.Address.City")]
    [InlineData("RuleFor(x => x.Address?.City);", "x => x.Address?.City")]
    [InlineData("RuleFor(x => x.Address!.City);", "x => x.Address!.City")]
    [InlineData("RuleFor(x => x.Name!);", "x => x.Name!")]
    [InlineData("RuleFor(x => x.Name.Trim());", "x => x.Name.Trim()")]
    [InlineData("RuleForEach(x => x.Tags.Where(t => t.Length > 0));", "x => x.Tags.Where(t => t.Length > 0)")]
    [InlineData("RuleFor(x => x.Tags[0]);", "x => x.Tags[0]")]
    [InlineData("RuleFor(x => (object)x.Name);", "x => (object)x.Name")]
    [InlineData("RuleFor(x => (x.Name));", "x => (x.Name)")]
    [InlineData("RuleFor(x => { return x.Name; });", "x => { return x.Name; }")]
    [InlineData("Func<Person, string> selector = x => x.Name; RuleFor(selector);", "selector")]
    [InlineData("RuleFor(x => Person.Empty);", "x => Person.Empty")]
    [InlineData("RuleFor(x => x.Upper);", "x => x.Upper")]
    [InlineData("RuleFor(x => x.Name).NotEmpty().RuleFor(x => x.Address.City);", "x => x.Address.City")]
    public async Task Other_Selectors_Report_FE1001(string statement, string selector)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(statement));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe(selector);
    }

    [Fact]
    public async Task Explicit_Expression_Argument_Reports_FE1002()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator("""RuleFor(x => x.Name, "Name");"""));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1002");
        TestSources.TextOf(diagnostic).ShouldBe("\"Name\"");
    }

    [Fact]
    public async Task Member_Comparands_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(
            """
            RuleFor(x => x.End).GreaterThan(x => x.Start).LessThanOrEqualTo(static x => x.Max);
            RuleFor(x => x.End).InclusiveBetween(x => x.Start, (Booking b) => b.Max);
            RuleFor(x => x.End).NotEqual(x => x.Start).Equal(x => x.End, EqualityComparer<int>.Default);
            RuleFor(x => x.End).GreaterThan(5).LessThan(x => x.Max);
            """,
            "Booking"));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Nested_Comparand_Is_Reported()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(
            "RuleFor(x => x.End).GreaterThan(x => x.Period.Start);",
            "Booking"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe("x => x.Period.Start");
    }

    [Theory]
    [InlineData("RuleFor(x => x.End).Equal(x => x.Period.End);", "x => x.Period.End")]
    [InlineData("RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Period.End);", "x => x.Period.End")]
    [InlineData("RuleFor(x => x.End).ExclusiveBetween(x => x.Max + 1, x => x.Max);", "x => x.Max + 1")]
    [InlineData(
        "Func<Booking, int> max = x => x.Max; RuleFor(x => x.End).InclusiveBetween(x => x.Start, max);",
        "max")]
    public async Task Other_Comparands_Report_FE1001(string statement, string comparand)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(statement, "Booking"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe(comparand);
    }

    [Theory]
    [InlineData("""RuleFor(x => x.End).GreaterThan(x => x.Start, "Start");""", "\"Start\"", "otherExpression")]
    [InlineData("""RuleFor(x => x.End).Equal(x => x.Start, null, "Start");""", "\"Start\"", "otherExpression")]
    [InlineData(
        """RuleFor(x => x.End).InclusiveBetween(x => x.Start, x => x.Max, toExpression: "Max");""",
        "toExpression: \"Max\"",
        "toExpression")]
    [InlineData("""RuleFor(x => x.End, "End");""", "\"End\"", "expression")]
    public async Task Explicit_Comparand_Expression_Is_Reported(string statement, string argument, string parameter)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(statement, "Booking"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1002");
        TestSources.TextOf(diagnostic).ShouldBe(argument);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldBe(
            $"Do not pass the '{parameter}' argument; the compiler supplies the selector's source text");
    }

    [Fact]
    public async Task Null_And_Default_Bind_The_Equality_Value_Forms()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(
            """
            RuleFor(x => x.Weight).Equal(default).NotEqual(default);
            RuleFor(x => x.Label).Equal(null).NotEqual(null);
            RuleFor(x => x.Count).Equal(default);
            RuleFor(x => x.Id).NotEqual(default);
            """,
            "Parcel"));

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("null")]
    [InlineData("default")]
    public async Task Null_On_An_Object_Binds_The_Equality_Selector_Form(string argument)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(
            TestSources.Validator($"RuleFor(x => x.Payload).Equal({argument});", "Parcel"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe(argument);
    }

    [Theory]
    [InlineData("Equal")]
    [InlineData("NotEqual")]
    public async Task Null_On_A_Nullable_Value_Binds_The_Equality_Selector_Form(string rule)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(
            TestSources.Validator($"RuleFor(x => x.Weight).{rule}(null);", "Parcel"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe("null");
    }

    [Fact]
    public async Task Nullable_Value_Member_Selectors_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(
            """
            RuleFor(x => x.Weight).NotNull().GreaterThan(0);
            RuleForEach(x => x.Scores).NotNull().GreaterThan(0);
            """,
            "Parcel"));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Forwarded_Nullable_Value_Selector_Reports_FE1001()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(
            "Func<Parcel, int?> selector = x => x.Weight; RuleFor(selector).NotNull();",
            "Parcel"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1001");
        TestSources.TextOf(diagnostic).ShouldBe("selector");
    }

    [Theory]
    [InlineData("""RuleFor(x => x.Weight, "Weight").NotNull();""", "\"Weight\"")]
    [InlineData("""RuleForEach(x => x.Scores, "Scores").NotNull();""", "\"Scores\"")]
    public async Task Explicit_Expression_On_A_Nullable_Value_Member_Reports_FE1002(string statement, string argument)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Validator(statement, "Parcel"));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1002");
        TestSources.TextOf(diagnostic).ShouldBe(argument);
    }

    [Fact]
    public async Task Caller_Argument_Expressions_Outside_The_Library_Are_Ignored()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Header + """
            public static class PersonRules
            {
                public static IRuleOptions<Person, string> Matching(
                    this IRuleBuilder<Person, string> rule,
                    Func<Person, string> other,
                    [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(other))] string? text = null) =>
                    rule.Must((value, context) => value == other(context.Instance));
            }

            public sealed class PersonValidator : Validator<Person>
            {
                public PersonValidator()
                {
                    Func<Person, string> city = x => x.Address.City;
                    RuleFor(x => x.Name).Matching(city, "explicit");
                    RuleFor(x => x.Name).Matching(x => x.Address.City);
                }

                public static void Check(string name) => ArgumentException.ThrowIfNullOrEmpty(name, "explicit");
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Typed_Parameters_The_Runtime_Accepts_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Header + """
            public sealed class CountValidator : Validator<Dictionary<string, int>>
            {
                public CountValidator() => RuleFor((Dictionary<string, int> d) => d.Count).GreaterThan(0);
            }

            public sealed class PairValidator : Validator<(int A, int B)>
            {
                public PairValidator() => RuleFor(((int A, int B) t) => t.A).GreaterThan(0);
            }

            public sealed class ItemsValidator : Validator<string[]>
            {
                public ItemsValidator() => RuleFor((string[]items) => items.Length).GreaterThan(0);
            }

            public sealed class DescribedValidator : Validator<Person>
            {
                public DescribedValidator() =>
                    RuleFor(([System.ComponentModel.Description("a, b")] Person p) => p.Name).NotEmpty();
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Members_Inherited_Through_A_Constraint_Have_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Header + """
            public class Named
            {
                public string Name { get; init; } = "";
            }

            public sealed class NamedValidator<T> : Validator<T> where T : Named
            {
                public NamedValidator() => RuleFor(x => x.Name).NotEmpty();
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unrelated_RuleFor_Methods_Are_Ignored()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Header + """
            public sealed class Other
            {
                public void RuleFor(Func<int, int> selector)
                {
                }

                public void Use() => RuleFor(x => x.GetHashCode());
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_Compilation_Without_The_Validation_Library_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunWithoutValidationAsync("""
            using System;
            using System.Runtime.CompilerServices;

            public sealed class Other
            {
                public void RuleFor(Func<int, int> selector, [CallerArgumentExpression("selector")] string? text = null)
                {
                }

                public void Use() => RuleFor(x => x.GetHashCode(), "text");
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Hand_Written_AppendFormatted_Reports_No_Selector_Diagnostic()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(TestSources.Header + """
            public static class Messages
            {
                public static void Write(int limit)
                {
                    var message = new RuleMessage(0, 2);
                    message.AppendFormatted(limit);
                    message.AppendFormatted(limit, null, "limit");
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }
}
