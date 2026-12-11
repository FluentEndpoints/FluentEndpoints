using System.Text.RegularExpressions;
using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class ValidationGenerationTests
{
    [Fact]
    public async Task Validators_Are_Registered_With_AddFluentEndpoints()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Order(string Name);

            sealed class OrderValidator : Validator<Order>
            {
                public OrderValidator() => RuleFor(x => x.Name).NotEmpty();
            }

            sealed class PlaceOrder : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

                public string Handle(Order order) => order.Name;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "AddValidator<global::TestApp.Order, global::TestApp.OrderValidator>(services)");
    }

    [Fact]
    public async Task Validator_Errors_Reach_The_Response_With_Their_Codes()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Order(string Name);

            sealed class OrderValidator : Validator<Order>
            {
                public OrderValidator() => RuleFor(x => x.Name).NotEmpty();
            }

            sealed class PlaceOrder : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

                public string Handle(Order order) => order.Name;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.ValidationHintName]
            .ShouldContain("errors.Add(key(error.Path), error.Message, error.ErrorCode);");
    }

    [Fact]
    public async Task Ambiguous_Type_Registers_Only_The_Validator_Classes()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>;

            sealed class StrictAddressValidator : Validator<Address>;
            """);
        var registration = run.Sources[GeneratorRunner.RegistrationHintName];

        run.CompilationDiagnostics.ShouldBeEmpty();
        registration.ShouldNotContain("AddValidator<");
        Regex.Count(registration, "TryAddSingleton<").ShouldBe(2);
        registration.ShouldContain("TryAddSingleton<global::TestApp.AddressValidator>(services)");
        registration.ShouldContain("TryAddSingleton<global::TestApp.StrictAddressValidator>(services)");
    }

    [Fact]
    public async Task No_Validation_Code_Without_The_Validation_Package()
    {
        var run = await GeneratorRunner.RunWithoutValidationAsync(SupportedShapes.Sources);
        var generated = string.Concat(
            run.Sources
                .Where(source => source.Key != GeneratorRunner.RegistrationHintName)
                .Select(source => source.Value));

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.ValidatedKeys"));
        run.Sources.ShouldNotContainKey(GeneratorRunner.ValidationHintName);
        generated.ShouldNotContain("EndpointValidation");
        generated.ShouldNotContain("ErrorKeys.");
        generated.ShouldNotContain("ErrorKeyMap.");
        generated.ShouldNotContain("Validate(");
        generated.ShouldNotContain("FluentEndpoints.Validation");
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldNotContain("Validator");
    }

    [Theory]
    [InlineData("")]
    [InlineData("public CityValidator(IServiceProvider services, IFormatProvider? format) { }")]
    [InlineData("public CityValidator(int maxLength = 40, string city = \"Paris\") { }")]
    [InlineData("public CityValidator(int maxLength) { }\npublic CityValidator() : this(40) { }")]
    public async Task Validator_Dependency_Injection_Can_Construct_Is_Registered(string constructors)
    {
        var run = await GeneratorRunner.RunCityValidator(constructors);

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.RegistrationHintName].ShouldContain(
            "AddValidator<global::TestApp.Address, global::TestApp.CityValidator>(services)");
    }

    [Fact]
    public async Task Only_A_Registrable_Validator_Is_Bound_Automatically()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints.Validation;

            namespace TestApp;

            sealed record Address(string City);

            sealed class AddressValidator : Validator<Address>;

            sealed class CityValidator : Validator<Address>
            {
                public CityValidator(int maxLength) => RuleFor(x => x.City).MaxLength(maxLength);
            }
            """);
        var registration = run.Sources[GeneratorRunner.RegistrationHintName];

        run.CompilationDiagnostics.ShouldBeEmpty();
        registration.ShouldContain(
            "AddValidator<global::TestApp.Address, global::TestApp.AddressValidator>(services)");
        registration.ShouldNotContain("CityValidator");
    }

    [Fact]
    public async Task Validation_Call_Starts_With_Options_And_Lists_Parameters_One_Per_Line()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp;

            sealed record Labels(string[] Names);

            sealed class Listing : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/listing/{id}");

                public string Handle(int id, int[] ids) => "";
            }

            sealed class Posting : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/posting");

                public string Handle([FromBody] string text) => "";
            }

            sealed class Counting : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/counting");

                public string Handle([FromBody] int count) => "";
            }

            sealed class Maybe : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/maybe");

                public string Handle([FromBody] int? count) => "";
            }

            sealed class Labeling : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/labeling");

                public string Handle([AsParameters] Labels labels) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Posting").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "            Assembly_TestApp.EndpointValidation.Parameter<string>(\n"
                + "                path => ErrorKeyMap.Translate(path, bodyTypeInfo0.Options.PropertyNamingPolicy)));")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Counting").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "            Assembly_TestApp.EndpointValidation.ValueParameter<int>(\n"
                + "                path => ErrorKeyMap.Translate(path, bodyTypeInfo0.Options.PropertyNamingPolicy)));")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Maybe").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "            Assembly_TestApp.EndpointValidation.NullableParameter<int>(\n"
                + "                path => ErrorKeyMap.Translate(path, bodyTypeInfo0.Options.PropertyNamingPolicy)));")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Labeling").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "                Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Labels>());")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Listing").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "                Assembly_TestApp.EndpointValidation.ValueParameter<int>(\"id\"),\n"
                + "                Assembly_TestApp.EndpointValidation.Parameter<int[]>(\"ids\"));")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Labeling").ShouldContain(
            ("var bodyValidation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "            Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Labels>(\n"
                + "                path => ErrorKeyMap.Under(path, \"Names\") is { } rest\n"
                + "                    ? ErrorKeyMap.Translate(rest, bodyTypeInfo0_0.Options.PropertyNamingPolicy)\n"
                + "                    : path));").ReplaceLineEndings(),
            Case.Sensitive);
    }

    [Fact]
    public async Task Validation_Is_Written_Once_Per_Binding_Variant()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            sealed record Labels(string[] Names);

            sealed class Listing : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/listing/{id}");

                public string Handle(int id, int[] ids) => "";
            }

            sealed class Labeling : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/labeling");

                public string Handle([AsParameters] Labels labels) => "";
            }

            sealed class Ping : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

                public string Handle() => "";
            }
            """);
        var listing = GeneratorRunner.Handler(run, "Listing");
        var labeling = GeneratorRunner.Handler(run, "Labeling");
        var ping = GeneratorRunner.Handler(run, "Ping");

        run.CompilationDiagnostics.ShouldBeEmpty();
        Regex.Count(listing, @"EndpointValidation\.Create\(").ShouldBe(2);
        Regex.Count(listing, @"var validation = Assembly_TestApp\.EndpointValidation\.Create\(").ShouldBe(1);
        Regex.Count(listing, @"var bodyValidation = Assembly_TestApp\.EndpointValidation\.Create\(").ShouldBe(1);
        Regex.Count(listing, @"!await validation\.ValidateAsync\(httpContext, p0, p1\)").ShouldBe(1);
        Regex.Count(listing, @"!await bodyValidation\.ValidateAsync\(httpContext, p0, p1\)").ShouldBe(1);
        listing
            .Split("Task InvokeBody(")[0]
            .ShouldMatch(
                @"(?s)if \(options\.DisableInferBodyFromParameters\)\s*\{\s*var validation = "
                + @".*!await validation\.ValidateAsync\(.*if \(pipeline is null\).*await pipeline\.InvokeAsync\(");
        listing
            .Split("Task InvokeBody(")[1]
            .ShouldMatch(
                @"(?s)!await bodyValidation\.ValidateAsync\(.*if \(pipeline is null\).*await pipeline\.InvokeAsync\(");
        labeling.ShouldContain("Task InvokeBody(");
        Regex.Count(labeling, @"!await validation\.ValidateAsync\(httpContext, p0\)").ShouldBe(1);
        Regex.Count(labeling, @"!await bodyValidation\.ValidateAsync\(httpContext, p0\)").ShouldBe(1);
        labeling
            .Split("var bodyValidation = ")[0]
            .ShouldContain("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Labels>())");
        labeling
            .Split("var bodyValidation = ")[1]
            .ShouldContain(
                ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Labels>(\n"
                    + "                path => ErrorKeyMap.Under(path, \"Names\") is { } rest\n"
                    + "                    ? ErrorKeyMap.Translate("
                    + "rest, bodyTypeInfo0_0.Options.PropertyNamingPolicy)\n"
                    + "                    : path)").ReplaceLineEndings());
        ping.ShouldMatch(@"\sAssembly_TestApp\.EndpointValidation\.EnsureChoicesUsed\(options\);");
        ping.ShouldNotContain("EndpointValidation.Create(");
        ping.ShouldNotContain("ValidateAsync(");
    }

    [Fact]
    public async Task Error_Keys_Follow_Json_And_Request_Names()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp;

            sealed record Order(
                [property: JsonPropertyName("ref")] string Reference,
                List<Line> Lines,
                [property: JsonPropertyName("up")] Order? Parent);

            sealed record Line(decimal Price, string[] Tags);

            sealed record Page(int Number, [FromQuery(Name = "size")] int Size);

            sealed class PlaceOrder : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

                public string Handle(Order order, [AsParameters] Page page) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    private static ErrorKeyMap? _Json_TestApp_Order;

                    public static ErrorKeyMap Json_TestApp_Order => _Json_TestApp_Order ??= new(
                    [
                        new("Reference", "ref"),
                        new("Parent", "up", static () => Json_TestApp_Order),
                    ]);
                }
            """.ReplaceLineEndings());
        keys.ShouldNotContain("TestApp_Line");
        keys.ShouldNotContain("TestApp_Page");
        GeneratorRunner.Handler(run, "PlaceOrder").ShouldContain(
            ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Order>(\n"
                + "                path => ErrorKeyMap.Translate("
                + "path, bodyTypeInfo0.Options.PropertyNamingPolicy, Assembly_TestApp.ErrorKeys.Json_TestApp_Order)),")
                .ReplaceLineEndings());
        GeneratorRunner.Handler(run, "PlaceOrder").ShouldContain(
            "Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Page>("
            + "static path => ErrorKeyMap.Rename(path, [new(\"Size\", \"size\")]))");
    }

    [Fact]
    public async Task A_Body_And_An_Inferred_Body_Parameter_Each_Get_Their_Key_Map()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using System.Diagnostics.CodeAnalysis;
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp;

            sealed record Note([property: JsonPropertyName("t")] string Text);

            sealed class Tag : IParsable<Tag>
            {
                [JsonPropertyName("l")]
                public string Label { get; set; } = "";

                public static Tag Parse(string s, IFormatProvider? provider) => new();

                public static bool TryParse(
                    [NotNullWhen(true)] string? s,
                    IFormatProvider? provider,
                    [MaybeNullWhen(false)] out Tag result)
                {
                    result = new();
                    return true;
                }
            }

            sealed class Search : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/search");

                public string Handle([FromBody] Note note, Tag[] tags) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain("new(\"Text\", \"t\"),");
        keys.ShouldContain("new(\"Label\", \"l\"),");
    }

    [Fact]
    public async Task A_Body_Without_Json_Renames_Gets_No_Key_Map()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using FluentEndpoints;

            namespace TestApp;

            sealed record Order(string Reference, List<Line> Lines, Order? Parent);

            sealed record Line(decimal Price);

            sealed class PlaceOrder : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

                public string Handle(Order order) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.ValidationHintName].ShouldNotContain("ErrorKeys");
        GeneratorRunner.Handler(run, "PlaceOrder").ShouldContain(
            ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Order>(\n"
                + "                path => ErrorKeyMap.Translate(path, bodyTypeInfo0.Options.PropertyNamingPolicy)));")
                .ReplaceLineEndings(),
            Case.Sensitive);
    }

    [Fact]
    public async Task Group_Keys_Rename_Members_And_Translate_Paths_Below_The_Body_Member()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp;

            sealed record Item([property: JsonPropertyName("n")] string Name);

            sealed record Plain(int Page);

            sealed record Renamed(
                int Number,
                [FromQuery(Name = "size")] int Size,
                [FromHeader(Name = "X-Tag")] string Tag);

            sealed record Update(int Id, [FromBody] Item Item);

            sealed record Amend([FromQuery(Name = "id")] int Id, [FromBody] Item Item);

            sealed record Label([FromQuery(Name = "id")] int Id, [FromBody] string[] Names);

            sealed class Groups : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/groups");

                public string Handle([AsParameters] Plain plain, [AsParameters] Renamed renamed) => "";
            }

            sealed class Updating : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/updating");

                public string Handle([AsParameters] Update update) => "";
            }

            sealed class Amending : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/amending");

                public string Handle([AsParameters] Amend amend) => "";
            }

            sealed class Labeling : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/labeling");

                public string Handle([AsParameters] Label label) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName];

        GeneratorRunner.Reported(run).ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Groups").ShouldContain(
            ("var validation = Assembly_TestApp.EndpointValidation.Create(options,\n"
                + "            Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Plain>(),\n"
                + "            Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Renamed>("
                + "static path => ErrorKeyMap.Rename(path, [new(\"Size\", \"size\"), new(\"Tag\", \"X-Tag\")])));")
                .ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Updating").ShouldContain(
            ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Update>(\n"
                + "                path => ErrorKeyMap.Under(path, \"Item\") is { } rest\n"
                + "                    ? ErrorKeyMap.Translate("
                + "rest, bodyTypeInfo0_1.Options.PropertyNamingPolicy, Assembly_TestApp.ErrorKeys.Json_TestApp_Item)\n"
                + "                    : path));").ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Amending").ShouldContain(
            ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Amend>(\n"
                + "                path => ErrorKeyMap.Under(path, \"Item\") is { } rest\n"
                + "                    ? ErrorKeyMap.Translate("
                + "rest, bodyTypeInfo0_1.Options.PropertyNamingPolicy, Assembly_TestApp.ErrorKeys.Json_TestApp_Item)\n"
                + "                    : ErrorKeyMap.Rename(path, [new(\"Id\", \"id\")])));").ReplaceLineEndings(),
            Case.Sensitive);
        GeneratorRunner.Handler(run, "Labeling").ShouldContain(
            ("Assembly_TestApp.EndpointValidation.Parameter<global::TestApp.Label>(\n"
                + "                path => ErrorKeyMap.Under(path, \"Names\") is { } rest\n"
                + "                    ? ErrorKeyMap.Translate(rest, bodyTypeInfo0_1.Options.PropertyNamingPolicy)\n"
                + "                    : ErrorKeyMap.Rename(path, [new(\"Id\", \"id\")])));").ReplaceLineEndings(),
            Case.Sensitive);
        keys.ShouldContain("public static ErrorKeyMap Json_TestApp_Item ");
        keys.ShouldNotContain("Group_");
        keys.ShouldNotContain("TestApp_Update");
        keys.ShouldNotContain("TestApp_Amend");
    }

    [Theory]
    [InlineData("Circle", "Tile", "r")]
    [InlineData("Tile", "Circle", "q")]
    public async Task Key_Map_Includes_Json_Derived_Types(string first, string last, string radius)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            [JsonPolymorphic]
            [JsonDerivedType(typeof({{first}}), "{{first}}")]
            [JsonDerivedType(typeof(Group), "group")]
            [JsonDerivedType(typeof({{last}}), "{{last}}")]
            abstract record Shape([property: JsonPropertyName("n")] string Name);

            sealed record Circle([property: JsonPropertyName("r")] double Radius, Stroke Stroke) : Shape("circle");

            sealed record Group(List<Shape> Shapes) : Shape("group")
            {
                [JsonPropertyName("x")]
                public new string Name { get; init; } = "";
            }

            sealed record Stroke(int Width);

            sealed record Tile([property: JsonPropertyName("q")] double Radius) : Shape("tile");

            sealed class DrawShape : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/shapes");

                public string Handle(Shape shape) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            $$"""
                    private static ErrorKeyMap? _Json_TestApp_Shape;

                    public static ErrorKeyMap Json_TestApp_Shape => _Json_TestApp_Shape ??= new(
                    [
                        new("Name", "n"),
                        new("Radius", "{{radius}}"),
                        new("Shapes", static () => Json_TestApp_Shape),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("Stroke");
    }

    [Fact]
    public async Task Key_Maps_Include_Fields_And_Json_Included_Members()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp;

            sealed class Voucher
            {
                public string Code = "";

                [JsonPropertyName("n")]
                public int Number = 0;

                [JsonInclude, JsonPropertyName("memo")]
                internal string Note { get; set; } = "";

                [JsonPropertyName("h")]
                internal string Hidden { get; set; } = "";

                [JsonPropertyName("m")]
                public const int Max = 5;

                [JsonPropertyName("c")]
                public static int Count = 0;
            }

            sealed class RedeemVoucher : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/vouchers");

                public string Handle(Voucher voucher) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    private static ErrorKeyMap? _Json_TestApp_Voucher;

                    public static ErrorKeyMap Json_TestApp_Voucher => _Json_TestApp_Voucher ??= new(
                    [
                        new("Number", "n"),
                        new("Note", "memo"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Code\"");
        keys.ShouldNotContain("\"Hidden\"");
        keys.ShouldNotContain("\"Max\"");
        keys.ShouldNotContain("\"Count\"");
    }

    [Theory]
    [InlineData("Box<Note?>", "Box<Note>")]
    [InlineData("Box<Note>", "Box<Note?>")]
    [InlineData("Box<(string Name, int Count)>", "Box<(string Label, int Total)>")]
    [InlineData("Box<Note>[]", "List<Box<Note>?>")]
    [InlineData("Box<dynamic>", "Box<object>")]
    public async Task Endpoints_Sharing_A_Body_Type_Share_Its_Key_Maps(string first, string second)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed record Note([property: JsonPropertyName("t")] string Text);

            sealed record Box<T>([property: JsonPropertyName("c")] T Content);

            sealed class First : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/first");

                public string Handle({{first}} body) => "";
            }

            sealed class Second : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/second");

                public string Handle({{second}} body) => "";
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Node<Node<T>>?")]
    [InlineData("Node<List<T>>?")]
    [InlineData("Box<List<T>>?")]
    [InlineData("Box<T[]>?")]
    [InlineData("List<Box<Node<T>>>?")]
    [InlineData("Box<(T, int)>?")]
    public async Task A_Member_Whose_Type_Argument_Wraps_A_Type_Parameter_Is_Unmapped(string next)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Node<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public {{next}} Next { get; set; }
            }

            sealed class Box<T>
            {
                [JsonPropertyName("c")]
                public T Content { get; set; } = default!;
            }

            sealed class SaveNode : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nodes");

                public string Handle(Node<int> node) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Next\"");
    }

    [Theory]
    [InlineData("Node<delegate*<T, void>[]>?")]
    [InlineData("Node<T*[]>?")]
    [InlineData("Node<T*>?")]
    public async Task A_Member_Whose_Type_Argument_Points_To_A_Type_Parameter_Is_Unmapped(string next)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            unsafe sealed class Node<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public {{next}} Next { get; set; }
            }

            sealed class SaveNode : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nodes");

                public string Handle(Node<int> node) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        keys.ShouldContain(
            """
                    public static ErrorKeyMap Json_TestApp_Node_60_int_62_ => _Json_TestApp_Node_60_int_62_ ??= new(
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Next\"");
    }

    [Theory]
    [InlineData("Node<T>?", "Node_60_int_62_")]
    [InlineData("Box<T>?", "Box_60_int_62_")]
    [InlineData("List<Box<T>>?", "Box_60_int_62_")]
    [InlineData("Box<T>[]?", "Box_60_int_62_")]
    [InlineData("Box<List<int>>?", "Box_60_System_Collections_Generic_List_60_int_62__62_")]
    [InlineData("Box<dynamic>?", "Box_60_dynamic_62_")]
    public async Task A_Member_That_Passes_Its_Type_Parameters_On_Unchanged_Or_Names_None_Is_Mapped(
        string next,
        string map)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Node<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public {{next}} Next { get; set; }
            }

            sealed class Box<T>
            {
                [JsonPropertyName("c")]
                public T Content { get; set; } = default!;
            }

            sealed class SaveNode : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nodes");

                public string Handle(Node<int> node) => "";
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.ValidationHintName]
            .ShouldContain($"new(\"Next\", static () => Json_TestApp_{map}),");
    }

    [Theory]
    [InlineData("Box<T?>?")]
    [InlineData("Node<T?>?")]
    public async Task A_Member_Whose_Type_Argument_Is_A_Nullable_Type_Parameter_Is_Unmapped(string next)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Node<T> where T : struct
            {
                [JsonPropertyName("v")]
                public T Value { get; set; }

                public {{next}} Next { get; set; }
            }

            sealed class Box<T>
            {
                [JsonPropertyName("c")]
                public T Content { get; set; } = default!;
            }

            sealed class SaveNode : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nodes");

                public string Handle(Node<int> node) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        keys.ShouldContain(
            """
                    public static ErrorKeyMap Json_TestApp_Node_60_int_62_ => _Json_TestApp_Node_60_int_62_ ??= new(
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Next\"");
    }

    [Fact]
    public async Task A_Nullable_Type_Parameter_Passed_Around_Through_Other_Generic_Types_Is_Unmapped()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class A<T> where T : struct
            {
                [JsonPropertyName("v")]
                public T Value { get; set; }

                public B<T?>? Forth { get; set; }
            }

            sealed class B<U>
            {
                public C<U>? Next { get; set; }
            }

            sealed class C<V> where V : struct
            {
                public A<V>? Back { get; set; }
            }

            sealed class SaveA : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/a");

                public string Handle(A<int> a) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        keys.ShouldContain(
            """
                    public static ErrorKeyMap Json_TestApp_A_60_int_62_ => _Json_TestApp_A_60_int_62_ ??= new(
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Forth\"");
    }

    [Theory]
    [InlineData("Wrapper")]
    [InlineData("Wrapper", "Node<int>")]
    [InlineData("Node<int>", "Wrapper")]
    public async Task A_Key_Map_Is_The_Same_Whatever_Else_Reaches_Its_Type(params string[] bodies)
    {
        var run = await GeneratorRunner.RunAsync(
        [
            """
            using System.Text.Json.Serialization;

            namespace TestApp;

            sealed class Node<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public Node<Node<T>>? Next { get; set; }
            }

            sealed class Wrapper
            {
                public Node<int> A { get; set; } = new();

                public Node<Node<int>>? B { get; set; }
            }
            """,
            .. bodies.Select((body, index) =>
                $$"""
                using FluentEndpoints;

                namespace TestApp;

                sealed class Save{{index}} : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPost("/{{index}}");

                    public string Handle({{body}} body) => "";
                }
                """),
        ]);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    public static ErrorKeyMap Json_TestApp_Node_60_int_62_ => _Json_TestApp_Node_60_int_62_ ??= new(
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldContain("new(\"Value\", \"v\", static () => Json_TestApp_Node_60_int_62_),");
        keys.ShouldContain("new(\"A\", static () => Json_TestApp_Node_60_int_62_),");
        keys.ShouldContain("new(\"B\", static () => Json_TestApp_Node_60_TestApp_Node_60_int_62__62_),");
        keys.ShouldNotContain("\"Next\"");
    }

    [Theory]
    [InlineData("A<int>")]
    [InlineData("B<int>")]
    [InlineData("A<int>", "B<int>")]
    [InlineData("B<int>", "A<int>")]
    public async Task A_Member_That_Expands_Through_Another_Generic_Type_Is_Unmapped_From_Every_Body(
        params string[] bodies)
    {
        var run = await GeneratorRunner.RunAsync(
        [
            """
            using System.Text.Json.Serialization;

            namespace TestApp;

            sealed class A<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public B<T>? Forth { get; set; }
            }

            sealed class B<T>
            {
                [JsonPropertyName("w")]
                public T Value { get; set; } = default!;

                public A<A<T>>? Back { get; set; }
            }
            """,
            .. bodies.Select((body, index) =>
                $$"""
                using FluentEndpoints;

                namespace TestApp;

                sealed class Save{{index}} : IEndpoint
                {
                    public static void Map(IEndpointBuilder builder) => builder.MapPost("/{{index}}");

                    public string Handle({{body}} body) => "";
                }
                """),
        ]);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    public static ErrorKeyMap Json_TestApp_B_60_int_62_ => _Json_TestApp_B_60_int_62_ ??= new(
                    [
                        new("Value", "w"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Back\"");
        keys.ShouldNotContain("Json_TestApp_A_60_TestApp_A_60_int_62__62_");
    }

    [Fact]
    public async Task An_Inherited_Member_That_Expands_The_Inheriting_Type_Is_Unmapped()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            abstract class Linked<TSelf>
            {
                public Link<TSelf>? Next { get; set; }
            }

            sealed class Link<T> : Linked<Link<T>>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;
            }

            sealed class SaveLink : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/links");

                public string Handle(Link<int> link) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Next\"");
    }

    [Theory]
    [InlineData("Tree<List<T>>")]
    [InlineData("Tree<List<T>>[]")]
    public async Task A_Collection_Whose_Element_Type_Wraps_Its_Type_Parameter_Gets_No_Map(string element)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections;
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Tree<T> : IEnumerable<{{element}}>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;

                public IEnumerator<{{element}}> GetEnumerator() => throw new System.NotSupportedException();

                IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            }

            sealed class SaveTree : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/trees");

                public string Handle(Tree<int> tree) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources[GeneratorRunner.ValidationHintName].ShouldNotContain("ErrorKeys");
    }

    [Theory]
    [InlineData("Deep<Bag<Deep<T>>>")]
    [InlineData("Deep<Bag<Deep<T>>>[]")]
    public async Task A_Member_Whose_Collection_Element_Type_Wraps_A_Type_Parameter_Is_Unmapped(string element)
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Bag<T> : List<{{element}}>;

            sealed class Deep<T>
            {
                [JsonPropertyName("v")]
                public T Value { get; set; } = default!;
            }

            sealed class SaveDeep : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/deeps");

                public string Handle(Deep<Bag<int>> deep) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            ("public static ErrorKeyMap Json_TestApp_Deep_60_TestApp_Bag_60_int_62__62_ => "
                + "_Json_TestApp_Deep_60_TestApp_Bag_60_int_62__62_ ??= new(\n"
                + "        [\n"
                + "            new(\"Value\", \"v\"),\n"
                + "        ]);")
                .ReplaceLineEndings());
        keys.ShouldNotContain("Bag_60_TestApp_Deep");
    }

    [Fact]
    public async Task Only_A_Collection_Whose_Element_Type_Wraps_Its_Type_Parameter_Is_Unmapped()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed record Line([property: JsonPropertyName("p")] decimal Price);

            sealed class Box<T>
            {
                public T Content { get; set; } = default!;
            }

            sealed class Paged<T> : List<Box<T>>;

            sealed class Grid<T> : List<List<T>>;

            sealed class Batch<T> : List<Box<List<T>>>;

            sealed class Sheet
            {
                public Paged<Line> Paged { get; set; } = [];

                public Grid<Line> Grid { get; set; } = [];

                public Batch<Line> Batch { get; set; } = [];
            }

            sealed class SaveSheet : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/sheets");

                public string Handle(Sheet sheet) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName];

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain("new(\"Paged\", static () => Json_TestApp_Box_60_TestApp_Line_62_),");
        keys.ShouldContain("new(\"Grid\", static () => Json_TestApp_Line),");
        keys.ShouldNotContain("\"Batch\"");
    }

    [Fact]
    public async Task A_Nested_Type_That_Expands_Its_Containing_Type_Leaves_The_Expanding_Member_Unmapped()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed class Outer<T>
            {
                public sealed class Inner
                {
                    [JsonPropertyName("v")]
                    public T Value { get; set; } = default!;

                    public Outer<Outer<T>>.Inner? Next { get; set; }
                }
            }

            sealed class SaveInner : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/inners");

                public string Handle(Outer<int>.Inner inner) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain(
            """
                    [
                        new("Value", "v"),
                    ]);
            """.ReplaceLineEndings());
        keys.ShouldNotContain("\"Next\"");
    }

    [Fact]
    public async Task A_Generic_Type_Naming_A_Closed_Deeper_Construction_Of_Itself_Maps_It()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed record Problem([property: JsonPropertyName("c")] string Code);

            sealed class Response<T>
            {
                public T Data { get; set; } = default!;

                public Response<List<Problem>>? Errors { get; set; }
            }

            sealed class SaveResponse : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/responses");

                public string Handle(Response<Problem> response) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain("new(\"Errors\", static () => ");
    }

    [Fact]
    public async Task A_Deeper_Construction_Reached_Through_Another_Generic_Type_Is_Mapped()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Text.Json.Serialization;
            using FluentEndpoints;

            namespace TestApp;

            sealed record Order([property: JsonPropertyName("c")] string Code);

            sealed class Box<T>
            {
                public T Value { get; set; } = default!;
            }

            sealed class Customer
            {
                public Box<Envelope<List<Order>>>? Orders { get; set; }
            }

            sealed class Envelope<T>
            {
                public T Data { get; set; } = default!;
            }

            sealed class SaveEnvelope : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/envelopes");

                public string Handle(Envelope<Customer> envelope) => "";
            }
            """);
        var keys = run.Sources[GeneratorRunner.ValidationHintName].ReplaceLineEndings();

        run.CompilationDiagnostics.ShouldBeEmpty();
        keys.ShouldContain("new(\"Value\", static () => ");
    }

    [Fact]
    public async Task Nullable_Value_Parameter_Uses_The_Nullable_Factory()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            readonly record struct Zone(int Id);

            sealed class NullableZoneValidator : Validator<Zone?>;

            sealed class SaveZone : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPut("/zones");

                public string Handle(Zone? zone) => "";
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "SaveZone")
            .ShouldContain("Assembly_TestApp.EndpointValidation.NullableParameter<global::TestApp.Zone>(");
    }
}
