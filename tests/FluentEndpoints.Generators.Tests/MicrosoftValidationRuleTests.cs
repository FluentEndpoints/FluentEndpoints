using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class MicrosoftValidationRuleTests
{
    private const string Endpoint =
        """
        sealed class Subject : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/subject");

            public string Handle() => "";
        }
        """;

    [Theory]
    [InlineData("services.AddValidation()")]
    [InlineData("services.AddValidation(options => options.MaxDepth = 4)")]
    [InlineData("ValidationServiceCollectionExtensions.AddValidation(services)")]
    public async Task Microsofts_AddValidation_Is_Reported_Next_To_An_Endpoint(string call)
    {
        var run = await Run(call, Endpoint);

        GeneratorRunner.Reported(run).ShouldBe(
            [
                (
                    "FE0016",
                    "AddValidation",
                    "Microsoft's validation does not discover the types FluentEndpoints endpoints take, so their "
                    + "DataAnnotations do not run, and its filter wraps every endpoint that takes a complex type. "
                    + "Validate with FluentEndpoints.Validation instead, or suppress FE0016 when the call serves "
                    + "minimal-API endpoints in the same project."),
            ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Microsofts_AddValidation_Is_Not_Reported_Without_An_Endpoint()
    {
        var run = await Run("services.AddValidation()", "");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task FluentEndpoints_AddValidation_Is_Not_Reported()
    {
        var run = await Run(
            "_ = services",
            """
            sealed record Order(string Number);

            sealed class OrderValidator : Validator<Order>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPost("/orders")
                        .AddValidation<OrderValidator>();

                public string Handle(Order order) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Another_AddValidation_Extension_Is_Not_Reported()
    {
        var run = await Run(
            "services.AddValidation()",
            $$"""
            {{Endpoint}}

            static class OwnExtensions
            {
                public static IServiceCollection AddValidation(this IServiceCollection services) => services;
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_Lookalike_Of_Microsofts_Extension_Type_Is_Not_Reported()
    {
        var run = await Run(
            "services.AddValidation()",
            Endpoint,
            """
            namespace Microsoft.Extensions.DependencyInjection;

            static class ValidationServiceCollectionExtensions
            {
                public static IServiceCollection AddValidation(this IServiceCollection services) => services;
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    private static Task<GeneratorRun> Run(string statement, string declarations, params string[] others)
        => GeneratorRunner.RunAsync(
            [
                $$"""
                using FluentEndpoints;
                using FluentEndpoints.Validation;
                using Microsoft.AspNetCore.Builder;
                using Microsoft.Extensions.DependencyInjection;

                namespace TestApp;

                {{declarations}}

                static class Startup
                {
                    public static void Configure(IServiceCollection services)
                    {
                        {{statement}};
                    }
                }
                """,
                .. others,
            ]);
}
