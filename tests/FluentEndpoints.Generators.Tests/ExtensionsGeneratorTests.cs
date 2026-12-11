using System.Text.RegularExpressions;
using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class ExtensionsGeneratorTests
{
    [Fact]
    public async Task Registers_And_Maps_An_Endpoint()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Ping : FluentEndpoints.IEndpoint
            {
                public static void Map(FluentEndpoints.IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "ServiceCollectionDescriptorExtensions.TryAddTransient<global::TestApp.Endpoints.Ping>(services);");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "global::FluentEndpoints.Generated.RuntimeServices.Add(services);");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("Microsoft.AspNetCore");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "using global::Microsoft.Extensions.DependencyInjection.Extensions;",
            Case.Sensitive);
        Regex.Count(run.Sources[GeneratorRunner.RegistrationHintName], @"(?<!using )global::Microsoft\.Extensions")
            .ShouldBe(0);
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("MapFluentEndpoints");
    }

    [Fact]
    public async Task Parameterless_Endpoint_Is_A_Transient_Service()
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
        run.Sources[GeneratorRunner.RegistrationHintName]
            .ShouldContain("TryAddTransient<global::TestApp.Endpoints.Ping>(services);");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("Scoped");
        GeneratorRunner.Handler(run, "Ping").ShouldContain("GetRequiredService<Endpoint>()");
        GeneratorRunner.Handler(run, "Ping").ShouldNotContain("new Endpoint()");
    }

    [Fact]
    public async Task Endpoint_With_Dependencies_Is_A_Transient_Service()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class GetUser(TimeProvider clock) : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/user");

                public long Handle() => clock.GetUtcNow().Ticks;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName]
            .ShouldContain("TryAddTransient<global::TestApp.Endpoints.GetUser>(");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("Scoped");
        GeneratorRunner.Handler(run, "GetUser").ShouldContain("GetRequiredService<Endpoint>()");
    }

    [Fact]
    public async Task Mapping_Returns_A_Convention_Builder_For_A_Group()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal static class FluentEndpointsEndpointRouteBuilderExtensions");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain(
                "public static IEndpointConventionBuilder MapFluentEndpoints(this IEndpointRouteBuilder builder)");
        Regex.Count(
                run.Sources[GeneratorRunner.MappingHintName],
                Regex.Escape("var group = builder.MapGroup(string.Empty);"))
            .ShouldBe(2);
        Regex.Count(run.Sources[GeneratorRunner.MappingHintName], "return group;").ShouldBe(2);
    }

    [Fact]
    public async Task Mapping_File_Declares_No_Endpoint_Map()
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
        run.Sources[GeneratorRunner.MappingHintName].ShouldNotContain("static void Map_");
        run.Sources[GeneratorRunner.MappingHintName].ShouldNotContain("partial void");
    }

    [Fact]
    public async Task Shared_Files_Without_Endpoints()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            namespace TestApp;

            static class Routes
            {
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [GeneratorRunner.RegistrationHintName, GeneratorRunner.MappingHintName, GeneratorRunner.ValidationHintName],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Validation_Bridge_Needs_The_Validation_Library()
    {
        var run = await GeneratorRunner.RunWithoutValidationAsync(
            """
            namespace TestApp;

            static class Routes
            {
            }
            """);

        run.Sources.Keys.ShouldBe(
            [GeneratorRunner.RegistrationHintName, GeneratorRunner.MappingHintName],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Mapping_File_Compiles_Without_Endpoints()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints();
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Endpoints_Sharing_A_Name_Get_Their_Own_Files()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/ping");

                    public string Handle() => "users";
                }
            }

            namespace TestApp.Endpoints.Orders
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/ping");

                    public string Handle() => "orders";
                }

                static class Archive
                {
                    public sealed class Ping : IEndpoint
                    {
                        public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/archive/ping");

                        public string Handle() => "archive";
                    }
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [
                GeneratorRunner.RegistrationHintName,
                GeneratorRunner.MappingHintName,
                GeneratorRunner.ValidationHintName,
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Users.Ping"),
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Orders.Ping"),
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Orders.Archive+Ping"),
            ],
            ignoreOrder: true);
        Regex.Count(
                run.Sources[GeneratorRunner.MappingHintName],
                $@"\.{GeneratorRunner.ContainerName}\.Map_\w+\(routes\);")
            .ShouldBe(3);
    }

    [Fact]
    public async Task Endpoints_Differing_Only_In_Case_Get_Distinct_Files()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "ping";
            }

            sealed class PING : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping/upper");

                public string Handle() => "PING";
            }

            sealed class Pong : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/pong");

                public string Handle() => "pong";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [
                GeneratorRunner.RegistrationHintName,
                GeneratorRunner.MappingHintName,
                GeneratorRunner.ValidationHintName,
                "TestApp.Endpoints.Ping-3957740a.Endpoint.g.cs",
                "TestApp.Endpoints.PING-be0e882a.Endpoint.g.cs",
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Pong"),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Endpoints_Sharing_A_Class_Name_Are_Named_By_Their_Path()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle() => "pong";
                }

                sealed class Get : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/get");

                    public string Handle() => "get";
                }
            }

            namespace TestApp.Endpoints.Users
            {
                sealed class Get : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users");

                    public string Handle() => "users";
                }

                sealed class Find : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/find");

                    public string Handle() => "users/find";
                }
            }

            namespace TestApp.Endpoints.Orders
            {
                sealed class Get : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders");

                    public string Handle() => "orders";
                }
            }

            namespace TestApp.Users
            {
                sealed class Find : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/app/users/find");

                    public string Handle() => "app/users/find";
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();

        foreach (var (endpoint, name) in new[]
        {
            ("TestApp.Endpoints.Users.Get", "Users.Get"),
            ("TestApp.Endpoints.Orders.Get", "Orders.Get"),
            ("TestApp.Endpoints.Get", "Get"),
            ("TestApp.Endpoints.Ping", "Ping"),
            ("TestApp.Users.Find", "TestApp.Users.Find"),
            ("TestApp.Endpoints.Users.Find", "TestApp.Endpoints.Users.Find"),
        })
        {
            run.Sources[GeneratorRunner.EndpointHintName(endpoint)]
                .ShouldContain($"routes, \"{name}\", HandleMethod", Case.Sensitive);
        }
    }

    [Fact]
    public async Task Endpoints_Sharing_A_Path_Are_Named_By_Their_Full_Name()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.@event
            {
                sealed class Get : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/event");

                    public string Handle() => "event";
                }
            }

            namespace TestApp.@event
            {
                sealed class Get : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/app/event");

                    public string Handle() => "app/event";
                }
            }

            namespace TestApp.Endpoints.Orders
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/ping");

                    public string Handle() => "orders";
                }

                static class Archive
                {
                    public sealed class Ping : IEndpoint
                    {
                        public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/archive/ping");

                        public string Handle() => "archive";
                    }
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();

        foreach (var (endpoint, name) in new[]
        {
            ("TestApp.Endpoints.event.Get", "TestApp.Endpoints.event.Get"),
            ("TestApp.event.Get", "TestApp.event.Get"),
            ("TestApp.Endpoints.Orders.Ping", "TestApp.Endpoints.Orders.Ping"),
            ("TestApp.Endpoints.Orders.Archive+Ping", "TestApp.Endpoints.Orders.Archive.Ping"),
        })
        {
            run.Sources[GeneratorRunner.EndpointHintName(endpoint)]
                .ShouldContain($"routes, \"{name}\", HandleMethod", Case.Sensitive);
        }
    }

    [Fact]
    public async Task Endpoints_Named_Like_Shared_Files_Get_Their_Own_Files()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace EndpointRouteBuilder
            {
                sealed class Extensions : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/routes");

                    public string Handle() => "routes";
                }
            }

            namespace ServiceCollection
            {
                sealed class Extensions : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/services");

                    public string Handle() => "services";
                }
            }

            sealed class EndpointValidation : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/validation");

                public string Handle() => "validation";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [
                GeneratorRunner.RegistrationHintName,
                GeneratorRunner.MappingHintName,
                GeneratorRunner.ValidationHintName,
                GeneratorRunner.EndpointHintName("EndpointRouteBuilder.Extensions"),
                GeneratorRunner.EndpointHintName("ServiceCollection.Extensions"),
                GeneratorRunner.EndpointHintName("EndpointValidation"),
            ],
            ignoreOrder: true);
        Regex.Count(
                run.Sources[GeneratorRunner.MappingHintName],
                $@"\.{GeneratorRunner.ContainerName}\.Map_\w+\(routes\);")
            .ShouldBe(3);
    }

    [Theory]
    [InlineData("FluentEndpoints")]
    [InlineData("TestApp")]
    public async Task Endpoints_Named_Like_Generated_Types_Compile(string @namespace)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using FluentEndpoints;

            namespace {{@namespace}};

            sealed record ParameterValidator(string Text);

            sealed record IParameterValidator(string Text);

            sealed record ReferenceValidator(string Text);

            record struct ValueValidator(string Text);

            sealed class Assembly_TestApp : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/assembly");

                public string Handle(ParameterValidator note) => note.Text;
            }

            sealed class Endpoints : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/endpoints");

                public string Handle(IParameterValidator note) => note.Text;
            }

            sealed class EndpointsGroup : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/endpoints-group");

                public string Handle(ParameterValidator note) => note.Text;
            }

            sealed class IEndpointGroup : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/group");

                public string Handle(ReferenceValidator note) => note.Text;
            }

            sealed class MarkerService : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/marker");

                public string Handle(ValueValidator note) => note.Text;
            }

            sealed class EndpointHandler : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/handler");

                public string Handle(ParameterValidator note) => note.Text;
            }

            sealed class ExceptGroup : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/except");

                public string Handle(IParameterValidator note) => note.Text;
            }

            sealed class EndpointValidation : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/validation");

                public string Handle(ReferenceValidator note) => note.Text;
            }

            sealed class ErrorKeys : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/keys");

                public string Handle(ValueValidator note) => note.Text;
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [
                GeneratorRunner.RegistrationHintName,
                GeneratorRunner.MappingHintName,
                GeneratorRunner.ValidationHintName,
                GeneratorRunner.EndpointHintName($"{@namespace}.Assembly_TestApp"),
                GeneratorRunner.EndpointHintName($"{@namespace}.Endpoints"),
                GeneratorRunner.EndpointHintName($"{@namespace}.EndpointsGroup"),
                GeneratorRunner.EndpointHintName($"{@namespace}.IEndpointGroup"),
                GeneratorRunner.EndpointHintName($"{@namespace}.MarkerService"),
                GeneratorRunner.EndpointHintName($"{@namespace}.EndpointHandler"),
                GeneratorRunner.EndpointHintName($"{@namespace}.ExceptGroup"),
                GeneratorRunner.EndpointHintName($"{@namespace}.EndpointValidation"),
                GeneratorRunner.EndpointHintName($"{@namespace}.ErrorKeys"),
            ],
            ignoreOrder: true);
        Regex.Count(
                run.Sources[GeneratorRunner.MappingHintName],
                $@"\.{GeneratorRunner.ContainerName}\.Map_\w+\(routes\);")
            .ShouldBe(9);
    }

    [Fact]
    public async Task Namespaces_Named_Like_Generated_Types_Compile()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle() => "pong";
                }
            }

            namespace TestApp.Endpoints.Assembly_TestApp.MarkerService.IEndpointGroup
            {
                sealed class Pong : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/pong");

                    public string Handle() => "ping";
                }
            }

            namespace TestApp.Endpoints.EndpointHandler.ExceptGroup
            {
                sealed class Echo : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/echo");

                    public string Handle() => "echo";
                }
            }

            namespace TestApp.Endpoints.EndpointValidation.ParameterValidator.IParameterValidator
            {
                sealed class Check : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/check");

                    public string Handle() => "check";
                }
            }

            namespace TestApp.Endpoints.ReferenceValidator.ValueValidator.ErrorKeys
            {
                sealed record Note(string Text);

                sealed class Post : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPost("/post");

                    public string Handle(Note note) => note.Text;
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Assembly_TestApp.MarkerService.IEndpointGroup);
                    routes.MapFluentEndpoints(x => x.EndpointHandler.Except(handler => handler.ExceptGroup));
                    routes.MapFluentEndpoints(x => x.EndpointValidation.ParameterValidator.IParameterValidator);
                    routes.MapFluentEndpoints(x => x.ReferenceValidator.ValueValidator.ErrorKeys);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public Assembly_TestAppGroup Assembly_TestApp { get; } = new();");
    }

    [Fact]
    public async Task Namespaces_Named_Like_Their_Neighbours_Compile()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users
            {
                sealed class UsersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users");

                    public string Handle() => "users";
                }
            }

            namespace TestApp.Endpoints.Users.Users
            {
                sealed class NestedPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/users");

                    public string Handle() => "nested";
                }
            }

            namespace TestApp.Endpoints.Orders
            {
                sealed class OrdersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders");

                    public string Handle() => "orders";
                }
            }

            namespace TestApp.Endpoints.OrdersGroup
            {
                sealed class SiblingPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders-group");

                    public string Handle() => "sibling";
                }
            }

            namespace TestApp.Endpoints.Items.ItemsGroup
            {
                sealed class ChildPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/items/items-group");

                    public string Handle() => "child";
                }
            }

            namespace TestApp.Endpoints.Shared.IEndpoint
            {
                sealed class InterfacePing : global::FluentEndpoints.IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/interface");

                    public string Handle() => "interface";
                }
            }

            namespace TestApp.Endpoints.Task
            {
                sealed class TaskPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/task");

                    public string Handle() => "task";
                }
            }

            namespace TestApp.Endpoints.Uri
            {
                sealed class UriPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/uri");

                    public string Handle() => "uri";
                }
            }

            namespace TestApp.Endpoints.Group
            {
                sealed class GroupPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/group");

                    public string Handle() => "group";
                }
            }

            namespace TestApp.Endpoints.@event
            {
                sealed class EventPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/event");

                    public string Handle() => "event";
                }
            }

            namespace TestApp.Endpoints.Except
            {
                sealed class ExceptPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/except");

                    public string Handle() => "except";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users.Users);
                    routes.MapFluentEndpoints(x => x.Users.Except(u => u.Users));
                    routes.MapFluentEndpoints(x => x.Orders);
                    routes.MapFluentEndpoints(x => x.OrdersGroup);
                    routes.MapFluentEndpoints(x => x.Items.ItemsGroup);
                    routes.MapFluentEndpoints(x => x.Shared.IEndpoint);
                    routes.MapFluentEndpoints(x => x.Task);
                    routes.MapFluentEndpoints(x => x.Uri);
                    routes.MapFluentEndpoints(x => x.Group);
                    routes.MapFluentEndpoints(x => x.@event);
                    routes.MapFluentEndpoints(x => x.Except);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public UsersGroup Users { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public UsersGroup2 Users { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal sealed class UsersGroup2 : IEndpointGroup");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public OrdersGroup2 Orders { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public OrdersGroupGroup OrdersGroup { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal sealed class OrdersGroup2 : IEndpointGroup");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public ItemsGroup2 Items { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public ItemsGroupGroup ItemsGroup { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal sealed class ItemsGroup2 : IEndpointGroup");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public IEndpointGroup2 IEndpoint { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal sealed class IEndpointGroup2 : IEndpointGroup");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public TaskGroup Task { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public UriGroup Uri { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public GroupGroup Group { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public eventGroup @event { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public ExceptGroup Except { get; } = new();");
    }

    [Fact]
    public async Task Same_Named_Nested_Namespaces_Get_Their_Own_Classes()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users.Public
            {
                sealed class UsersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/public");

                    public string Handle() => "users";
                }
            }

            namespace TestApp.Endpoints.Orders.Public
            {
                sealed class OrdersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/public");

                    public string Handle() => "orders";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users.Public);
                    routes.MapFluentEndpoints(x => x.Orders.Public);
                }
            }
            """);

        var mapping = run.Sources[GeneratorRunner.MappingHintName];

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        Regex.Count(mapping, "internal sealed class PublicGroup : IEndpointGroup").ShouldBe(2);
        Regex.Count(mapping, Regex.Escape("public PublicGroup Public { get; } = new();")).ShouldBe(2);
    }

    [Fact]
    public async Task Classes_Clashing_Repeatedly_Get_The_Next_Free_Number()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users
            {
                sealed class UsersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users");

                    public string Handle() => "users";
                }
            }

            namespace TestApp.Endpoints.UsersGroup
            {
                sealed class GroupPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users-group");

                    public string Handle() => "group";
                }
            }

            namespace TestApp.Endpoints.UsersGroup2
            {
                sealed class NumberPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users-group2");

                    public string Handle() => "number";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users);
                    routes.MapFluentEndpoints(x => x.UsersGroup);
                    routes.MapFluentEndpoints(x => x.UsersGroup2);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public UsersGroup3 Users { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public UsersGroupGroup UsersGroup { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public UsersGroup2Group UsersGroup2 { get; } = new();");
    }

    [Fact]
    public async Task Classes_Numbers_Grow_With_The_Depth_Of_Equal_Segments()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users.Users.Users
            {
                sealed class DeepPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/users/users");

                    public string Handle() => "deep";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users.Users.Users);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName].ShouldMatch(
            @"internal sealed class UsersGroup : IEndpointGroup\s*\{\s*public UsersGroup2 Users \{ get; \} = new\(\);"
            + @"[\s\S]*?internal sealed class UsersGroup2 : IEndpointGroup\s*\{\s*"
            + @"public UsersGroup3 Users \{ get; \} = new\(\);"
            + @"[\s\S]*?internal sealed class UsersGroup3 : IEndpointGroup");
    }

    [Theory]
    [InlineData("Microsoft.AspNetCore.Routing")]
    [InlineData("System")]
    public async Task User_Types_Named_Like_The_Selector_Root_Compile(string @namespace)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using FluentEndpoints;

            namespace {{@namespace}}
            {
                public sealed class EndpointsGroup;
            }

            namespace TestApp.Endpoints
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle() => "pong";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints();
                    routes.MapFluentEndpoints(x => x);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Marker_Named_Like_A_Type_In_An_Imported_Namespace_Compiles()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            namespace Microsoft.AspNetCore.Builder;

            public sealed class MarkerService;
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Projects_Joined_By_InternalsVisibleTo_Compile()
    {
        var module = await GeneratorRunner.RunAsync(
            new RunSettings(AssemblyName: "Module"),
            """
            using System.Runtime.CompilerServices;
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            [assembly: InternalsVisibleTo("TestApp")]

            namespace Module
            {
                sealed record Note(string Text);

                sealed class NoteValidator : Validator<Note>
                {
                    public NoteValidator() => RuleFor(x => x.Text).NotEmpty();
                }
            }

            namespace Module.Endpoints
            {
                sealed class Post : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPost("/notes");

                    public string Handle(Note note) => note.Text;
                }
            }
            """);

        var app = await GeneratorRunner.RunAsync(
            new RunSettings(References: [module.Output.ToMetadataReference()]),
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp.Endpoints;

            sealed record Item(string Name);

            sealed class ItemValidator : Validator<Item>
            {
                public ItemValidator() => RuleFor(x => x.Name).NotEmpty();
            }

            sealed class Post : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/items");

                public string Handle(Item item) => item.Name;
            }
            """);

        module.AnalyzerDiagnostics.ShouldBeEmpty();
        module.CompilationDiagnostics.ShouldBeEmpty();
        app.AnalyzerDiagnostics.ShouldBeEmpty();
        app.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task User_Types_In_A_Generated_Namespace_Do_Not_Collide()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            namespace TestApp.Generated
            {
                public sealed class Endpoints;

                public interface IEndpointGroup;
            }
            """,
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Users;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/ping");

                public string Handle() => "pong";
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapUsers(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("My-Api", "My_Api", false)]
    [InlineData("My-Api", "My_Api", true)]
    [InlineData("1Api", "_1Api", false)]
    [InlineData("1Api", "_1Api", true)]
    [InlineData("my.event.api", "my.@event.api", false)]
    [InlineData("my.event.api", "my.@event.api", true)]
    public async Task Root_Namespaces_That_Are_Not_Identifiers_Map_Their_Endpoints(
        string root,
        string code,
        bool fromAssemblyName)
    {
        var run = await GeneratorRunner.RunAsync(
            new RunSettings(
                AssemblyName: root,
                GlobalOptions: fromAssemblyName
                    ? null
                    : new Dictionary<string, string> { ["build_property.RootNamespace"] = root }),
            $$"""
            using FluentEndpoints;

            namespace {{code}}.Endpoints.Users;

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/ping");

                public string Handle() => "pong";
            }
            """,
            $$"""
            using Microsoft.AspNetCore.Routing;

            namespace {{code}};

            static class Routes
            {
                public static void MapUsers(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Users);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Any_Namespace_Segment_Names_A_Selector_Node()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Map
            {
                sealed class MapPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/map");

                    public string Handle() => "map";
                }
            }

            namespace TestApp.Endpoints.Except
            {
                sealed class ExceptPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/except");

                    public string Handle() => "except";
                }
            }

            namespace TestApp.Endpoints.TryMap
            {
                sealed class TryMapPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/try-map");

                    public string Handle() => "try-map";
                }
            }

            namespace TestApp.Endpoints.ToString
            {
                sealed class ToStringPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/to-string");

                    public string Handle() => "to-string";
                }
            }

            namespace TestApp.Endpoints.@event
            {
                sealed class EventPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/event");

                    public string Handle() => "event";
                }
            }

            namespace TestApp.Endpoints.Users
            {
                sealed class UsersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users");

                    public string Handle() => "users";
                }
            }

            namespace TestApp.Endpoints.Users.Public
            {
                sealed class PublicPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/public");

                    public string Handle() => "public";
                }
            }

            namespace TestApp.Endpoints.UsersPublic
            {
                sealed class UsersPublicPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users-public");

                    public string Handle() => "users-public";
                }
            }

            namespace TestApp.Endpoints.Endpoints
            {
                sealed class EndpointsPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/endpoints");

                    public string Handle() => "endpoints";
                }
            }

            namespace TestApp.Endpoints.Users.Endpoints_Users
            {
                sealed class EndpointsUsersPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/endpoints-users");

                    public string Handle() => "endpoints-users";
                }
            }

            namespace Endpoints.Admin
            {
                sealed class AdminPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/admin");

                    public string Handle() => "admin";
                }
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAll(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.Map);
                    routes.MapFluentEndpoints(x => x.@event);
                    routes.MapFluentEndpoints(x => x.Users.Except(u => u.Public));
                    routes.MapFluentEndpoints(x => x.Admin);
                    routes.MapFluentEndpoints(x => x.Endpoints);
                    routes.MapFluentEndpoints(x => x.Users.Endpoints_Users);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public PublicGroup Public { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public UsersPublicGroup UsersPublic { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("public eventGroup @event { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public new ToStringGroup ToString { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("internal sealed class EndpointsGroup2 : IEndpointGroup");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public EndpointsGroup2 Endpoints { get; } = new();");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("public Endpoints_UsersGroup Endpoints_Users { get; } = new();");
    }

    [Fact]
    public async Task Namespace_Named_Like_A_Map_Parameter_Maps_Its_Node()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.routes
            {
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/routes");

                    public string Handle() => "routes";
                }
            }

            namespace TestApp.Endpoints.excluded
            {
                sealed class Pong : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/excluded");

                    public string Handle() => "excluded";
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("((IEndpointGroup)this.routes).Map(routes, excluded);");
        run.Sources[GeneratorRunner.MappingHintName]
            .ShouldContain("((IEndpointGroup)this.excluded).Map(routes, excluded);");
    }

    [Fact]
    public async Task Namespaces_Named_Like_Object_Members_Compile()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints.Equals
            {
                sealed class EqualsPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/equals");

                    public string Handle() => "equals";
                }
            }

            namespace TestApp.Endpoints.GetHashCode
            {
                sealed class GetHashCodePing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/get-hash-code");

                    public string Handle() => "get-hash-code";
                }
            }

            namespace TestApp.Endpoints.GetType
            {
                sealed class GetTypePing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/get-type");

                    public string Handle() => "get-type";
                }
            }

            namespace TestApp.Endpoints.MemberwiseClone
            {
                sealed class MemberwiseClonePing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/memberwise-clone");

                    public string Handle() => "memberwise-clone";
                }
            }

            namespace TestApp.Endpoints.ReferenceEquals
            {
                sealed class ReferenceEqualsPing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/reference-equals");

                    public string Handle() => "reference-equals";
                }
            }

            namespace TestApp.Endpoints.Finalize
            {
                sealed class FinalizePing : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/finalize");

                    public string Handle() => "finalize";
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Skipped_Endpoint_Keeps_Its_Registration_And_Throws_When_Mapped()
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

            sealed class Count : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/count");

                public string Handle(ref int count) => "";
            }
            """);

        GeneratorRunner.Reported(run)
            .Select(diagnostic => diagnostic.Id)
            .ShouldBe(["FE0008"]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Keys.ShouldBe(
            [
                GeneratorRunner.RegistrationHintName,
                GeneratorRunner.MappingHintName,
                GeneratorRunner.ValidationHintName,
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Ping"),
                GeneratorRunner.EndpointHintName("TestApp.Endpoints.Count"),
            ],
            ignoreOrder: true);
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Count").ShouldBeTrue();
        run.Sources[GeneratorRunner.RegistrationHintName]
            .ShouldContain("TryAddTransient<global::TestApp.Endpoints.Count>(services);");
        run.Sources[GeneratorRunner.MappingHintName].ShouldContain("Map_TestApp_Endpoints_Count(routes);");
    }

    [Fact]
    public async Task Partial_Endpoint_Is_Generated_Once()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed partial class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "pong";
            }

            sealed partial class Ping : IDisposable
            {
                public void Dispose()
                {
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.Ping"));
        Regex.Count(run.Sources[GeneratorRunner.RegistrationHintName], "TryAddTransient<").ShouldBe(1);
    }

    [Fact]
    public async Task Dependency_Injection_Extensions_Namespace_Stays_Importable()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.DependencyInjection.Extensions;

            namespace TestApp;

            static class Registration
            {
                public static void Register(IServiceCollection services)
                {
                    services.TryAddSingleton<object>();
                    services.AddFluentEndpoints();
                }
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Call_On_The_Result_Of_AddFluentEndpoints_Does_Not_Compile()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using Microsoft.Extensions.DependencyInjection;

            namespace TestApp;

            static class Registration
            {
                public static void Register(IServiceCollection services)
                    => services.AddFluentEndpoints().AddOptions();
            }
            """);

        run.CompilationDiagnostics
            .Select(diagnostic => diagnostic.Id)
            .ShouldBe(["CS0023"]);
    }

    [Fact]
    public async Task Route_Handler_Conventions_Are_Available_In_Map()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using System.Threading.Tasks;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed record Item(string Name);

            sealed class AuditFilter : IEndpointFilter
            {
                public ValueTask<object?> InvokeAsync(
                    EndpointFilterInvocationContext context,
                    EndpointFilterDelegate next)
                    => next(context);
            }

            sealed class Create : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder.MapPost("/items")
                        .Produces<Item>(201)
                        .Accepts<Item>("application/json")
                        .AddEndpointFilter<AuditFilter>();

                public Item Handle(Item item) => item;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.AnalyzerDiagnostics.ShouldBeEmpty();
    }
}
