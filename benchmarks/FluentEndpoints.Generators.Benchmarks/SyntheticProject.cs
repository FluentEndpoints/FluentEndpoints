using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace FluentEndpoints.Benchmarks;

internal static class SyntheticProject
{
    private const string Models = "Bench.Models";

    public static CSharpCompilation Create(bool graph)
        => CSharpCompilation.Create(
            "Bench",
            [
                .. Enumerable.Range(0, 1000).Select(i => Endpoint(i, graph)),
                .. graph ? Enumerable.Range(0, 60).Select(Node) : [],
                .. graph ? Enumerable.Range(0, 60).Select(i => Validator($"Node{i}", Models)) : [],
                .. graph ? Enumerable.Range(0, 190).Select(i => Validator($"Plain{i}", Models)) : [],
                .. graph
                    ? []
                    : Enumerable
                        .Range(0, 250)
                        .Select(i => Validator($"Body{i * 4}", $"Bench.Endpoints.Area{i * 4 % 20}")),
                .. Enumerable.Range(0, 750).Select(Plain),
            ],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                concurrentBuild: false));

    private static SyntaxTree Endpoint(int index, bool graph)
    {
        var body = graph ? $"Node{index % 60}" : $"Body{index}";

        return Parse(
            $$"""
            using System.Threading;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Mvc;
            {{(graph ? $"using {Models};" : string.Empty)}}

            namespace Bench.Endpoints.Area{{index % 20}};

            {{(graph
                ? string.Empty
                : $"public sealed record {body}(string Name, int Value, string? Note, bool Flag, decimal Amount);")}}

            public sealed class Endpoint{{index}} : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPost("/area{{index % 20}}/endpoint{{index}}/{id}")
                        {{(index % (graph ? 4 : 16) == 0
                            ? $".AddValidation<Bench.Validators.{body}Validator>()"
                            : string.Empty)}};

                public int Handle(
                    int id,
                    {{(index % 2 == 0 ? "[FromBody] " : string.Empty)}}{{body}} body,
                    CancellationToken cancellationToken)
                {
                    var total = id;
                    total += body.Value;
                    total += body.Name.Length;
                    var name = body.Name.Trim();
                    if (name.Length > 8)
                    {
                        total -= name.Length;
                    }
                    var doubled = total * 2;
                    total = doubled > {{index}} ? doubled - {{index}} : doubled + {{index}};
                    total ^= {{index % 7}};
                    total += name.Length % 3;
                    return total;
                }
            }
            """);
    }

    private static SyntaxTree Node(int index)
        => Parse(
            $$"""
            using System.Collections.Generic;

            namespace {{Models}};

            public sealed record Node{{index}}(
                string Name,
                int Value,
                Node{{(index + 1) % 60}}? Next,
                List<Node{{(index + 7) % 60}}> Items);
            """);

    private static SyntaxTree Plain(int index)
        => Parse(
            $$"""
            namespace {{Models}};

            public sealed class Plain{{index}}
            {
                public string Name { get; set; } = "";

                public int Value { get; set; }
            }
            """);

    private static SyntaxTree Validator(string target, string targetNamespace)
        => Parse(
            $$"""
            using FluentEndpoints.Validation;
            using {{targetNamespace}};

            namespace Bench.Validators;

            public sealed class {{target}}Validator : Validator<{{target}}>
            {
                public {{target}}Validator()
                {
                    RuleFor(x => x.Name).NotEmpty();
                    RuleFor(x => x.Value).GreaterThan(0);
                }
            }
            """);

    private static SyntaxTree Parse(string source)
        => CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp14));
}
