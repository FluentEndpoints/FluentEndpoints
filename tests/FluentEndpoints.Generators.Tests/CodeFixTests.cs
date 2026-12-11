using FluentEndpoints.Generators.CodeFixes;
using FluentEndpoints.Generators.Tests.Helpers;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class CodeFixTests
{
    private const string AddHandle = "Add 'Handle' method";

    private const string MakeHandlePublic = "Make 'Handle' a public instance method";

    private const string InjectClock = "Inject 'clock' through the constructor";

    private const string Validation = """
        using FluentEndpoints.Validation;

        sealed record Address(string City);

        sealed class StrictAddressValidator : Validator<Address>;

        sealed class AddressValidator : Validator<Address>;


        """;

    private const string Preamble = """
        interface IClock;

        interface IOrders;

        sealed class AppDb;

        """;

    [Fact]
    public async Task Missing_Handle_Fix_Adds_A_Stub()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new AddHandleCodeFixProvider(),
            Source(
                """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
                }
                """),
            AddHandle);

        fixedSource.ShouldContain("public Task Handle() => Task.CompletedTask;");
    }

    [Fact]
    public async Task Missing_Handle_Fix_Adds_A_Stub_To_A_Record()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new AddHandleCodeFixProvider(),
            Source(
                """
                sealed record Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
                }
                """),
            AddHandle);

        fixedSource.ShouldContain("public Task Handle() => Task.CompletedTask;");
    }

    [Fact]
    public async Task Missing_Handle_Fix_Targets_A_Nested_Record()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new AddHandleCodeFixProvider(),
            Source(
                """
                public static class Orders
                {
                    public sealed record Create : IEndpoint
                    {
                        public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders");
                    }
                }
                """),
            AddHandle);

        fixedSource.ShouldContain("public Task Handle() => Task.CompletedTask;");
        CSharpSyntaxTree
            .ParseText(fixedSource, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken)
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Single(method => method.Identifier.Text == "Handle")
            .Parent
            .ShouldBeOfType<RecordDeclarationSyntax>()
            .Identifier.Text.ShouldBe("Create");
    }

    [Fact]
    public async Task Missing_Handle_Fix_Works_Behind_Another_Interface()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new AddHandleCodeFixProvider(),
            Source(
                """
                interface IMyEndpoint : IEndpoint;

                sealed class Indirect : IMyEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/indirect");
                }
                """),
            AddHandle);

        fixedSource.ShouldContain("public Task Handle() => Task.CompletedTask;");
    }

    [Fact]
    public async Task Static_Handle_Becomes_An_Instance_Method()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public static string Handle() => "pong";
                }
                """),
            MakeHandlePublic);

        fixedSource.ShouldContain("public string Handle() => \"pong\";");
        fixedSource.ShouldNotContain("static string Handle");
    }

    [Theory]
    [InlineData("private string Handle() => \"pong\";", "public string Handle() => \"pong\";")]
    [InlineData(
        "internal async Task<string> Handle() => await Task.FromResult(\"pong\");",
        "public async Task<string> Handle() => await Task.FromResult(\"pong\");")]
    public async Task Hidden_Handle_Becomes_Public(string declaration, string expected)
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                $$"""
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    {{declaration}}
                }
                """),
            MakeHandlePublic);

        fixedSource.ShouldContain(expected);
    }

    [Fact]
    public async Task Missing_Handle_Fix_All_Adds_A_Stub_To_Every_Endpoint()
    {
        var fixedSource = await CodeFixRunner.FixAllAsync(
            new AddHandleCodeFixProvider(),
            Source(
                """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
                }

                sealed class Pong : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/pong");
                }
                """),
            AddHandle);

        fixedSource.Split("public Task Handle() => Task.CompletedTask;").Length.ShouldBe(3);
    }

    [Fact]
    public async Task Hidden_Handle_Fix_All_Makes_Every_Handle_Public()
    {
        var fixedSource = await CodeFixRunner.FixAllAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    private string Handle() => "ping";
                }

                sealed class Pong : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/pong");

                    public static string Handle() => "pong";
                }
                """),
            MakeHandlePublic);

        fixedSource.ShouldContain("public string Handle() => \"ping\";");
        fixedSource.ShouldContain("public string Handle() => \"pong\";");
        fixedSource.ShouldNotContain("static string Handle");
    }

    [Fact]
    public void Fixes_That_Need_A_Choice_Offer_No_Fix_All()
    {
        new ChooseValidatorCodeFixProvider().GetFixAllProvider().ShouldBeNull();
        new InjectServiceCodeFixProvider().GetFixAllProvider().ShouldBeNull();
    }

    [Fact]
    public async Task Generic_Handle_Gets_No_Fix()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle<T>() => "";
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task Partial_Handle_Gets_No_Fix()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                """
                sealed partial class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    private partial string Handle();
                }

                sealed partial class Ping
                {
                    private partial string Handle() => "pong";
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task Override_Handle_Gets_No_Fix()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new MakeHandlePublicCodeFixProvider(),
            Source(
                """
                abstract class Base
                {
                    protected abstract string Handle();
                }

                sealed class Ping : Base, IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    protected override string Handle() => "pong";
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task FromServices_Parameter_Moves_To_A_New_Primary_Constructor()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                """
                sealed class GetTime : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/time");

                    public System.DateTimeOffset Handle([FromServices] System.TimeProvider clock) => clock.GetUtcNow();
                }
                """),
            InjectClock);

        fixedSource.ShouldContain("sealed class GetTime(System.TimeProvider clock) : IEndpoint");
        fixedSource.ShouldContain("public System.DateTimeOffset Handle() => clock.GetUtcNow();");
    }

    [Fact]
    public async Task Service_Is_Appended_To_The_Primary_Constructor()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class GetOrder(AppDb db) : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/{id}");

                    public string Handle(int id, [FromServices] IClock clock) => db + id.ToString() + clock;
                }
                """),
            InjectClock);

        fixedSource.ShouldContain("sealed class GetOrder(AppDb db, IClock clock) : IEndpoint");
        fixedSource.ShouldContain("public string Handle(int id) =>");
    }

    [Fact]
    public async Task Keyed_Service_Keeps_Its_Attribute()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromKeyedServices("main")] IClock clock) => clock.ToString()!;
                }
                """),
            InjectClock);

        fixedSource.ShouldContain("sealed class Ping([FromKeyedServices(\"main\")] IClock clock) : IEndpoint");
        fixedSource.ShouldContain("public string Handle() =>");
    }

    [Fact]
    public async Task Default_Value_Is_Kept()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock? clock = null) => clock?.ToString() ?? "";
                }
                """),
            InjectClock);

        fixedSource.ShouldContain("sealed class Ping(IClock? clock = null) : IEndpoint");
    }

    [Fact]
    public async Task Inferred_Interface_Parameter_Moves_To_The_Constructor()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle(IOrders orders) => orders.ToString()!;
                }
                """),
            "Inject 'orders' through the constructor");

        fixedSource.ShouldContain("sealed class Ping(IOrders orders) : IEndpoint");
        fixedSource.ShouldContain("public string Handle() => orders.ToString()!;");
    }

    [Fact]
    public async Task No_Fix_With_An_Explicit_Constructor()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping : IEndpoint
                {
                    private readonly AppDb _db;

                    public Ping(AppDb db) => _db = db;

                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => _db + clock.ToString();
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_The_Name_Is_Taken()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping : IEndpoint
                {
                    private readonly string clock = "";

                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => this.clock + clock;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_Another_Part_Has_The_Constructor()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed partial class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => clock.ToString()!;
                }

                sealed partial class Ping(AppDb db);
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_For_A_Record()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed record Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => clock.ToString()!;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_An_Explicit_Constructor_Joins_A_Primary_One()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping(AppDb db) : IEndpoint
                {
                    public Ping() : this(new AppDb())
                    {
                    }

                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => db + clock.ToString();
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_A_Base_Class_Has_The_Name()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                abstract class Base
                {
                    protected IClock? clock;
                }

                sealed class Ping : Base, IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => clock.ToString()!;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_A_Primary_Constructor_Parameter_Has_The_Name()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed class Ping(IClock clock) : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([FromServices] IClock clock) => clock.ToString()!;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_For_A_Partial_Handle()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed partial class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public partial string Handle([FromServices] IClock clock);
                }

                sealed partial class Ping
                {
                    public partial string Handle(IClock clock) => clock.ToString()!;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_For_An_AsParameters_Group_Reported_As_FE0007()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new InjectServiceCodeFixProvider(),
            Source(
                Preamble
                + """
                sealed record Query(IOrders Orders);

                sealed class Ping : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                    public string Handle([AsParameters] Query query) => query.ToString();
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task Validator_Choices_And_Disable_Are_Offered()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """));

        titles.ShouldBe(
            [
                "Validate with 'AddressValidator'",
                "Validate with 'StrictAddressValidator'",
                "Disable validation",
            ]);
    }

    [Fact]
    public async Task Chosen_Validator_Is_Added_To_Map()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'StrictAddressValidator'");

        fixedSource.ShouldContain("=> builder.MapPut(\"/addresses/{id}\").AddValidation<StrictAddressValidator>();");
    }

    [Fact]
    public async Task Disable_Validation_Is_Added_To_Map()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Disable validation");

        fixedSource.ShouldContain("=> builder.MapPut(\"/addresses/{id}\").DisableValidation();");
        fixedSource.ShouldContain("using Microsoft.AspNetCore.Builder;");
    }

    [Fact]
    public async Task Multi_Line_Chain_Gets_The_Call_On_Its_Own_Line()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                        => builder
                            .MapPut("/addresses/{id}")
                            .WithTags("addresses");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain(
            """
                    => builder
                        .MapPut("/addresses/{id}")
                        .WithTags("addresses")
                        .AddValidation<AddressValidator>();
            """);
    }

    [Fact]
    public async Task Wrapped_Arguments_Are_Not_A_Multi_Line_Chain()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                        => builder.MapPut(
                            "/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("\"/addresses/{id}\").AddValidation<AddressValidator>();");
    }

    [Fact]
    public async Task Every_Route_In_A_Block_Body_Gets_The_Call()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                    {
                        builder.MapGet("/addresses/{id}");
                        builder.MapPut("/addresses/{id}");
                    }

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("builder.MapGet(\"/addresses/{id}\").AddValidation<AddressValidator>();");
        fixedSource.ShouldContain("builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
    }

    [Fact]
    public async Task Routes_In_Nested_Functions_Are_Left_Alone()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                    {
                        builder.MapPut("/addresses/{id}");
                        System.Action later = () => { builder.MapGet("/lambda"); };
                        void Local() { builder.MapGet("/local"); }
                    }

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
        fixedSource.ShouldContain("{ builder.MapGet(\"/lambda\"); };");
        fixedSource.ShouldContain("void Local() { builder.MapGet(\"/local\"); }");
    }

    [Fact]
    public async Task Map_In_Another_Partial_Declaration_Is_Fixed()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed partial class Put : IEndpoint
                {
                    public string Handle(Address address) => address.City;
                }

                sealed partial class Put
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("=> builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
    }

    [Fact]
    public async Task Missing_Import_Is_Added()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            """
            using FluentEndpoints.Validation;

            namespace TestApp.Endpoints;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;

            sealed class Put : FluentEndpoints.IEndpoint
            {
                public static void Map(FluentEndpoints.IEndpointBuilder builder)
                    => builder.Map(System.Net.Http.HttpMethod.Put, "/addresses/{id}");

                public string Handle(Address address) => address.City;
            }
            """,
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("using FluentEndpoints;");
        fixedSource.ShouldContain(
            "builder.Map(System.Net.Http.HttpMethod.Put, \"/addresses/{id}\").AddValidation<AddressValidator>();");
    }

    [Fact]
    public async Task Global_Import_Is_Not_Repeated()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            """
            global using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp.Endpoints;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;

            sealed class Put : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                public string Handle(Address address) => address.City;
            }
            """,
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
        fixedSource.Split("using FluentEndpoints;").Length.ShouldBe(2);
    }

    [Fact]
    public async Task Nested_Validator_Keeps_Its_Container()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                """
                using FluentEndpoints.Validation;

                sealed record Address(string City);

                static class Module
                {
                    public sealed class AddressValidator : Validator<Address>;

                    public sealed class StrictAddressValidator : Validator<Address>;
                }

                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'Module.AddressValidator'");

        fixedSource.ShouldContain(".AddValidation<Module.AddressValidator>();");
    }

    [Fact]
    public async Task Same_Named_Validators_Are_Titled_With_Their_Namespaces()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new ChooseValidatorCodeFixProvider(),
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            sealed record Address(string City);

            namespace One
            {
                sealed class AddressValidator : Validator<Address>;
            }

            namespace Two
            {
                sealed class AddressValidator : Validator<Address>;
            }

            sealed class Put : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                public string Handle(Address address) => address.City;
            }
            """);

        titles.ShouldBe(
            [
                "Validate with 'One.AddressValidator'",
                "Validate with 'Two.AddressValidator'",
                "Disable validation",
            ]);
    }

    [Fact]
    public async Task No_Fix_When_A_Helper_Returns_The_Route()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                static class Routes
                {
                    public static Microsoft.AspNetCore.Builder.RouteHandlerBuilder Add(IEndpointBuilder builder)
                        => builder.MapPut("/addresses/{id}");
                }

                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => Routes.Add(builder);

                    public string Handle(Address address) => address.City;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_Stored_Route_Gets_One_Call_On_The_Mapping_Chain()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                    {
                        var route = builder.MapPut("/addresses/{id}");
                        route.WithTags("a");
                        route.WithTags("b");
                    }

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("var route = builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
        fixedSource.Split("AddValidation<").Length.ShouldBe(2);
    }

    [Fact]
    public async Task Comment_Line_In_A_Chain_Keeps_The_Indentation()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder)
                        => builder
                            .MapPut("/addresses/{id}")
                            // tags
                            .WithTags("addresses");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain(
            """
                        .WithTags("addresses")
                        .AddValidation<AddressValidator>();
            """);
    }

    [Fact]
    public async Task Validator_Is_Bound_By_Name_Not_By_The_First_Type_Called_That()
    {
        var fixedSource = await CodeFixRunner.FixAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                """
                using FluentEndpoints.Validation;

                sealed class AddressValidator<T>;

                sealed record Address(string City);

                sealed class AddressValidator : Validator<Address>;

                sealed class StrictAddressValidator : Validator<Address>;

                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");

                    public string Handle(Address address) => address.City;
                }
                """),
            "Validate with 'AddressValidator'");

        fixedSource.ShouldContain("=> builder.MapPut(\"/addresses/{id}\").AddValidation<AddressValidator>();");
    }

    [Fact]
    public async Task No_Fix_When_Map_Maps_Through_A_Helper()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                static class Routes
                {
                    public static void Add(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");
                }

                sealed class Put : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => Routes.Add(builder);

                    public string Handle(Address address) => address.City;
                }
                """));

        titles.ShouldBeEmpty();
    }

    [Fact]
    public async Task No_Fix_When_Map_Is_Inherited()
    {
        var titles = await CodeFixRunner.TitlesAsync(
            new ChooseValidatorCodeFixProvider(),
            Source(
                Validation
                + """
                class PutBase
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPut("/addresses/{id}");
                }

                sealed class Put : PutBase, IEndpoint
                {
                    public string Handle(Address address) => address.City;
                }
                """));

        titles.ShouldBeEmpty();
    }

    private static string Source(string declarations)
        => $$"""
            using System.Threading.Tasks;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;
            using Microsoft.Extensions.DependencyInjection;

            namespace TestApp.Endpoints;

            {{declarations}}
            """;
}
