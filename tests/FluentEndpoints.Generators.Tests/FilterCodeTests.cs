using System.Text.RegularExpressions;
using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class FilterCodeTests
{
    [Fact]
    public async Task Typed_Contexts_Are_Created_Up_To_Eight_Arguments()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class NoArguments : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/arity/0");

                public string Handle() => "";
            }

            sealed class OneArgument : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/arity/1");

                public string Handle(int a) => "";
            }

            sealed class EightArguments : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/arity/8");

                public string Handle(int a, int b, int c, int d, int e, int f, int g, int h) => "";
            }

            sealed class NineArguments : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/arity/9");

                public string Handle(int a, int b, int c, int d, int e, int f, int g, int h, int i) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "NoArguments")
            .ShouldContain("EndpointFilterInvocationContext.Create(httpContext)");
        GeneratorRunner.Handler(run, "OneArgument")
            .ShouldContain("EndpointFilterInvocationContext.Create(httpContext, p0)");
        GeneratorRunner.Handler(run, "OneArgument").ShouldContain("context.GetArgument<int>(0)");
        GeneratorRunner.Handler(run, "EightArguments").ShouldContain(
            "EndpointFilterInvocationContext.Create(httpContext, p0, p1, p2, p3, p4, p5, p6, p7)");
        GeneratorRunner.Handler(run, "EightArguments").ShouldContain("context.GetArgument<int>(7)");
        GeneratorRunner.Handler(run, "NineArguments").ShouldContain(
            "new DefaultEndpointFilterInvocationContext(httpContext, p0, p1, p2, p3, p4, p5, p6, p7, p8)");
        GeneratorRunner.Handler(run, "NineArguments").ShouldContain("context.GetArgument<int>(8)");
        GeneratorRunner.Handler(run, "NineArguments").ShouldNotContain("EndpointFilterInvocationContext.Create");
    }

    [Fact]
    public async Task Filtered_Endpoint_With_Dependencies_Is_Resolved_Inside_The_Pipeline()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed class Ping(TimeProvider clock) : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapGet("/ping")
                        .AddEndpointFilter(async (context, next) => await next(context));

                public long Handle() => clock.GetUtcNow().Ticks;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Ping").ShouldMatch(
            @"static context =>\s*\{\s*"
            + @"var endpoint = context\.HttpContext\.RequestServices\.GetRequiredService<Endpoint>\(\);");
        GeneratorRunner.Handler(run, "Ping").ShouldMatch(
            @"Task Invoke\(\S+ httpContext\)\s*\{\s*"
            + @"if \(pipeline is null\)\s*\{\s*"
            + @"var endpoint = httpContext\.RequestServices\.GetRequiredService<Endpoint>\(\);");
    }

    [Fact]
    public async Task Arguments_Go_Straight_To_Handle_One_Per_Line()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Diagnostics.CodeAnalysis;
            using System.Threading.Tasks;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed class OneArgument : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/one");

                public string Handle(int a) => "";
            }

            sealed class TwoArguments : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/two");

                public string Handle(string name, int count) => "";
            }

            sealed class Voided : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/void");

                public void Handle(string name, int count)
                {
                }
            }

            sealed class Awaited : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/awaited");

                public Task<string> Handle(string name, int count) => Task.FromResult("");
            }

            sealed class Boxed : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/boxed");

                public object Handle(string name, int count) => "";
            }

            sealed class Guarded : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/guarded");

                public string Handle([DisallowNull] string? name, int count) => "";
            }

            sealed class AwaitedValue : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/awaited-value");

                public ValueTask<string> Handle(string name, int count) => ValueTask.FromResult("");
            }

            sealed record Paging(int Page = 1);

            sealed class Grouped : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/args/grouped");

                public string Handle([AsParameters] Paging paging, int count) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "OneArgument").ShouldContain(
            "return ValueTask.FromResult<object?>(endpoint.Handle(context.GetArgument<int>(0)));",
            Case.Sensitive);
        GeneratorRunner.Handler(run, "TwoArguments").ShouldContain(
            """
                        return ValueTask.FromResult<object?>(endpoint.Handle(
                            context.GetArgument<string>(0),
                            context.GetArgument<int>(1)));
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Voided").ShouldContain(
            """
                        endpoint.Handle(
                            context.GetArgument<string>(0),
                            context.GetArgument<int>(1));
                        return ValueTask.FromResult<object?>(Results.Empty);
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Awaited").ShouldContain(
            """
                        return await EndpointTask.NotNull(endpoint.Handle(
                            context.GetArgument<string>(0),
                            context.GetArgument<int>(1)));
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Boxed").ShouldContain(
            """
                        return ValueTask.FromResult<object?>((object?)endpoint.Handle(
                            context.GetArgument<string>(0),
                            context.GetArgument<int>(1)));
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Guarded").ShouldContain(
            """
                        return ValueTask.FromResult<object?>(endpoint.Handle(
                            context.GetArgument<string?>(0)!,
                            context.GetArgument<int>(1)));
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "AwaitedValue").ShouldContain(
            """
                        return await endpoint.Handle(
                            context.GetArgument<string>(0),
                            context.GetArgument<int>(1));
            """.ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Grouped").ShouldContain(
            """
                        return ValueTask.FromResult<object?>(endpoint.Handle(
                            context.GetArgument<global::TestApp.Endpoints.Paging>(0),
                            context.GetArgument<int>(1)));
            """.ReplaceLineEndings(),
            Case.Sensitive);
    }

    [Fact]
    public async Task Every_Return_Shape_Is_Mapped_To_An_Object_Result()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Http.HttpResults;

            namespace TestApp.Endpoints;

            sealed record Item(string Name, int Quantity);

            sealed class Voided : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/void");

                public void Handle()
                {
                }
            }

            sealed class VoidedTask : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/void-task");

                public Task Handle() => Task.CompletedTask;
            }

            sealed class VoidedValueTask : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/void-value-task");

                public ValueTask Handle() => ValueTask.CompletedTask;
            }

            sealed class Valued : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/value");

                public int Handle() => 1;
            }

            sealed class ValuedTask : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/value-task");

                public Task<Item> Handle() => Task.FromResult(new Item("task", 1));
            }

            sealed class ValuedValueTask : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/value-value-task");

                public ValueTask<int?> Handle() => ValueTask.FromResult<int?>(null);
            }

            sealed class Texted : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/text");

                public string? Handle() => null;
            }

            sealed class Resulted : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/result");

                public Task<Results<Ok<string>, NotFound>> Handle()
                    => Task.FromResult<Results<Ok<string>, NotFound>>(TypedResults.NotFound());
            }

            sealed class Boxed : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/boxed");

                public object Handle() => "boxed";
            }

            sealed class Untyped : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/untyped");

                public dynamic Handle() => new { Name = "untyped" };
            }

            sealed class UntypedTask : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/untyped-task");

                public Task<dynamic> Handle() => Task.FromResult<dynamic>(new { Name = "untyped" });
            }

            sealed class Streamed : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/returns/stream");

                public async IAsyncEnumerable<Item> Handle()
                {
                    await Task.Yield();
                    yield return new("stream", 1);
                }
            }
            """);
        var syncValue = "return ValueTask.FromResult<object?>(endpoint.Handle());";
        var syncObject = "return ValueTask.FromResult<object?>((object?)endpoint.Handle());";
        var taskValue = "return await EndpointTask.NotNull(endpoint.Handle());";
        (string Endpoint, bool IsAsync, string Result)[] shapes =
        [
            ("Voided", false, "return ValueTask.FromResult<object?>(Results.Empty);"),
            ("VoidedTask", true, "return Results.Empty;"),
            ("VoidedValueTask", true, "return Results.Empty;"),
            ("Valued", false, syncValue),
            ("Texted", false, syncValue),
            ("Boxed", false, syncObject),
            ("Untyped", false, syncObject),
            ("Streamed", false, syncValue),
            ("ValuedTask", true, taskValue),
            ("ValuedValueTask", true, "return await endpoint.Handle();"),
            ("Resulted", true, taskValue),
            ("UntypedTask", true, "return (object?)await EndpointTask.NotNull(endpoint.Handle());"),
        ];

        run.CompilationDiagnostics.ShouldBeEmpty();

        foreach (var (endpoint, isAsync, result) in shapes)
        {
            var handler = GeneratorRunner.Handler(run, endpoint);

            handler.ShouldContain(isAsync ? "static async context =>" : "static context =>");
            handler.ShouldNotContain(isAsync ? "static context =>" : "static async context =>");
            handler.ShouldContain(
                "var pipeline = EndpointFilters.Build(options, HandleMethod, "
                + (isAsync ? "static async context =>" : "static context =>"));
            handler.ShouldMatch(
                @"static (async )?context =>\s*\{\s*"
                + @"var endpoint = context\.HttpContext\.RequestServices\.GetRequiredService<Endpoint>\(\);");
            Regex.Count(handler, Regex.Escape(result)).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Pipeline_Is_Written_With_Its_Lambda_One_Level_In()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Ping").ShouldContain(
            """
                {
                    var pipeline = EndpointFilters.Build(options, HandleMethod, static context =>
                    {
                        var endpoint = context.HttpContext.RequestServices.GetRequiredService<Endpoint>();
                        return ValueTask.FromResult<object?>(endpoint.Handle());
                    });

            """.ReplaceLineEndings(),
            Case.Sensitive);
    }

    [Fact]
    public async Task Parameter_Types_Flow_Into_The_Typed_Context()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Diagnostics.CodeAnalysis;
            using System.Reflection;
            using System.Threading;
            using System.Threading.Tasks;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;
            using Microsoft.Extensions.Primitives;

            namespace TestApp.Endpoints;

            sealed record Stamp(int Value) : IBindableFromHttpContext<Stamp>
            {
                public static ValueTask<Stamp?> BindAsync(HttpContext context, ParameterInfo parameter)
                    => ValueTask.FromResult<Stamp?>(new(1));
            }

            sealed class Required : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/shapes/required");

                public string Handle([NotNull] int? number, [NotNull] Stamp? stamp)
                {
                    number ??= 0;
                    stamp ??= new Stamp(0);
                    return "";
                }
            }

            sealed record Item(string Name, int Quantity);

            sealed record Page(int Number = 1, string? Sort = null);

            sealed class Nullables : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/shapes/nullables");

                public string Handle(
                    int? a,
                    string? b,
                    int[]? c,
                    StringValues d,
                    Stamp e,
                    Stamp? f,
                    [AsParameters] Page page) => "";
            }

            sealed class Posted : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/shapes/posted/{id}");

                public string Handle(
                    int id,
                    Item item,
                    [FromHeader(Name = "X-Tenant")] string tenant,
                    CancellationToken token) => "";
            }

            sealed class Uploaded : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/shapes/uploaded");

                public string Handle(IFormFile file, IFormFileCollection files, HttpContext context) => "";
            }
            """,
            """
            #nullable disable

            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Oblivious : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/shapes/oblivious");

                public string Handle(string name, System.Uri link, int[] ids) => name;
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Nullables").ShouldContain("Create(httpContext, p0, p1, p2, p3, p4, p5, p6)");
        GeneratorRunner.Handler(run, "Nullables").ShouldContain("context.GetArgument<int?>(0),");
        GeneratorRunner.Handler(run, "Nullables")
            .ShouldContain("context.GetArgument<global::TestApp.Endpoints.Stamp>(4),");
        GeneratorRunner.Handler(run, "Nullables")
            .ShouldContain("context.GetArgument<global::TestApp.Endpoints.Stamp?>(5),");
        GeneratorRunner.Handler(run, "Posted").ShouldContain("Create(httpContext, p0, p1, p2, p3)");
        GeneratorRunner.Handler(run, "Uploaded").ShouldContain("Create(httpContext, p0, p1, p2)");
        GeneratorRunner.Handler(run, "Oblivious").ShouldContain("Create(httpContext, p0!, p1!, p2!)");
        GeneratorRunner.Handler(run, "Required").ShouldContain(
            "int? p0 = binder.RouteOrQuery(\"number\", isRoute0).Parse<int>();");
        GeneratorRunner.Handler(run, "Required").ShouldContain("var p1 = binder.Required(await binder.BindAsync<");
        GeneratorRunner.Handler(run, "Required").ShouldContain("Create(httpContext, p0, p1)");
    }

    [Fact]
    public async Task One_Invoke_Is_Generated_Per_Binding_Variant()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Echo : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/echo/{id}");

                public string Handle(int id) => "";
            }

            sealed class Listing : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/listing");

                public string Handle(int[] ids) => "";
            }

            sealed class Names : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/names");

                public string Handle(string context, string pipeline, string result, string objectTypeInfo) => "";
            }
            """);
        var echo = GeneratorRunner.Handler(run, "Echo");
        var listing = GeneratorRunner.Handler(run, "Listing");

        run.CompilationDiagnostics.ShouldBeEmpty();
        Regex
            .Matches(echo, @"Task (\w+)\(")
            .Select(match => match.Groups[1].Value)
            .ShouldBe(["Invoke"]);
        echo.ShouldContain("return new(Invoke, metadata?.EndpointMetadata ?? []);");
        echo.ShouldMatch(
            @"(?s)Task Invoke\(\S+ httpContext\)\s*\{\s*"
            + @"var binder = .*var p0 = .*if \(await binder\.TryWriteErrorsAsync\(\)\) return;\s*"
            + @"if \(validation is not null && !await validation\.ValidateAsync\(httpContext, p0\)\) return;\s*"
            + @"if \(pipeline is null\)\s*\{\s*"
            + @"var endpoint = httpContext\.RequestServices\.GetRequiredService<Endpoint>\(\);\s*"
            + @"await \S+\.WriteTextAsync\(httpContext, endpoint\.Handle\(p0\)\);\s*return;\s*\}\s*"
            + @"var result = await pipeline\.InvokeAsync\(\S+\.Create\(httpContext, p0\)\);\s*"
            + @"await pipeline\.WriteAsync\(httpContext, result\);\s*\}");
        Regex.Count(echo, "GetRequiredService<").ShouldBe(2);
        Regex
            .Matches(listing, @"Task (\w+)\(")
            .Select(match => match.Groups[1].Value)
            .ShouldBe(["Invoke", "InvokeBody"]);
        listing.ShouldMatch(
            @"(?s)if \(options\.DisableInferBodyFromParameters\)\s*\{"
            + @".*Task Invoke\(.*return new\(Invoke, metadata\?\.EndpointMetadata \?\? \[\]\);\s*\}"
            + @".*Task InvokeBody\(.*return new\(InvokeBody, metadata\?\.EndpointMetadata \?\? \[\]\);");
        Regex.Count(listing, "GetRequiredService<").ShouldBe(3);
    }
}
