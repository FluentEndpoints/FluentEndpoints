using System.Text.RegularExpressions;
using FluentEndpoints.Generators.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public partial class DiagnosticsDocumentationTests
{
    private const string HelpLink =
        "https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/diagnostics.md#";

    private const string Usings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Net.Http.Json;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using Microsoft.AspNetCore.Builder;
        global using Microsoft.AspNetCore.Hosting;
        global using Microsoft.AspNetCore.Http;
        global using Microsoft.AspNetCore.Routing;
        global using Microsoft.Extensions.Configuration;
        global using Microsoft.Extensions.DependencyInjection;
        global using Microsoft.Extensions.Hosting;
        global using Microsoft.Extensions.Logging;
        global using FluentEndpoints;
        global using FluentEndpoints.Validation;
        """;

    public static TheoryData<string> RuleIds => [.. Sections().Keys];

    [Fact]
    public void Every_Rule_Links_To_Its_Section()
    {
        var descriptors = Descriptors();

        descriptors.ShouldNotBeEmpty();
        foreach (var descriptor in descriptors)
        {
            descriptor.HelpLinkUri.ShouldBe(HelpLink + descriptor.Id.ToLowerInvariant());
        }
    }

    [Fact]
    public void Every_Rule_Has_A_Section()
        => Sections().Keys.ShouldBe(Descriptors().Select(descriptor => descriptor.Id), ignoreOrder: true);

    [Theory]
    [MemberData(nameof(RuleIds))]
    public async Task Every_Example_Reports_Its_Rule(string id)
    {
        var example = ExampleRegex().Match(Sections()[id]).Groups[1].Value;

        var run = await GeneratorRunner.RunAsync(Usings, example);

        example.ShouldNotBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.AnalyzerDiagnostics
            .Select(diagnostic => diagnostic.Id)
            .Where(reported => reported.StartsWith("FE", StringComparison.Ordinal))
            .Distinct()
            .ShouldBe([id]);
    }

    private static List<DiagnosticDescriptor> Descriptors()
        => [
            .. GeneratorRunner.CreateAnalyzers()
                .SelectMany(analyzer => analyzer.SupportedDiagnostics)
                .DistinctBy(descriptor => descriptor.Id),
        ];

    private static Dictionary<string, string> Sections()
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "diagnostics.md"))
            .Split("\n## ")
            .Skip(1)
            .Where(section => section.StartsWith("FE0", StringComparison.Ordinal))
            .ToDictionary(
                section => section.Split('\n')[0].TrimEnd(),
                section => section);

    [GeneratedRegex(@"```csharp\r?\n(.*?)```", RegexOptions.Singleline)]
    private static partial Regex ExampleRegex();
}
