using FluentEndpoints.Generators.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class IncrementalityTests
{
    [Fact]
    public async Task Unrelated_Edit_Keeps_Generator_Steps_Cached()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed record Page(int Number = 1, string? Sort = null);

            sealed record Note(string Text, List<Note> Replies);

            sealed class PageValidator : Validator<Page>;

            sealed class Echo : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/echo/{id}");

                public string Handle(int id, string? name, [AsParameters] Page page) => $"{id} {name}";
            }

            sealed class Answer : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/answer");

                public string Handle(Note note) => note.Text;
            }
            """);
        var edited = run.Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            "namespace TestApp; sealed class Plain;",
            (CSharpParseOptions)run.Compilation.SyntaxTrees.First().Options,
            cancellationToken: TestContext.Current.CancellationToken));
        string[] inputs =
        [
            WellKnownGeneratorInputs.Compilation,
            WellKnownGeneratorInputs.ParseOptions,
            WellKnownGeneratorInputs.AdditionalTexts,
            WellKnownGeneratorInputs.AnalyzerConfigOptions,
            WellKnownGeneratorInputs.MetadataReferences,
        ];

        var result = GeneratorRunner
            .Rerun(run.Driver, edited)
            .GetRunResult()
            .Results
            .Single();

        result.TrackedSteps.Keys.ShouldContain("Endpoints");
        result.TrackedSteps.Keys.ShouldContain("Validators");
        result.TrackedSteps
            .Where(step => !inputs.Contains(step.Key))
            .Concat(result.TrackedOutputSteps)
            .SelectMany(step => step.Value)
            .SelectMany(step => step.Outputs)
            .ShouldAllBe(output => output.Reason == IncrementalStepRunReason.Cached
                || output.Reason == IncrementalStepRunReason.Unchanged);
    }

    [Fact]
    public async Task Handle_Edit_Regenerates_Only_Its_Endpoint()
    {
        var result = await EditEchoAsync("Handle(int id) => $\"{id}\"", "Handle(int count) => $\"{count}\"");

        ChangedOutputs(result).ShouldBe(1);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.EndpointHintName("TestApp.Endpoints.Echo"))
            .SourceText
            .ToString()
            .ShouldContain("\"count\"");
    }

    [Fact]
    public async Task Handle_Edit_With_A_New_Validated_Arity_Also_Regenerates_The_Validation_File()
    {
        var result = await EditEchoAsync("Handle(int id)", "Handle(int id, int count)");

        ChangedOutputs(result).ShouldBe(2);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.ValidationHintName)
            .SourceText
            .ToString()
            .ShouldContain("ValidateAsync<T0, T1>(");
    }

    [Fact]
    public async Task Typing_An_Unsupported_Parameter_Keeps_Registration_And_Mapping()
    {
        var result = await EditEchoAsync("Handle(int id)", "Handle(ref int id)");

        ChangedOutputs(result).ShouldBe(1);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.EndpointHintName("TestApp.Endpoints.Echo"))
            .SourceText
            .ToString()
            .ShouldContain("Endpoint 'TestApp.Endpoints.Echo' was not generated");
    }

    [Fact]
    public async Task Body_Type_Edit_Without_A_Json_Rename_Regenerates_Nothing()
    {
        var result = await EditEchoAsync(
            "sealed record Note(string Text);",
            "sealed record Note(string Text, int Size);");

        ChangedOutputs(result).ShouldBe(0);
    }

    [Fact]
    public async Task First_Json_Rename_In_A_Body_Regenerates_The_Validation_File_And_The_Endpoint()
    {
        var result = await EditEchoAsync("(string Text)", "([property: JsonPropertyName(\"t\")] string Text)");

        ChangedOutputs(result).ShouldBe(2);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.ValidationHintName)
            .SourceText
            .ToString()
            .ShouldContain("new(\"Text\", \"t\")");
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.EndpointHintName("TestApp.Endpoints.Answer"))
            .SourceText
            .ToString()
            .ShouldContain("ErrorKeys.Json_TestApp_Endpoints_Note");
    }

    [Fact]
    public async Task Second_Json_Rename_In_A_Body_Regenerates_Only_The_Validation_File()
    {
        var result = await EditEchoAsync(
            "int Size",
            "[property: JsonPropertyName(\"s\")] int Size",
            "sealed record Note([property: JsonPropertyName(\"t\")] string Text, int Size);");

        ChangedOutputs(result).ShouldBe(1);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.ValidationHintName)
            .SourceText
            .ToString()
            .ShouldContain("new(\"Size\", \"s\")");
    }

    private static async Task<GeneratorRunResult> EditEchoAsync(
        string from,
        string to,
        string note = "sealed record Note(string Text);")
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            {{note}}

            sealed class Echo : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/echo/{id}");

                public string Handle(int id) => $"{id}";
            }

            sealed class Answer : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/answer");

                public string Handle(Note note) => note.Text;
            }
            """);
        var tree = run.Compilation.SyntaxTrees.Single();
        var edited = run.Compilation.ReplaceSyntaxTree(
            tree,
            tree.WithChangedText(SourceText.From(tree.ToString().Replace(from, to))));

        return GeneratorRunner
            .Rerun(run.Driver, edited)
            .GetRunResult()
            .Results
            .Single();
    }

    private static int ChangedOutputs(GeneratorRunResult result)
        => result.TrackedOutputSteps
            .SelectMany(step => step.Value)
            .SelectMany(step => step.Outputs)
            .Count(output => output.Reason
                is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));

    [Fact]
    public async Task Adding_An_Endpoint_Regenerates_Only_Its_File_And_The_Shared_Files()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed record Note(string Text);

            sealed class Echo : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/echo/{id}");

                public string Handle(int id) => $"{id}";
            }

            sealed class Answer : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/answer");

                public string Handle(Note note) => note.Text;
            }
            """);
        var edited = run.Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Extra : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/extra");

                public string Handle() => "extra";
            }
            """,
            (CSharpParseOptions)run.Compilation.SyntaxTrees.First().Options,
            cancellationToken: TestContext.Current.CancellationToken));

        var result = GeneratorRunner
            .Rerun(run.Driver, edited)
            .GetRunResult()
            .Results
            .Single();

        ChangedOutputs(result).ShouldBe(3);
        result.GeneratedSources.ShouldContain(
            source => source.HintName == GeneratorRunner.EndpointHintName("TestApp.Endpoints.Extra"));
    }

    [Fact]
    public async Task Adding_A_Colliding_Endpoint_Regenerates_Only_The_Colliding_And_Shared_Files()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints
            {
                sealed class Answer : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPost("/answer");

                    public string Handle() => "answer";
                }

                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle() => "pong";
                }
            }

            namespace TestApp.Endpoints.Users
            {
                sealed class Echo : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/echo");

                    public string Handle() => "users";
                }
            }
            """);
        var edited = run.Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Orders;

            sealed class Echo : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/echo");

                public string Handle() => "orders";
            }
            """,
            (CSharpParseOptions)run.Compilation.SyntaxTrees.First().Options,
            cancellationToken: TestContext.Current.CancellationToken));

        var result = GeneratorRunner
            .Rerun(run.Driver, edited)
            .GetRunResult()
            .Results
            .Single();

        ChangedOutputs(result).ShouldBe(4);
        result.GeneratedSources
            .Single(source => source.HintName == GeneratorRunner.EndpointHintName("TestApp.Endpoints.Users.Echo"))
            .SourceText
            .ToString()
            .ShouldContain("routes, \"Users.Echo\", HandleMethod", Case.Sensitive);
    }
}
