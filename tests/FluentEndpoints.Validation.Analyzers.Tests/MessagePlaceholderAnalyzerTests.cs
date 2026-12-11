using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Shouldly;
using static FluentEndpoints.Validation.Analyzers.Tests.Helpers.TestSources;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class MessagePlaceholderAnalyzerTests
{
    private static string Message(string placeholder) => Header + $$"""
        public static class Messages
        {
            public sealed record Limits(int Max);

            public static void Declare<T>(IRuleOptions<Person, string> rule, int limit, Limits options, int @class)
                => rule.WithDefaultMessage(ctx => $"'{ctx.PropertyName}' is {{{placeholder}}}.");
        }
        """;

    [Theory]
    [InlineData("limit * 2")]
    [InlineData("Math.Abs(limit)")]
    [InlineData("(long)limit")]
    [InlineData("typeof(T).Name")]
    [InlineData("options?.Max")]
    [InlineData("options!.Max")]
    [InlineData("options /* note */ .Max")]
    [InlineData("options./* note */Max")]
    [InlineData("options /** note */ .Max")]
    public async Task Placeholder_That_Is_Not_A_Name_Reports_FE1006(string placeholder)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Message(placeholder));

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1006");
        TextOf(diagnostic).ShouldBe(placeholder);
    }

    [Theory]
    [InlineData("limit")]
    [InlineData("options.Max")]
    [InlineData("@class")]
    [InlineData("int.MaxValue")]
    [InlineData("ctx.PropertyName")]
    [InlineData("(ctx.PropertyName)")]
    [InlineData("limit:N1")]
    [InlineData("/* note */ limit")]
    [InlineData("limit/* note */")]
    [InlineData("options\n    .Max")]
    public async Task Name_Or_Member_Access_Placeholder_Has_No_Diagnostics(string placeholder)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Message(placeholder));

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Interpolated_String_Handler_That_Is_Not_A_Rule_Message_Is_Ignored()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            [System.Runtime.CompilerServices.InterpolatedStringHandler]
            public sealed class Other
            {
                public Other(int literalLength, int formattedCount)
                {
                }

                public void AppendLiteral(string value)
                {
                }

                public void AppendFormatted(object? value)
                {
                }
            }

            public static class Messages
            {
                public static void Write(int limit) => Take($"{limit * 2}");

                private static void Take(Other other)
                {
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }
}
