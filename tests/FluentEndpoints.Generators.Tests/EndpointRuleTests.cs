using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class EndpointRuleTests
{
    private const string Body = """
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

            public string Handle() => "pong";
        }
        """;

    private const string Struct = "it is a struct; declare it as a class or a record class";

    private const string Generic = "it is generic or nested in a generic type";

    private const string Inaccessible = "it or a type it is nested in is private, protected or file-local";

    [Fact]
    public async Task Record_Endpoint_Is_Generated()
    {
        var run = await Run(
            """
            sealed record Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.Ping"));
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "ServiceCollectionDescriptorExtensions.TryAddTransient<global::TestApp.Endpoints.Ping>(services);");
    }

    [Fact]
    public async Task Endpoint_Behind_Another_Interface_Is_Generated()
    {
        var run = await Run(
            """
            interface IMyEndpoint : IEndpoint;

            sealed class Ping : IMyEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.Ping"));
    }

    [Fact]
    public async Task Missing_Handle_Is_Reported_On_IEndpoint()
    {
        var run = await Run(
            """
            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0001", "IEndpoint", Missing("Ping"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Ping").ShouldBeTrue();
        run.Sources[GeneratorRunner.RegistrationHintName]
            .ShouldContain("TryAddTransient<global::TestApp.Endpoints.Ping>(services);");
    }

    [Fact]
    public async Task Missing_Handle_Behind_Another_Interface_Is_Reported()
    {
        var run = await Run(
            """
            interface IMyEndpoint : IEndpoint;

            sealed class Indirect : IMyEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/indirect");
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0001", "Indirect", Missing("Indirect"))]);
    }

    [Fact]
    public async Task Inherited_Handle_Is_Reported()
    {
        var run = await Run(
            """
            abstract class Base : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/inherited");

                public string Handle() => "inherited";
            }

            sealed class Inherited : Base;
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0001", "Inherited", Missing("Inherited"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Inherited").ShouldBeTrue();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "TryAddTransient<global::TestApp.Endpoints.Inherited>(services);");
    }

    [Fact]
    public async Task Partial_Endpoint_Is_Reported_Once()
    {
        var run = await Run(
            """
            interface IMyEndpoint : IEndpoint;

            sealed partial class Ping
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
            }

            sealed partial class Ping : IMyEndpoint;

            sealed partial class Ping : System.IDisposable
            {
                public void Dispose()
                {
                }
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0001", "Ping", Missing("Ping"))]);
        var location = run.AnalyzerDiagnostics.Single().Location;
        location.SourceSpan.Start.ShouldBe(
            location.SourceTree!.ToString().IndexOf("Ping : IMyEndpoint;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Partial_Endpoint_Is_Reported_On_IEndpoint_After_Another_Base_List()
    {
        var run = await Run(
            """
            sealed partial class Ping : System.IDisposable
            {
                public void Dispose()
                {
                }
            }

            sealed partial class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0001", "IEndpoint", Missing("Ping"))]);
    }

    [Theory]
    [InlineData("struct Ping : IEndpoint " + Body, Struct)]
    [InlineData("record struct Ping : IEndpoint " + Body, Struct)]
    [InlineData("sealed class Ping<T> : IEndpoint " + Body, Generic)]
    [InlineData("sealed class Outer<T> { public sealed class Ping : IEndpoint " + Body + " }", Generic)]
    [InlineData("file sealed class Ping : IEndpoint " + Body, Inaccessible)]
    [InlineData("sealed class Outer { private sealed class Ping : IEndpoint " + Body + " }", Inaccessible)]
    [InlineData(
        "sealed class Outer { private sealed class Inner { public sealed class Ping : IEndpoint " + Body + " } }",
        Inaccessible)]
    public async Task Unsupported_Endpoint_Types_Are_Reported(string declaration, string reason)
    {
        var run = await Run(declaration);

        GeneratorRunner.Reported(run).ShouldBe([("FE0013", "Ping", $"Endpoint 'Ping' cannot be generated: {reason}")]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [GeneratorRunner.RegistrationHintName, GeneratorRunner.MappingHintName, GeneratorRunner.ValidationHintName],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Unsupported_Endpoint_Type_Replaces_The_Handle_Rules()
    {
        var run = await Run(
            """
            sealed class Ping<T> : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0013", "Ping", $"Endpoint 'Ping' cannot be generated: {Generic}")]);
    }

    [Fact]
    public async Task Explicit_Map_Implementation_Is_Generated()
    {
        var run = await Run(
            """
            sealed class Explicit : IEndpoint
            {
                static void IEndpoint.Map(IEndpointBuilder builder) => builder.MapGet("/explicit");

                public string Handle() => "explicit";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.EndpointHintName("TestApp.Endpoints.Explicit")].ShouldContain(
            "EndpointBuilder.Map<Endpoint>(routes, \"Explicit\", HandleMethod, PopulateMetadata, "
            + "CreateRequestDelegate);");
    }

    [Fact]
    public async Task Handle_Overload_In_A_Base_Class_Is_Ignored()
    {
        var run = await Run(
            """
            class HandleBase
            {
                public string Handle(int id) => "base";
            }

            sealed class BaseOverload : HandleBase, IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/base-overload");

                public string Handle() => "derived";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.EndpointHintName("TestApp.Endpoints.BaseOverload")]
            .ShouldContain("GetMethod(nameof(Endpoint.Handle), EndpointBuilder.HandleFlags)");
    }

    [Fact]
    public async Task Async_Void_Handle_Is_Reported()
    {
        var run = await Run(
            """
            using System.Threading.Tasks;

            sealed class AsyncVoid : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/async-void");

                public async void Handle() => await Task.Yield();
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe(
        [
            (
                "FE0014",
                "void",
                "'AsyncVoid.Handle' is async void; return Task or ValueTask so the request waits for it "
                + "and its exceptions reach ASP.NET Core"),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.AsyncVoid").ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_Overloads_Are_Reported_And_Skipped()
    {
        var run = await Run(
            """
            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";

                public string Handle(int id) => "pong";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe(
        [
            ("FE0003", "Handle", "Endpoint 'Ping' declares 2 'Handle' methods; exactly one is required"),
            ("FE0003", "Handle", "Endpoint 'Ping' declares 2 'Handle' methods; exactly one is required"),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Ping").ShouldBeTrue();
    }

    [Fact]
    public async Task Static_Handle_Is_Reported_And_Skipped()
    {
        var run = await Run(
            """
            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public static string Handle() => "pong";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe(
            [("FE0002", "Handle", "'Handle' on endpoint 'Ping' must be a public, non-static, non-generic method")]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Ping").ShouldBeTrue();
    }

    [Fact]
    public async Task Error_Types_In_Handle_Add_No_Errors_To_Generated_Files()
    {
        var run = await Run(
            """
            using System.Threading.Tasks;

            sealed class UnknownBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/unknown-body");

                public string Handle(Unknown body) => "unknown";
            }

            sealed class MissingResult : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/missing-result");

                public Task<Missing> Handle() => null!;
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics
            .Select(diagnostic => (diagnostic.Id, diagnostic.Location.SourceTree!.FilePath))
            .ShouldBe([("CS0246", ""), ("CS0246", "")]);
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.UnknownBody").ShouldBeTrue();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.MissingResult").ShouldBeTrue();
    }

    private static Task<GeneratorRun> Run(string declarations)
        => GeneratorRunner.RunAsync(
            $$"""
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            {{declarations}}
            """);

    private static string Missing(string endpoint)
        => $"Endpoint '{endpoint}' must declare a public instance method 'Handle' that processes the request";
}
