using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class ParameterRuleTests
{
    [Theory]
    [InlineData("", "[FromServices] IClock clock", "clock", "clock")]
    [InlineData("sealed class Clock;", "[FromServices] Clock clock", "clock", "clock")]
    [InlineData("", "[FromServices] IClock? clock = null", "clock", "clock")]
    [InlineData(
        "sealed record Query(int Page, [FromServices] IClock Clock);",
        "[AsParameters] Query query",
        "query",
        "query.Clock")]
    [InlineData(
        "sealed class Query { [FromServices] public IClock Clock { get; set; } = null!; }",
        "[AsParameters] Query query",
        "query",
        "query.Clock")]
    public Task FromServices_Is_Reported(string types, string parameters, string located, string name)
        => AssertReported(types, parameters, "FE0004", located, Service(name));

    [Theory]
    [InlineData("", "[FromKeyedServices(\"main\")] IClock clock", "clock", "clock")]
    [InlineData(
        "sealed record Query([FromKeyedServices(\"main\")] IClock Clock);",
        "[AsParameters] Query query",
        "query",
        "query.Clock")]
    public Task FromKeyedServices_Is_Reported(string types, string parameters, string located, string name)
        => AssertReported(types, parameters, "FE0004", located, Service(name));

    [Theory]
    [InlineData("", "[FromForm] string name", "name", "name")]
    [InlineData("", "[FromForm(Name = \"n\")] string name", "name", "name")]
    [InlineData("", "[FromForm] Item item", "item", "item")]
    [InlineData("", "[FromForm] int[] ids", "ids", "ids")]
    [InlineData("", "[FromForm] Stream stream", "stream", "stream")]
    [InlineData("", "[FromForm] IFormFile[] files", "files", "files")]
    [InlineData("sealed record Query([FromForm] string Name);", "[AsParameters] Query query", "query", "query.Name")]
    public Task FromForm_Value_Is_Reported(string types, string parameters, string located, string name)
        => AssertReported(types, parameters, "FE0005", located, Form(name));

    [Theory]
    [InlineData("", "IFormCollection form", "form", "form")]
    [InlineData("", "IFormFile file, IFormFileCollection files, IFormCollection form", "form", "form")]
    [InlineData("", "[FromForm] IFormCollection form", "form", "form")]
    [InlineData("", "[FromForm(Name = \"f\")] IFormCollection form", "form", "form")]
    [InlineData("", "[FromBody] IFormCollection form", "form", "form")]
    [InlineData("sealed record Query(IFormCollection Form);", "[AsParameters] Query query", "query", "query.Form")]
    public Task FormCollection_Is_Reported(string types, string parameters, string located, string name)
        => AssertReported(types, parameters, "FE0005", located, Form(name));

    [Theory]
    [InlineData("", "Item first, Item second", "second", "first", "second")]
    [InlineData("", "[FromBody] Item first, [FromBody] Item second", "second", "first", "second")]
    [InlineData("", "[FromBody] Item first, Item second", "second", "first", "second")]
    [InlineData("", "Item first, [FromBody] Item second", "second", "first", "second")]
    [InlineData("", "Item? first, Item? second", "second", "first", "second")]
    [InlineData("", "[FromBody] int count, [FromBody] string text", "text", "count", "text")]
    [InlineData(
        "sealed record Update([FromBody] Item First, [FromBody] Item Second);",
        "[AsParameters] Update update",
        "update",
        "update.First",
        "update.Second")]
    [InlineData(
        "sealed record Payload([FromBody] Item Body);",
        "Item item, [AsParameters] Payload payload",
        "payload",
        "item",
        "payload.Body")]
    [InlineData(
        "sealed record Payload([FromBody] Item Body);",
        "[AsParameters] Payload payload, Item item",
        "item",
        "payload.Body",
        "item")]
    public Task Two_Bodies_Are_Reported(string types, string parameters, string located, string first, string second)
        => AssertReported(types, parameters, "FE0006", located, Bodies(first, second));

    [Fact]
    public async Task Member_In_Another_File_Is_Reported_On_The_Group_Parameter()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/subject");

                public string Handle([AsParameters] Query query) => "";
            }
            """,
            """
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.Endpoints;

            interface IClock;

            sealed record Query([FromServices] IClock Clock);
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0004", "query", Service("query.Clock"))]);
        NotGenerated(run);
    }

    [Fact]
    public async Task Each_Body_After_The_First_Is_Reported()
    {
        var run = await Run(string.Empty, "Item a, Item b, [FromBody] Item c");

        GeneratorRunner.Reported(run).ShouldBe(
        [
            ("FE0006", "b", Bodies("a", "b")),
            ("FE0006", "c", Bodies("a", "c")),
        ]);
    }

    [Theory]
    [InlineData("", "IFormFile file, Item item", "item", "file", "item")]
    [InlineData("", "Item item, IFormFile file", "file", "item", "file")]
    [InlineData("", "[FromBody] Item item, IFormFileCollection files", "files", "item", "files")]
    [InlineData("", "[FromBody] Item item, [FromForm] IFormFile file", "file", "item", "file")]
    [InlineData("", "IFormFile first, IFormFile second, Item item", "item", "first", "item")]
    [InlineData(
        "sealed record Payload([FromBody] Item Body);",
        "[AsParameters] Payload payload, IFormFile file",
        "file",
        "payload.Body",
        "file")]
    [InlineData(
        "sealed record Upload(IFormFile Document);",
        "Item item, [AsParameters] Upload upload",
        "upload",
        "item",
        "upload.Document")]
    public Task Body_And_File_Are_Reported(string types, string parameters, string located, string first, string second)
        => AssertReported(types, parameters, "FE0006", located, Bodies(first, second));

    [Fact]
    public async Task Each_File_After_A_Body_Is_Reported()
    {
        var run = await Run(string.Empty, "Item item, IFormFile first, IFormFile second");

        GeneratorRunner.Reported(run).ShouldBe(
        [
            ("FE0006", "first", Bodies("item", "first")),
            ("FE0006", "second", Bodies("item", "second")),
        ]);
    }

    [Theory]
    [InlineData("", "IClock clock", "clock", "clock", "IClock")]
    [InlineData("", "IClock? clock = null", "clock", "clock", "IClock?")]
    [InlineData("", "ILogger<Subject> logger", "logger", "logger", "ILogger<Subject>")]
    [InlineData("abstract class Clock;", "Clock clock", "clock", "clock", "Clock")]
    [InlineData("", "Func<int> factory", "factory", "factory", "Func<int>")]
    [InlineData("", "Action callback", "callback", "callback", "Action")]
    [InlineData("delegate void Callback();", "Callback callback", "callback", "callback", "Callback")]
    [InlineData(
        "sealed record Query(IClock Clock);",
        "[AsParameters] Query query",
        "query",
        "query.Clock",
        "IClock")]
    public Task Interface_Body_Is_Reported(string types, string parameters, string located, string name, string type)
        => AssertReported(types, parameters, "FE0007", located, Abstract(name, type));

    [Fact]
    public async Task Interface_Next_To_A_Body_Is_Not_Counted_As_A_Second_Body()
    {
        var run = await Run(string.Empty, "Item item, IClock clock");

        GeneratorRunner.Reported(run).ShouldBe([("FE0007", "clock", Abstract("clock", "IClock"))]);
    }

    [Fact]
    public async Task Unsupported_Parameter_Is_Reported()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;

            namespace TestApp.Endpoints;

            sealed class Count : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/count");

                public string Handle(ref int count) => "";
            }
            """);

        var diagnostic = run.AnalyzerDiagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE0008");
        diagnostic.Location.SourceTree!
            .GetText(TestContext.Current.CancellationToken)
            .ToString(diagnostic.Location.SourceSpan)
            .ShouldBe("count");
        diagnostic.GetMessage().ShouldBe(
            "Parameter 'count' of 'Count.Handle' is not supported: ref, in and out parameters cannot be bound");
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Count").ShouldBeTrue();
    }

    [Theory]
    [InlineData("in int count")]
    [InlineData("ref readonly int count")]
    public Task Read_Only_Reference_Parameters_Are_Reported(string parameters)
        => AssertParameterIsReported(string.Empty, parameters, "count", "ref, in and out parameters cannot be bound");

    [Fact]
    public async Task Out_Parameter_Is_Reported()
    {
        var run = await RunHandle(string.Empty, "public string Handle(out int count) { count = 0; return \"\"; }");

        GeneratorRunner.Reported(run).ShouldBe(
        [
            ("FE0008", "count", Unsupported("count", "ref, in and out parameters cannot be bound")),
        ]);
        NotGenerated(run);
    }

    [Theory]
    [InlineData("", "int* pointer", "pointer", "'int*' is a pointer, which cannot be bound")]
    [InlineData(
        "",
        "delegate*<int, void> callback",
        "callback",
        "'delegate*<int, void>' is a function pointer, which cannot be bound")]
    [InlineData("", "Span<int> values", "values", "'Span<int>' is a ref struct, which cannot be bound")]
    [InlineData("", "ReadOnlySpan<char> text", "text", "'ReadOnlySpan<char>' is a ref struct, which cannot be bound")]
    [InlineData("ref struct Cursor;", "Cursor cursor", "cursor", "'Cursor' is a ref struct, which cannot be bound")]
    [InlineData("", "[FromBody] Span<byte> bytes", "bytes", "'Span<byte>' is a ref struct, which cannot be bound")]
    [InlineData(
        "",
        "[FromQuery] ReadOnlySpan<char> text",
        "text",
        "'ReadOnlySpan<char>' is a ref struct, which cannot be bound")]
    [InlineData(
        "ref struct Query { public int Page { get; set; } }",
        "[AsParameters] Query query",
        "query",
        "'Query' is a ref struct, which cannot be bound")]
    [InlineData(
        "unsafe sealed class Query { public int* Pointer { get; set; } }",
        "[AsParameters] Query query",
        "query",
        "member 'Pointer' is not supported: 'int*' is a pointer, which cannot be bound")]
    public Task Unbindable_Shapes_Are_Reported(string types, string parameters, string located, string reason)
        => AssertParameterIsReported(types, parameters, located, reason);

    [Theory]
    [InlineData("sealed record Inner(int A);\nsealed record Query([AsParameters] Inner Inner);")]
    [InlineData(
        "sealed record Inner(int A);\n"
        + "sealed class Query { public Query([AsParameters] Inner inner) => Inner = inner; "
        + "public Inner Inner { get; } }")]
    public Task Nested_AsParameters_Is_Reported(string types)
        => AssertParameterIsReported(
            types,
            "[AsParameters] Query query",
            "query",
            "member 'Inner' is marked [AsParameters], which cannot be nested");

    [Theory]
    [InlineData("[FromRoute] int[] ids")]
    [InlineData("[FromRoute] StringValues ids")]
    [InlineData("[FromRoute] StringValues? ids")]
    public Task Route_Array_Is_Reported(string parameters)
        => AssertParameterIsReported(
            string.Empty,
            parameters,
            "ids",
            "arrays and StringValues cannot be bound from a route value; use [FromQuery] or [FromHeader]");

    [Fact]
    public Task Named_File_Collection_Is_Reported()
        => AssertParameterIsReported(
            string.Empty,
            "[FromForm(Name = \"docs\")] IFormFileCollection files",
            "files",
            "IFormFileCollection binds every uploaded file, so [FromForm] cannot have a Name");

    [Fact]
    public async Task Special_Types_Under_A_Source_Attribute_Are_Reported()
    {
        var run = await Run(
            string.Empty,
            """
            [FromQuery] CancellationToken query,
            [FromHeader] HttpContext header,
            [FromRoute] ClaimsPrincipal route,
            [FromServices] HttpRequest service,
            [FromForm] Stream form
            """);

        GeneratorRunner.Reported(run)
            .Select(reported => (reported.Id, reported.Located))
            .Order()
            .ShouldBe(
            [
                ("FE0004", "service"),
                ("FE0005", "form"),
                ("FE0008", "header"),
                ("FE0008", "query"),
                ("FE0008", "route"),
            ]);
        NotGenerated(run);
    }

    [Fact]
    public Task Ref_Struct_Return_Is_Reported()
        => AssertReturnIsReported("public Span<int> Handle() => default;", "Span<int>");

    [Fact]
    public Task Pointer_Return_Is_Reported()
        => AssertReturnIsReported("public unsafe int* Handle() => null;", "int*");

    [Fact]
    public Task Custom_Awaitable_Return_Is_Reported()
        => AssertReturnIsReported(
            "public ConfiguredTaskAwaitable<int> Handle() => Task.FromResult(1).ConfigureAwait(false);",
            "ConfiguredTaskAwaitable<int>");

    [Theory]
    [InlineData(
        "sealed class Query { public int A { get; set; } }",
        "Query?",
        "'Query?' is nullable, which [AsParameters] does not allow")]
    [InlineData(
        "abstract class Query { public int A { get; set; } }",
        "Query",
        "'Query' is abstract, so [AsParameters] cannot create it")]
    [InlineData(
        "interface Query { int A { get; set; } }",
        "Query",
        "'Query' is abstract, so [AsParameters] cannot create it")]
    [InlineData(
        "",
        "int[]",
        "'int[]' is not a class or a struct, which [AsParameters] needs")]
    [InlineData(
        "sealed class Query { public Query(int a) { } public Query(int a, int b) { } }",
        "Query",
        "'Query' has several public constructors and none without parameters, so [AsParameters] cannot choose one")]
    [InlineData(
        "sealed class Query { private Query() { } public int A { get; set; } }",
        "Query",
        "'Query' has no public constructor, so [AsParameters] cannot create it")]
    [InlineData(
        "sealed class Query { public Query(int other) { } public int Page { get; } }",
        "Query",
        "constructor parameter 'other' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(string page) { } public int Page { get; } }",
        "Query",
        "constructor parameter 'page' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(in int page) { Page = page; } public int Page { get; } }",
        "Query",
        "constructor parameter 'page' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(ref int page) { Page = page; } public int Page { get; } }",
        "Query",
        "constructor parameter 'page' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(ref readonly int page) { Page = page; } public int Page { get; } }",
        "Query",
        "constructor parameter 'page' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(out int page) { page = 0; Page = page; } public int Page { get; } }",
        "Query",
        "constructor parameter 'page' of 'Query' matches no public property of the same type")]
    [InlineData(
        "sealed class Query { public Query(int a) { A = a; } public int A { get; } "
        + "public required string Name { get; init; } }",
        "Query",
        "'Query' has the required member 'Name', which [AsParameters] cannot set")]
    public Task Unusable_AsParameters_Types_Are_Reported(string types, string parameterType, string reason)
        => AssertParameterIsReported(types, $"[AsParameters] {parameterType} query", "query", reason);

    [Theory]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[AsParameters] Paging first, [AsParameters] Paging second",
        "second",
        "the name 'Page' is used by both member 'Page' of 'first' and member 'Page' of 'second'")]
    [InlineData(
        "sealed record Paging(int Page = 1);\n"
        + "sealed record Sorting([FromQuery(Name = \"sort\")] string? Page);",
        "[AsParameters] Paging paging, [AsParameters] Sorting sorting",
        "sorting",
        "the name 'Page' is used by both member 'Page' of 'paging' and member 'Page' of 'sorting'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "int Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[AsParameters] Paging Page",
        "Page",
        "the name 'Page' is used by both member 'Page' of 'Page' and parameter 'Page'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[FromRoute] int Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[FromQuery] int Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[FromHeader] int Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "int[] Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "Item Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "IFormFileCollection Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "sealed record Paging(int Page = 1);",
        "[FromBody] Stream Page, [AsParameters] Paging paging",
        "paging",
        "the name 'Page' is used by both parameter 'Page' and member 'Page' of 'paging'")]
    [InlineData(
        "",
        "int id, [FromForm(Name = \"id\")] IFormFile file",
        "file",
        "the name 'id' is used by both parameter 'id' and parameter 'file'")]
    public Task Duplicate_Names_Are_Reported(string types, string parameters, string located, string reason)
        => AssertParameterIsReported(types, parameters, located, reason);

    [Theory]
    [InlineData(
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
        "Bound? bound")]
    [InlineData(
        "sealed class Bound "
        + "{ public static ValueTask<Bound?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound : IParsable<Bound> "
        + "{ public static Bound Parse(string s, IFormatProvider? provider) => new(); "
        + "public static bool TryParse(string? s, IFormatProvider? provider, out Bound result) "
        + "{ result = new(); return true; } "
        + "public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "interface IBinder { static ValueTask<Bound?> BindAsync(HttpContext context) => default; }\n"
        + "sealed class Bound : IBinder;",
        "Bound bound")]
    [InlineData(
        "class Base { public static ValueTask<Base?> BindAsync(HttpContext context) => default; }\n"
        + "sealed class Bound : Base;",
        "Bound bound")]
    [InlineData(
        "class Base : IBindableFromHttpContext<Base> "
        + "{ public static ValueTask<Base?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }\n"
        + "sealed class Bound : Base;",
        "Bound bound")]
    [InlineData(
        "interface IFirst { static ValueTask<Bound?> BindAsync(HttpContext context) => default; }\n"
        + "interface ISecond { static ValueTask<Bound?> BindAsync(HttpContext context) => default; }\n"
        + "sealed class Bound : IFirst, ISecond;",
        "Bound bound")]
    [InlineData(
        "interface IBinder { static virtual ValueTask<Bound?> BindAsync(HttpContext context) => default; }\n"
        + "sealed class Bound : IBinder;",
        "Bound bound")]
    public Task BindAsync_Without_The_Interface_Is_Reported(string types, string parameter)
        => AssertParameterIsReported(types, parameter, parameter.Split(' ')[1], NoBindable);

    [Theory]
    [InlineData(
        "readonly struct Bound { public static ValueTask<Bound> BindAsync(HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "readonly struct Bound "
        + "{ public static ValueTask<Bound?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }",
        "Bound? bound")]
    public Task BindAsync_On_A_Struct_Is_Reported(string types, string parameter)
        => AssertParameterIsReported(
            types,
            parameter,
            parameter.Split(' ')[1],
            "'Bound' has a BindAsync method, but IBindableFromHttpContext<T> requires a class: "
            + "implement IParsable<Bound> or wrap 'Bound' in a class");

    [Fact]
    public Task BindAsync_Without_The_Interface_On_A_Member_Is_Reported()
        => AssertParameterIsReported(
            "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }\n"
            + "sealed record Query(Bound Bound);",
            "[AsParameters] Query query",
            "query",
            $"member 'Bound' is not supported: {NoBindable}");

    [Theory]
    [InlineData("[FromRoute] Bound bound")]
    [InlineData("[FromQuery] Bound bound")]
    [InlineData("[FromHeader] Bound bound")]
    public Task BindAsync_Without_The_Interface_Under_A_Source_Attribute_Is_Reported(string parameter)
        => AssertParameterIsReported(
            "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
            parameter,
            "bound",
            NoBindable);

    [Theory]
    [InlineData("System.Version? value", "Version")]
    [InlineData("System.Net.NetworkInformation.PhysicalAddress value", "PhysicalAddress")]
    [InlineData("System.Net.Http.Headers.MediaTypeHeaderValue value", "MediaTypeHeaderValue")]
    [InlineData("[FromHeader] System.Net.Http.Headers.EntityTagHeaderValue value", "EntityTagHeaderValue")]
    public Task Framework_Types_Without_The_Interface_Are_Reported(string parameter, string type)
        => AssertParameterIsReported(
            string.Empty,
            parameter,
            "value",
            $"'{type}' has a TryParse method but does not implement IParsable<{type}>: "
            + "wrap it in a type that implements IParsable<T>, or mark the parameter [FromBody] if it is a JSON body");

    [Theory]
    [InlineData(
        "public sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
        "'Bound' has a BindAsync method but does not implement IBindableFromHttpContext<Bound>: "
        + "wrap it in a class that implements IBindableFromHttpContext<T>, "
        + "or mark the parameter [FromBody] if it is a JSON body")]
    [InlineData(
        "public readonly struct Bound { public static ValueTask<Bound> BindAsync(HttpContext context) => default; }",
        "'Bound' has a BindAsync method, but IBindableFromHttpContext<T> requires a class: "
        + "wrap it in a class that implements IBindableFromHttpContext<T>")]
    public async Task Referenced_Types_Without_The_Interface_Are_Reported(string type, string reason)
    {
        var module = await GeneratorRunner.RunAsync(
            new RunSettings(AssemblyName: "Module"),
            $$"""
            using System.Threading.Tasks;
            using Microsoft.AspNetCore.Http;

            namespace Module;

            {{type}}
            """);

        var run = await GeneratorRunner.RunAsync(
            new RunSettings(References: [module.Output.ToMetadataReference()]),
            """
            using FluentEndpoints;
            using Module;

            namespace TestApp.Endpoints;

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/subject");

                public string Handle(Bound bound) => "";
            }
            """);

        GeneratorRunner.Reported(run).ShouldBe([("FE0008", "bound", Unsupported("bound", reason))]);
        NotGenerated(run);
    }

    [Theory]
    [InlineData(StaticBindAsync, "[FromBody] Bound bound")]
    [InlineData(StaticBindAsync, "Bound[] bound")]
    [InlineData(StaticBindAsync, "System.Collections.Generic.List<Bound> bound")]
    [InlineData(
        "sealed class Bound { public ValueTask<Bound?> BindAsync(HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpRequest request) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static Task<Bound?> BindAsync(HttpContext context) => null!; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static ValueTask<object?> BindAsync(HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context, int page) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(ref HttpContext context) => default; }",
        "Bound bound")]
    [InlineData(
        "sealed class Bound : IBindableFromHttpContext<Other> "
        + "{ static ValueTask<Other?> IBindableFromHttpContext<Other>.BindAsync(HttpContext context, "
        + "ParameterInfo parameter) => default; }\n"
        + "sealed class Other : IBindableFromHttpContext<Other> "
        + "{ public static ValueTask<Other?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }",
        "Bound bound")]
    [InlineData(
        "readonly struct Bound { public static ValueTask<int> BindAsync(HttpContext context) => default; }",
        "Bound? bound")]
    public async Task BindAsync_On_A_Body_Is_Not_Reported(string types, string parameter)
    {
        var run = await Run(types, parameter);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Subject").ShouldContain("RequestBody.ReadAsync");
    }

    [Theory]
    [InlineData(ClassWithTryParse, "Code code")]
    [InlineData(ClassWithTryParse, "Code? code")]
    [InlineData(ClassWithTryParse, "[FromRoute] Code code")]
    [InlineData(ClassWithTryParse, "[FromHeader] Code code")]
    [InlineData(ClassWithTryParse, "Code[] code")]
    [InlineData(ClassWithTryParse, "Code?[] code")]
    [InlineData(ClassWithTryParse, "[FromQuery] Code[] code")]
    [InlineData(StructWithTryParse, "Code code")]
    [InlineData(StructWithTryParse, "Code? code")]
    [InlineData(StructWithTryParse, "[FromQuery] Code code")]
    [InlineData(StructWithTryParse, "Code?[] code")]
    [InlineData(
        "sealed class Code { public static bool TryParse(string? s, out Code? code) { code = null; return false; } "
        + "public bool TryParse(int value) => false; }",
        "Code code")]
    [InlineData(
        "class Base { public static bool TryParse(string? s, out Base? value) { value = null; return false; } }\n"
        + "sealed class Code : Base;",
        "Code code")]
    [InlineData(
        "class Base : IParsable<Base> "
        + "{ public static Base Parse(string s, IFormatProvider? provider) => new(); "
        + "public static bool TryParse(string? s, IFormatProvider? provider, out Base result) "
        + "{ result = new(); return true; } }\n"
        + "sealed class Code : Base;",
        "Code code")]
    public Task TryParse_Without_The_Interface_Is_Reported(string types, string parameter)
        => AssertParameterIsReported(types, parameter, "code", NoParsable);

    [Fact]
    public Task TryParse_Without_The_Interface_On_A_Member_Is_Reported()
        => AssertParameterIsReported(
            $"{ClassWithTryParse}\nsealed record Query(Code Code);",
            "[AsParameters] Query query",
            "query",
            $"member 'Code' is not supported: {NoParsable}");

    [Theory]
    [InlineData("sealed class Code { public static void TryParse() { } }", "[FromBody] Code code")]
    [InlineData("sealed class Code { public static void TryParse() { } }", "Code code")]
    [InlineData("sealed class Code { public static void TryParse() { } }", "Code[] code")]
    [InlineData(ClassWithTryParse, "[FromBody] Code code")]
    [InlineData(ClassWithTryParse, "[FromBody] Code[] code")]
    [InlineData(ClassWithTryParse, "System.Collections.Generic.List<Code> code")]
    [InlineData(
        "sealed class Code { public bool TryParse(string? s, out Code? code) { code = null; return false; } }",
        "Code code")]
    [InlineData(
        "sealed class Code { public bool TryParse(string? s, out Code? code) { code = null; return false; } }",
        "Code[] code")]
    [InlineData(
        "sealed class Code "
        + "{ public static bool TryParse(ReadOnlySpan<char> s, out Code? code) { code = null; return false; } }",
        "Code code")]
    [InlineData(
        "sealed class Code "
        + "{ public static bool TryParse(ReadOnlySpan<char> s, out Code? code) { code = null; return false; } }",
        "Code[] code")]
    [InlineData(
        "sealed class Code { public static bool TryParse(string? s, out int code) { code = 0; return false; } }",
        "Code code")]
    [InlineData(
        "sealed class Code "
        + "{ public static bool TryParse(string? s, string? state, out Code? code) { code = null; return false; } }",
        "Code code")]
    [InlineData(
        "readonly struct Code "
        + "{ public static bool TryParse(string? s, int style, out Code code) { code = default; return false; } }",
        "Code? code")]
    [InlineData(
        "interface IParser { static abstract bool TryParse(string text); }\n"
        + "sealed class Code : IParser { public static bool TryParse(string text) => false; }",
        "Code code")]
    [InlineData(
        "interface IParser { bool TryParse(string text); }\n"
        + "sealed class Code : IParser { bool IParser.TryParse(string text) => false; }",
        "Code code")]
    public async Task TryParse_On_A_Body_Is_Not_Reported(string types, string parameter)
    {
        var run = await Run(types, parameter);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Subject").ShouldContain("RequestBody.ReadAsync");
    }

    [Fact]
    public Task Unshaped_TryParse_Under_A_Source_Attribute_Has_No_Parser()
        => AssertParameterIsReported(
            "sealed class Code { public static void TryParse() { } }",
            "[FromQuery] Code code",
            "code",
            "'Code' cannot be bound from a route, query or header value");

    [Theory]
    [InlineData("Both both")]
    [InlineData("Both? both")]
    public Task Both_Interfaces_Without_A_Source_Are_Reported(string parameter)
        => AssertParameterIsReported(BothInterfaces, parameter, "both", Ambiguous);

    [Fact]
    public Task Both_Interfaces_On_A_Member_Are_Reported()
        => AssertParameterIsReported(
            $"{BothInterfaces}\nsealed record Query(Both Both);",
            "[AsParameters] Query query",
            "query",
            $"member 'Both' is not supported: {Ambiguous}");

    [Theory]
    [InlineData("[FromRoute] Both both", "Parse<global::TestApp.Endpoints.Both>")]
    [InlineData("[FromQuery] Both both", "Parse<global::TestApp.Endpoints.Both>")]
    [InlineData("[FromHeader] Both both", "Parse<global::TestApp.Endpoints.Both>")]
    [InlineData("[FromQuery] Both? both", "Parse<global::TestApp.Endpoints.Both>")]
    [InlineData("[FromBody] Both both", "RequestBody.ReadAsync")]
    [InlineData("Both[] both", "<global::TestApp.Endpoints.Both>")]
    public async Task Both_Interfaces_Under_A_Source_Follow_The_Source(string parameter, string read)
    {
        var run = await Run(BothInterfaces, parameter);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Subject").ShouldContain(read, Case.Sensitive);
        GeneratorRunner.Handler(run, "Subject").ShouldNotContain("BindAsync<", Case.Sensitive);
    }

    [Theory]
    [InlineData(ClassWithTryParse, "Code code")]
    [InlineData(
        "sealed class Code { public static ValueTask<Code?> BindAsync(HttpContext context) => default; }",
        "Code code")]
    [InlineData(BothInterfaces, "Both both")]
    public async Task Rejected_Custom_Types_Leave_A_Stub_That_Throws_At_Mapping(string types, string parameter)
    {
        var run = await Run(types, parameter);

        NotGenerated(run);
        run.Sources[GeneratorRunner.EndpointHintName("TestApp.Endpoints.Subject")].ShouldContain(
            "Endpoint 'TestApp.Endpoints.Subject' was not generated",
            Case.Sensitive);
    }

    [Theory]
    [InlineData("[FromRoute] Bound bound")]
    [InlineData("[FromQuery] Bound bound")]
    [InlineData("[FromHeader] Bound bound")]
    public Task Interface_BindAsync_Under_A_Source_Attribute_Keeps_The_Source_Reason(string parameter)
        => AssertParameterIsReported(
            "sealed class Bound : IBindableFromHttpContext<Bound> "
            + "{ public static ValueTask<Bound?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }",
            parameter,
            "bound",
            "'Bound' cannot be bound from a route, query or header value");

    [Theory]
    [InlineData(
        "sealed class IdAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromRouteMetadata "
        + "{ public string? Name => \"key\"; }",
        "[Id] int id",
        "id",
        "IdAttribute",
        "FromRoute(Name")]
    [InlineData(
        "sealed class TermAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromQueryMetadata "
        + "{ public string? Name => \"q\"; }",
        "[Term] string term",
        "term",
        "TermAttribute",
        "FromQuery(Name")]
    [InlineData(
        "sealed class TenantAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromHeaderMetadata "
        + "{ public string? Name => \"X-Tenant\"; }",
        "[Tenant] string tenant",
        "tenant",
        "TenantAttribute",
        "FromHeader(Name")]
    [InlineData(
        "sealed class PayloadAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromBodyMetadata "
        + "{ public bool AllowEmpty => true; }",
        "[Payload] Item item",
        "item",
        "PayloadAttribute",
        "FromBody(EmptyBodyBehavior")]
    [InlineData(
        "sealed class DocumentAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromFormMetadata "
        + "{ public string? Name => \"doc\"; }",
        "[Document] IFormFile file",
        "file",
        "DocumentAttribute",
        "FromForm(Name")]
    [InlineData(
        "sealed class SearchAttribute : FromQueryAttribute { public SearchAttribute() => Name = \"q\"; }",
        "[Search] string term",
        "term",
        "SearchAttribute",
        "FromQuery(Name")]
    [InlineData(
        "sealed class FromQueryAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromQueryMetadata "
        + "{ public string? Name => \"q\"; }",
        "[FromQuery] string term",
        "term",
        "FromQueryAttribute",
        "FromQuery(Name")]
    [InlineData(
        "sealed class TermAttribute : Attribute, Microsoft.AspNetCore.Http.Metadata.IFromQueryMetadata "
        + "{ public string? Name => \"q\"; }\n"
        + "sealed record Query([Term] string Term);",
        "[AsParameters] Query query",
        "query",
        "TermAttribute",
        "FromQuery(Name")]
    public Task Custom_Binding_Attribute_Is_Reported(
        string types,
        string parameters,
        string located,
        string attribute,
        string replacement)
        => AssertParameterIsReported(
            types,
            parameters,
            located,
            (located == "query" ? "member 'Term' is not supported: " : string.Empty)
            + $"'{attribute}' is a custom binding attribute, which is read only at run time; "
            + $"use [{replacement} = ...)]");

    [Fact]
    public async Task FromForm_File_Is_Not_Reported()
    {
        var run = await Run(
            string.Empty,
            """
            [FromForm] IFormFile file,
            [FromForm(Name = "doc")] IFormFile named,
            [FromForm] IFormFileCollection files,
            [FromForm(Name = "")] IFormFileCollection more
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.Subject"));
    }

    [Fact]
    public async Task Supported_Shapes_Are_Not_Reported()
    {
        var run = await GeneratorRunner.RunAsync(
        [
            .. SupportedShapes.Sources,
            """
            using System.Collections.Generic;
            using System.IO;
            using System.Text.Json.Nodes;
            using System.Text.Json.Serialization;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.Endpoints;

            interface IPayload;

            [JsonPolymorphic]
            [JsonDerivedType(typeof(Square), "square")]
            abstract record Figure;

            sealed record Square(int Side) : Figure;

            [JsonPolymorphic]
            [JsonDerivedType(typeof(Cat), "cat")]
            interface IAnimal;

            sealed record Cat(string Name) : IAnimal;

            sealed record InterfaceMember([FromBody] IPayload Payload);

            sealed record SquareAndStream([FromBody] Square Payload, Stream Raw);

            sealed class InterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/interface");

                public string Handle([FromBody] IPayload payload) => "";
            }

            sealed class GroupedInterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/grouped-interface");

                public string Handle([AsParameters] InterfaceMember member) => "";
            }

            sealed class PolymorphicClassBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/polymorphic-class");

                public string Handle(Figure figure) => "";
            }

            sealed class PolymorphicInterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/polymorphic-interface");

                public string Handle(IAnimal animal) => "";
            }

            sealed class JsonNodeBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/json-node");

                public string Handle(JsonNode node) => "";
            }

            sealed class EnumerableBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/enumerable");

                public string Handle(IEnumerable<Square> squares) => "";
            }

            sealed class ListInterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/list");

                public string Handle(IList<Square> squares) => "";
            }

            sealed class ReadOnlyListBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/read-only-list");

                public string Handle(IReadOnlyList<Square> squares) => "";
            }

            sealed class CollectionInterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/collection");

                public string Handle(ICollection<Square> squares) => "";
            }

            sealed class DictionaryInterfaceBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/dictionary");

                public string Handle(IDictionary<string, Square> squares) => "";
            }

            sealed class ReadOnlyDictionaryBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/read-only-dictionary");

                public string Handle(IReadOnlyDictionary<string, Square> squares) => "";
            }

            sealed class SetBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/set");

                public string Handle(ISet<int> numbers) => "";
            }

            sealed class BodyAndStream : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/body-and-stream");

                public string Handle(Square square, Stream raw) => "";
            }

            sealed class BodyAndExplicitStream : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/body-and-explicit-stream");

                public string Handle(Square square, [FromBody] Stream raw) => "";
            }

            sealed class GroupedBodyAndStream : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/rules/grouped-body-and-stream");

                public string Handle([AsParameters] SquareAndStream scene) => "";
            }
            """,
        ]);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    private const string StaticBindAsync =
        "sealed class Bound { public static ValueTask<Bound?> BindAsync(HttpContext context) => default; }";

    private const string ClassWithTryParse = "sealed class Code "
        + "{ public static bool TryParse(string? s, out Code? code) { code = null; return false; } }";

    private const string StructWithTryParse = "readonly struct Code "
        + "{ public static bool TryParse(string? s, IFormatProvider? p, out Code code) "
        + "{ code = default; return true; } }";

    private const string NoParsable = "'Code' has a TryParse method but does not implement IParsable<Code>: "
        + "implement it, or mark the parameter [FromBody] if it is a JSON body";

    private const string NoBindable = "'Bound' has a BindAsync method but does not implement "
        + "IBindableFromHttpContext<Bound>: implement it, or mark the parameter [FromBody] if it is a JSON body";

    private const string Ambiguous = "'Both' implements both IParsable<Both> and IBindableFromHttpContext<Both>: "
        + "mark the parameter with [FromRoute], [FromQuery] or [FromHeader], or remove one interface";

    private const string BothInterfaces = "sealed class Both : IParsable<Both>, IBindableFromHttpContext<Both> "
        + "{ public static Both Parse(string s, IFormatProvider? provider) => new(); "
        + "public static bool TryParse(string? s, IFormatProvider? provider, out Both result) "
        + "{ result = new(); return true; } "
        + "public static ValueTask<Both?> BindAsync(HttpContext context, ParameterInfo parameter) => default; }";

    private static string Service(string name)
        => $"Parameter '{name}' of 'Subject.Handle' is resolved from services; "
            + "inject it through the endpoint constructor";

    private static string Form(string name)
        => $"Parameter '{name}' of 'Subject.Handle' binds a form; "
            + "only IFormFile and IFormFileCollection are supported, send other data as a JSON body";

    private static string Bodies(string first, string second)
        => $"'Subject.Handle' reads the body through '{first}' and '{second}'; "
            + "an endpoint has one body, and services go through the constructor";

    private static string Abstract(string name, string type)
        => $"Parameter '{name}' of 'Subject.Handle' would be read from the JSON body, "
            + $"but '{type}' is an interface, an abstract class or a delegate; "
            + "inject services through the endpoint constructor";

    private static string Unsupported(string name, string reason)
        => $"Parameter '{name}' of 'Subject.Handle' is not supported: {reason}";

    private static Task<GeneratorRun> Run(string types, string parameters)
        => RunHandle(types, $"public unsafe string Handle({parameters}) => \"\";");

    private static Task<GeneratorRun> RunHandle(string types, string handle)
        => GeneratorRunner.RunAsync(
            $$"""
            #nullable enable
            using System;
            using System.IO;
            using System.Reflection;
            using System.Runtime.CompilerServices;
            using System.Security.Claims;
            using System.Text.Json.Serialization;
            using System.Threading;
            using System.Threading.Tasks;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;
            using Microsoft.Extensions.DependencyInjection;
            using Microsoft.Extensions.Logging;
            using Microsoft.Extensions.Primitives;

            namespace TestApp.Endpoints;

            interface IClock;

            sealed record Item(string Name);

            {{types}}

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/subject");

                {{handle}}
            }
            """);

    private static void NotGenerated(GeneratorRun run)
    {
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.IsSkipped(run, "TestApp.Endpoints.Subject").ShouldBeTrue();
    }

    private static async Task AssertReported(string types, string parameters, string id, string located, string message)
    {
        var run = await Run(types, parameters);

        GeneratorRunner.Reported(run).ShouldBe([(id, located, message)]);
        NotGenerated(run);
    }

    private static Task AssertParameterIsReported(string types, string parameters, string located, string reason)
        => AssertReported(types, parameters, "FE0008", located, Unsupported(located, reason));

    private static async Task AssertReturnIsReported(string handle, string returnType)
    {
        var run = await RunHandle(string.Empty, handle);

        GeneratorRunner.Reported(run).ShouldBe(
            [
                (
                    "FE0012",
                    returnType,
                    $"'Subject.Handle' returns '{returnType}', which FluentEndpoints does not support"),
            ]);
        NotGenerated(run);
    }
}
