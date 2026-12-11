using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class ValidatorRuleTests
{
    [Theory]
    [InlineData("Address address", "Address", "AddressValidator, StrictAddressValidator")]
    [InlineData("Address? address", "Address", "AddressValidator, StrictAddressValidator")]
    [InlineData("Zone? first, [AsParameters] Zone second", "Zone", "StrictZoneValidator, ZoneValidator")]
    public async Task Ambiguous_Validators_Are_Reported(string parameters, string type, string validators)
    {
        var run = await Run(parameters, "builder.MapPut(\"/subject\")");

        GeneratorRunner.Reported(run).ShouldBe([("FE0009", "Subject", Ambiguous(type, validators))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Ambiguity_Ignores_A_Validator_That_Cannot_Be_Registered()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>
            {
                public AddressValidator() => Include(new CityValidator(40));
            }

            sealed class CityValidator : Validator<Address>
            {
                public CityValidator(int maxLength) => RuleFor(x => x.City).MaxLength(maxLength);
            }

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/subject");

                public string Handle(Address address) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "AddValidator<global::TestApp.Address, global::TestApp.AddressValidator>(services)");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("CityValidator");
    }

    [Fact]
    public async Task AddValidation_Keeps_The_Route_Handler_Builder()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            sealed record Order(string Number);

            sealed class OrderValidator : Validator<Order>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPost("/orders")
                        .AddValidation<OrderValidator>()
                        .Produces(201);

                public string Handle(Order order) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Call_Resolves_The_Ambiguity()
    {
        var run = await Run("Address address", "builder.MapPut(\"/subject\").AddValidation<StrictAddressValidator>()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Call_Resolves_Only_The_Type_It_Validates()
    {
        var run = await Run(
            "Address address, [AsParameters] Zone zone",
            "builder.MapPut(\"/subject\").AddValidation<StrictAddressValidator>()");

        GeneratorRunner.Reported(run)
            .ShouldBe([("FE0009", "Subject", Ambiguous("Zone", "StrictZoneValidator, ZoneValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task DisableValidation_Resolves_The_Ambiguity()
    {
        var run = await Run(
            "Address address, [AsParameters] Zone zone",
            "builder.MapPut(\"/subject\").DisableValidation()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_With_A_Non_Validator_Is_Reported()
    {
        var run = await Run("Note note", "builder.MapPut(\"/subject\").AddValidation<Clock>()");

        GeneratorRunner.Reported(run).ShouldBe([("FE0010", "AddValidation<Clock>", Unfit("Clock"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Through_A_Conditional_Access_Is_Reported_On_The_Name()
    {
        var run = await Run("Note note", "builder.MapPut(\"/subject\")?.AddValidation<Clock>()");

        GeneratorRunner.Reported(run).ShouldBe([("FE0010", "AddValidation<Clock>", Unfit("Clock"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Through_A_Parenthesized_Method_Group_Is_Reported_On_The_Whole_Call()
    {
        var run = await Run("Note note", "(builder.MapPut(\"/subject\").AddValidation<Clock>)()");

        GeneratorRunner.Reported(run)
            .ShouldBe([("FE0010", "(builder.MapPut(\"/subject\").AddValidation<Clock>)()", Unfit("Clock"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_With_A_Validator_For_Another_Type_Is_Reported()
    {
        var run = await Run("Note note", "builder.MapPut(\"/subject\").AddValidation<StrictAddressValidator>()");

        GeneratorRunner.Reported(run)
            .ShouldBe([("FE0010", "AddValidation<StrictAddressValidator>", Unfit("StrictAddressValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_With_An_Unknown_Type_Is_Left_To_The_Compiler()
    {
        var run = await Run("Note note", "builder.MapPut(\"/subject\").AddValidation<Missing>()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics
            .Select(diagnostic => diagnostic.Id)
            .ShouldBe(["CS0246"]);
    }

    [Fact]
    public async Task AddValidation_Without_The_Validation_Package_Is_Reported()
    {
        var run = await GeneratorRunner.RunWithoutValidationAsync(
            """
            using FluentEndpoints;

            namespace TestApp;

            sealed record Note(string Text);

            sealed class NoteValidator;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPut("/subject")
                        .AddValidation<NoteValidator>();

                public string Handle(Note note) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0010", "AddValidation<NoteValidator>", Unfit("NoteValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Choices_Outside_Map_Are_Not_Seen()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Builder;

            namespace TestApp;

            sealed record Address(string City);

            sealed class Clock;

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => Choose(builder.MapPut("/subject"));

                public string Handle(Address address) => "";

                private static void Choose(IEndpointConventionBuilder endpoint)
                    => endpoint
                        .AddValidation<StrictAddressValidator>()
                        .AddValidation<Clock>();
            }

            abstract class Mapping
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPut("/inherited")
                        .AddValidation<StrictAddressValidator>();
            }

            sealed class Inherited : Mapping, IEndpoint
            {
                public string Handle(Address address) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe(
        [
            ("FE0009", "Subject", Ambiguous("Address", "AddressValidator, StrictAddressValidator")),
            ("FE0009", "Inherited", Ambiguous("Address", "AddressValidator, StrictAddressValidator")),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("=> builder.MapPut(\"/subject\").AddValidation<StrictAddressValidator>();")]
    [InlineData("{ builder.MapPut(\"/subject\").AddValidation<StrictAddressValidator>(); }")]
    [InlineData("=> Configure(builder.MapPut(\"/subject\"), route => route.AddValidation<AddressValidator>());")]
    [InlineData("=> builder.MapPut(\"/subject\").DisableValidation();")]
    public async Task Choice_Is_Seen_In_Every_Map_Shape(string map)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System;
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Builder;

            namespace TestApp;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) {{map}}

                public string Handle(Address address) => "";

                private static void Configure(RouteHandlerBuilder route, Action<RouteHandlerBuilder> configure)
                    => configure(route);
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_With_A_Validator_Is_Reported()
    {
        var run = await RunGroup("sealed class PaymentValidator : Validator<Payment>;");

        GeneratorRunner.Reported(run)
            .ShouldBe([("FE0015", "request", Skipped("Payment", "PaymentRequest", "PaymentValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_With_Its_Own_Validator_Is_Not_Reported()
    {
        var run = await RunGroup(
            """
            sealed class PaymentValidator : Validator<Payment>;

            sealed class PaymentRequestValidator : Validator<PaymentRequest>;
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_Rule_Is_Settled_By_DisableValidation()
    {
        var run = await RunGroup(
            "sealed class PaymentValidator : Validator<Payment>;",
            map: "builder.MapPut(\"/payments\").DisableValidation()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_Without_A_Validator_Is_Not_Reported()
    {
        var run = await RunGroup("");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_Rule_Reports_Each_Member_With_Its_Validators_By_Name()
    {
        var run = await RunGroup(
            """
            sealed record Page(int? Number, int Size);

            sealed class StrictCountValidator : Validator<int>;

            sealed class CountValidator : Validator<int>;
            """,
            "[AsParameters] Page page");

        GeneratorRunner.Reported(run).ShouldBe(
            [
                ("FE0015", "page", Skipped("Number", "Page", "CountValidator, StrictCountValidator")),
                ("FE0015", "page", Skipped("Size", "Page", "CountValidator, StrictCountValidator")),
            ],
            ignoreOrder: true);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("[FromBody] List<Item?> Items", "List<Item?>")]
    [InlineData("[FromQuery] string?[] Items", "string?[]")]
    public async Task Group_Member_With_Nullable_Type_Arguments_Is_Reported(string member, string type)
    {
        var run = await RunGroup(
            $$"""
            sealed record Item(string Name);

            sealed record Basket({{member}});

            sealed class ItemsValidator : Validator<{{type}}>;
            """,
            "[AsParameters] Basket basket");

        GeneratorRunner.Reported(run).ShouldBe([("FE0015", "basket", Skipped("Items", "Basket", "ItemsValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_With_Only_A_Validator_For_Its_Nullable_Type_Is_Reported()
    {
        var run = await RunGroup(
            """
            sealed record Page(int? Number, int Size);

            sealed class NumberValidator : Validator<int?>;
            """,
            "[AsParameters] Page page");

        GeneratorRunner.Reported(run).ShouldBe([("FE0015", "page", Skipped("Number", "Page", "NumberValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Generic_Struct_Group_Member_With_A_Validator_Is_Reported()
    {
        var run = await RunGroup(
            """
            readonly record struct Box<T>(T Content);

            sealed class AmountValidator : Validator<int>;
            """,
            "[AsParameters] Box<int> box");

        GeneratorRunner.Reported(run).ShouldBe([("FE0015", "box", Skipped("Content", "Box<int>", "AmountValidator"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Bound_As_A_Body_Is_Not_Reported()
    {
        var run = await RunGroup(
            "sealed class PaymentValidator : Validator<Payment>;",
            "[FromBody, AsParameters] PaymentRequest request");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_That_Is_Not_Validated_Is_Not_Reported()
    {
        var run = await RunGroup(
            """
            sealed record Caller(int Id, ClaimsPrincipal User);

            sealed class UserValidator : Validator<ClaimsPrincipal>;
            """,
            "[AsParameters] Caller caller");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_With_An_Unregistrable_Validator_Gets_Only_The_Registration_Error()
    {
        var run = await RunGroup(
            """
            sealed class PaymentValidator : Validator<Payment>;

            sealed class PaymentRequestValidator : Validator<PaymentRequest>
            {
                public PaymentRequestValidator(int maxAmount) { }
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe(
        [
            (
                "FE0011",
                "Subject",
                "Validator 'PaymentRequestValidator' for 'PaymentRequest', which this endpoint takes, "
                    + "cannot be registered: dependency injection cannot supply its constructor parameter 'maxAmount'"
            ),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Group_Member_Rule_Is_Settled_By_A_Group_Validator_From_Another_Assembly()
    {
        var module = await GeneratorRunner.RunAsync(
            new RunSettings(AssemblyName: "Module"),
            """
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Mvc;

            namespace Module;

            public sealed record Payment(decimal Amount);

            public sealed record PaymentRequest(int Id, [FromBody] Payment Payment);

            public sealed class PaymentRequestValidator : Validator<PaymentRequest>;
            """);
        var app = await GeneratorRunner.RunAsync(
            new RunSettings(References: [module.Output.ToMetadataReference()]),
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            sealed class PaymentValidator : Validator<Module.Payment>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder.MapPut("/payments").AddValidation<Module.PaymentRequestValidator>();

                public string Handle([AsParameters] Module.PaymentRequest request) => "";
            }
            """);

        GeneratorRunner.Reported(app).ShouldBeEmpty();
        app.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Of_A_Validator_For_The_Nullable_Type_Fits()
    {
        var run = await RunNullable(
            "sealed class NullableZoneValidator : Validator<Zone?>;",
            "builder.MapPut(\"/zones\").AddValidation<NullableZoneValidator>()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Of_A_Validator_For_The_Nullable_Type_Settles_The_Value_Type()
    {
        var run = await RunNullable(
            """
            sealed class ZoneValidator : Validator<Zone>;

            sealed class StrictZoneValidator : Validator<Zone>;

            sealed class NullableZoneValidator : Validator<Zone?>;
            """,
            "builder.MapPut(\"/zones\").AddValidation<NullableZoneValidator>()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_Of_A_Validator_For_The_Value_Type_Settles_The_Nullable_Type()
    {
        var module = await GeneratorRunner.RunAsync(
            new RunSettings(AssemblyName: "Module"),
            """
            using FluentEndpoints.Validation;

            namespace Module;

            public readonly record struct Zone(int Id);

            public sealed class ZoneValidator : Validator<Zone>;
            """);

        var settled = await RunApp("builder.MapPut(\"/zones\").AddValidation<Module.ZoneValidator>()");
        var ambiguous = await RunApp("builder.MapPut(\"/zones\")");

        GeneratorRunner.Reported(settled).ShouldBeEmpty();
        GeneratorRunner.Reported(ambiguous).ShouldBe(
        [
            ("FE0009", "Subject", Ambiguous("Zone?", "NullableZoneValidator, StrictNullableZoneValidator")),
        ]);
        settled.CompilationDiagnostics.ShouldBeEmpty();
        ambiguous.CompilationDiagnostics.ShouldBeEmpty();

        Task<GeneratorRun> RunApp(string map)
            => GeneratorRunner.RunAsync(
                new RunSettings(References: [module.Output.ToMetadataReference()]),
                $$"""
                using FluentEndpoints;
                using FluentEndpoints.Validation;

                namespace TestApp;

                sealed class NullableZoneValidator : Validator<Module.Zone?>;

                sealed class StrictNullableZoneValidator : Validator<Module.Zone?>;

                sealed class Subject : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => {{map}};

                    public string Handle(Module.Zone? zone) => "";
                }
                """);
    }

    [Fact]
    public async Task Nullable_Validators_Are_Ambiguous_Only_Without_A_Value_Type_Validator()
    {
        const string nullableValidators = """
            sealed class NullableZoneValidator : Validator<Zone?>;

            sealed class StrictNullableZoneValidator : Validator<Zone?>;
            """;

        var ambiguous = await RunNullable(nullableValidators);
        var unambiguous = await RunNullable(
            $"""
            {nullableValidators}

            sealed class ZoneValidator : Validator<Zone>;
            """);

        GeneratorRunner.Reported(ambiguous).ShouldBe(
        [
            ("FE0009", "Subject", Ambiguous("Zone?", "NullableZoneValidator, StrictNullableZoneValidator")),
        ]);
        GeneratorRunner.Reported(unambiguous).ShouldBeEmpty();
        ambiguous.CompilationDiagnostics.ShouldBeEmpty();
        unambiguous.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unregistrable_Nullable_Validator_Is_Reported_Only_Without_A_Value_Type_Validator()
    {
        const string nullableValidator = """
            sealed class NullableZoneValidator : Validator<Zone?>
            {
                public NullableZoneValidator(int maxId) { }
            }
            """;

        var unregistrable = await RunNullable(nullableValidator);
        var unused = await RunNullable(
            $"""
            {nullableValidator}

            sealed class ZoneValidator : Validator<Zone>;
            """);

        GeneratorRunner.Reported(unregistrable).ShouldBe(
        [
            (
                "FE0011",
                "Subject",
                "Validator 'NullableZoneValidator' for 'Zone?', which this endpoint takes, cannot be registered: "
                    + "dependency injection cannot supply its constructor parameter 'maxId'"
            ),
        ]);
        GeneratorRunner.Reported(unused).ShouldBeEmpty();
        unregistrable.CompilationDiagnostics.ShouldBeEmpty();
        unused.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Value_Type_Fragment_Is_Not_Reported_When_A_Nullable_Validator_Runs()
    {
        var run = await RunNullable(
            """
            sealed class ZoneFragment : Validator<Zone>
            {
                public ZoneFragment(int maxId) { }
            }

            sealed class NullableZoneValidator : Validator<Zone?>;
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Private_Validator_For_An_Endpoint_Type_Is_Reported()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Address(string City);

            sealed record Note(string Text);

            sealed class SaveAddress : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/addresses");

                public string Handle(Address? address) => "";
            }

            sealed class Rules
            {
                private sealed class HiddenAddressValidator : Validator<Address>;

                private sealed class HiddenNoteValidator : Validator<Note>;
            }

            file sealed class LocalAddressValidator : Validator<Address>;
            """);

        GeneratorRunner.Reported(run).ShouldBe(
            [
                ("FE0011", "SaveAddress", Unregistrable("Rules.HiddenAddressValidator", Inaccessible)),
                ("FE0011", "SaveAddress", Unregistrable("LocalAddressValidator", Inaccessible)),
            ],
            ignoreOrder: true);
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("Validator");
    }

    [Fact]
    public async Task Inaccessible_Validator_Is_Not_Reported_When_The_Endpoint_Chooses_Another()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Address(string City);

            sealed class SaveAddress : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder.MapPost("/addresses").AddValidation<AddressValidator>();

                public string Handle(Address address) => "";
            }

            sealed class AddressValidator : Validator<Address>;

            sealed class Rules
            {
                private sealed class HiddenAddressValidator : Validator<Address>;
            }
            """);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("public CityValidator(int maxLength) { }", "maxLength")]
    [InlineData("public CityValidator(string city) { }", "city")]
    [InlineData("public CityValidator(IServiceProvider services, int? maxLength) { }", "maxLength")]
    [InlineData("public CityValidator(int maxLength) { }\npublic CityValidator(string city) { }", "maxLength")]
    public async Task Validator_With_An_Argument_For_An_Endpoint_Type_Is_Reported(string constructors, string parameter)
    {
        var run = await GeneratorRunner.RunCityValidator(constructors);

        GeneratorRunner.Reported(run).ShouldBe(
        [
            (
                "FE0011",
                "SaveAddress",
                Unregistrable(
                    "CityValidator",
                    $"dependency injection cannot supply its constructor parameter '{parameter}'")),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("CityValidator");
    }

    [Fact]
    public async Task Validator_Without_A_Public_Constructor_For_An_Endpoint_Type_Is_Reported()
    {
        var run = await GeneratorRunner.RunCityValidator("private CityValidator() { }");

        GeneratorRunner.Reported(run).ShouldBe(
            [("FE0011", "SaveAddress", Unregistrable("CityValidator", "it has no public constructor"))]);
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("CityValidator");
    }

    [Fact]
    public async Task Unregistrable_Validator_Is_Not_Reported_When_The_Endpoint_Disables_Validation()
    {
        var run = await GeneratorRunner.RunCityValidator(
            "public CityValidator(int maxLength) { }",
            "builder.MapPost(\"/addresses\").DisableValidation()");

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_With_An_Unregistrable_Validator_Is_Reported()
    {
        var run = await GeneratorRunner.RunCityValidator(
            "public CityValidator(int maxLength) { }",
            "builder.MapPost(\"/addresses\").AddValidation<CityValidator>()");

        GeneratorRunner.Reported(run).ShouldBe(
        [
            (
                "FE0011",
                "AddValidation<CityValidator>",
                Unregistrable(
                    "CityValidator",
                    "dependency injection cannot supply its constructor parameter 'maxLength'")),
        ]);
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task AddValidation_With_A_Validator_From_Another_Assembly_Is_Not_Reported()
    {
        var module = await GeneratorRunner.RunAsync(
            new RunSettings(AssemblyName: "Module"),
            """
            using FluentEndpoints.Validation;

            namespace Module;

            public sealed record Address(string City);

            public sealed class AddressValidator : Validator<Address>
            {
                public AddressValidator(int maxLength) => RuleFor(x => x.City).MaxLength(maxLength);
            }
            """);
        var app = await GeneratorRunner.RunAsync(
            new RunSettings(References: [module.Output.ToMetadataReference()]),
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed class CityValidator : Validator<Module.Address>
            {
                public CityValidator(int maxLength) => RuleFor(x => x.City).MaxLength(maxLength);
            }

            sealed class SaveAddress : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder.MapPost("/addresses").AddValidation<Module.AddressValidator>();

                public string Handle(Module.Address address) => "";
            }
            """);

        GeneratorRunner.Reported(app).ShouldBeEmpty();
        app.CompilationDiagnostics.ShouldBeEmpty();
    }

    private static string Ambiguous(string type, string validators)
        => $"'{type}' has several validators ({validators}); "
            + "choose one in Map with .AddValidation<TValidator>() or turn validation off with .DisableValidation()";

    private static string Unfit(string validator)
        => $"'{validator}' is not a validator for a parameter of 'Subject.Handle'";

    private const string Inaccessible = "it or a type it is nested in is private, protected or file-local";

    private static string Unregistrable(string validator, string reason)
        => $"Validator '{validator}' for 'Address', which this endpoint takes, cannot be registered: {reason}";

    private static string Skipped(string member, string group, string validators)
        => $"'{member}' of '{group}' has a validator ({validators}) that does not run: [AsParameters] members are "
            + $"validated only through a validator for '{group}'; add one that composes it with SetValidator, "
            + "name a group validator with .AddValidation<TValidator>(), "
            + "or turn validation off with .DisableValidation()";

    private static Task<GeneratorRun> RunGroup(
        string declarations,
        string parameter = "[AsParameters] PaymentRequest request",
        string map = "builder.MapPut(\"/payments\")")
        => GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Security.Claims;
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Builder;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp;

            sealed record Payment(decimal Amount);

            sealed record PaymentRequest(int Id, [FromBody] Payment Payment);

            {{declarations}}

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => {{map}};

                public string Handle({{parameter}}) => "";
            }
            """);

    private static Task<GeneratorRun> RunNullable(string declarations, string map = "builder.MapPut(\"/zones\")")
        => GeneratorRunner.RunAsync(
            $$"""
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            readonly record struct Zone(int Id);

            {{declarations}}

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => {{map}};

                public string Handle(Zone? zone) => "";
            }
            """);

    private static Task<GeneratorRun> Run(string parameters, string map)
        => GeneratorRunner.RunAsync(
            $$"""
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Builder;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            sealed record Address(string City);

            readonly record struct Zone(int Id);

            sealed record Note(string Text);

            sealed class Clock;

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;

            sealed class ZoneValidator : Validator<Zone>;

            sealed class StrictZoneValidator : Validator<Zone>;

            sealed class NoteValidator : Validator<Note>;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => {{map}};

                public string Handle({{parameters}}) => "";
            }
            """);
}
