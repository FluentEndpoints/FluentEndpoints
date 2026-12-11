using System.Text.RegularExpressions;
using FluentEndpoints.Generators.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Generators.Tests;

public class GeneratedCodeTests
{
    [Fact]
    public async Task Each_Value_Source_Is_Read_Through_The_Binder()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.Endpoints;

            sealed class Sources : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/sources/{a}");

                public string Handle(
                    [FromRoute] int a,
                    [FromQuery] int b,
                    [FromHeader(Name = "X-Tenant")] int c,
                    int d)
                    => $"{a}{b}{c}{d}";
            }
            """);

        var handler = GeneratorRunner.Handler(run, "Sources");

        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("if (!RequestBinder.IsRoute(options, \"a\"))");
        handler.ShouldContain("var isRoute3 = RequestBinder.IsRoute(options, \"d\");");
        handler.ShouldContain("var binder = new RequestBinder(httpContext);");
        handler.ShouldContain("var p0 = binder.Route(\"a\").Parse<int>();");
        handler.ShouldContain("var p1 = binder.Query(\"b\").Parse<int>();");
        handler.ShouldContain("var p2 = binder.Header(\"X-Tenant\").Parse<int>();");
        handler.ShouldContain("var p3 = binder.RouteOrQuery(\"d\", isRoute3).Parse<int>();");
        handler.ShouldContain("if (await binder.TryWriteErrorsAsync()) return;");
        handler.ShouldNotContain("httpContext.Request.");
        handler.ShouldNotContain("errors", Case.Sensitive);
    }

    [Fact]
    public async Task Each_Request_Value_Is_Parsed_On_The_Value_That_Carries_Its_Key()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.Endpoints;

            sealed class Shapes : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/shapes/{id}");

                public string Handle(
                    [FromRoute] int id,
                    [FromQuery] int page = 1,
                    [FromQuery] int? count = null,
                    [FromHeader(Name = "X-Tenant")] string tenant = "",
                    [FromHeader(Name = "X-Zone")] string? zone = null,
                    [FromQuery] string? name = null,
                    [FromQuery] string label = "fallback",
                    [FromQuery] DayOfWeek day = DayOfWeek.Monday)
                    => "";
            }

            sealed class Kinds : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/kinds");

                public string Handle(
                    [FromQuery] DayOfWeek kind,
                    [FromQuery] DayOfWeek? other = null,
                    [FromQuery] DayOfWeek? later = DayOfWeek.Friday,
                    int? maybe = null)
                    => "";
            }
            """);

        var handler = GeneratorRunner.Handler(run, "Shapes");

        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("var p0 = binder.Route(\"id\").Parse<int>();");
        handler.ShouldContain("var p1 = binder.Query(\"page\").Parse<int>(1);");
        handler.ShouldContain("var p2 = binder.Query(\"count\").ParseNullable<int>(null);");
        handler.ShouldContain("var p3 = binder.Header(\"X-Tenant\").Value ?? \"\";");
        handler.ShouldContain("var p4 = binder.Header(\"X-Zone\").Value;");
        handler.ShouldContain("var p5 = binder.Query(\"name\").Value;");
        handler.ShouldContain("var p6 = binder.Query(\"label\").Value ?? \"fallback\";");
        handler.ShouldContain(
            "var p7 = binder.Query(\"day\").ParseEnum<global::System.DayOfWeek>((global::System.DayOfWeek)(1));");

        var kinds = GeneratorRunner.Handler(run, "Kinds");

        kinds.ShouldContain("var p0 = binder.Query(\"kind\").ParseEnum<global::System.DayOfWeek>();");
        kinds.ShouldContain("var p1 = binder.Query(\"other\").ParseNullableEnum<global::System.DayOfWeek>(null);");
        kinds.ShouldContain(
            "var p2 = binder.Query(\"later\")"
            + ".ParseNullableEnum<global::System.DayOfWeek>((global::System.DayOfWeek)(5));");
        kinds.ShouldContain("var p3 = binder.RouteOrQuery(\"maybe\", isRoute3).ParseNullable<int>(null);");
    }

    [Fact]
    public async Task A_Required_String_Is_Read_Through_Required_On_The_Request_Value()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.Endpoints;

            sealed class Tenants : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/tenants");

                public string Handle([FromHeader(Name = "X-Tenant")] string tenant) => tenant;
            }
            """);

        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "Tenants").ShouldContain("var p0 = binder.Header(\"X-Tenant\").Required();");
    }

    [Fact]
    public async Task Required_Scalars_Are_Read_Through_The_Binder()
    {
        var run = await RunBinderShapes(
            """
            [FromRoute] Shade shade,
            [FromQuery] Uri site,
            [FromQuery] DateOnly day,
            [FromQuery] DateTime at,
            [FromQuery] DateTimeOffset offset,
            [FromQuery] TimeOnly time,
            [FromQuery] Tag tag,
            [FromQuery, NotNull] DateOnly? pinned
            """);

        var handler = GeneratorRunner.Handler(run, "Subject");

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("var p0 = binder.Route(\"shade\").ParseEnum<global::TestApp.Endpoints.Shade>();");
        handler.ShouldContain("var p1 = binder.Query(\"site\").ParseUri();");
        handler.ShouldContain("var p2 = binder.Query(\"day\").Parse<global::System.DateOnly>();");
        handler.ShouldContain("var p3 = binder.Query(\"at\").Parse<global::System.DateTime>();");
        handler.ShouldContain("var p4 = binder.Query(\"offset\").Parse<global::System.DateTimeOffset>();");
        handler.ShouldContain("var p5 = binder.Query(\"time\").Parse<global::System.TimeOnly>();");
        handler.ShouldContain("var p6 = binder.Query(\"tag\").Parse<global::TestApp.Endpoints.Tag>();");
        handler.ShouldContain(
            "global::System.DateOnly? p7 = binder.Query(\"pinned\").Parse<global::System.DateOnly>();");
    }

    [Fact]
    public async Task Optional_Scalars_Are_Read_Through_The_Binder()
    {
        var run = await RunBinderShapes(
            """
            [FromQuery] Uri? link = null,
            [FromQuery] Tag? tag = null,
            [FromQuery] Shade shade = Shade.Dark,
            [FromQuery] Shade? maybe = null,
            [FromQuery] Shade? later = Shade.Dark,
            [FromQuery] DateOnly? day = null,
            [FromQuery] TimeOnly time = default
            """);

        var handler = GeneratorRunner.Handler(run, "Subject");

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("var p0 = binder.Query(\"link\").ParseUri(null);");
        handler.ShouldContain(
            "var p1 = binder.Query(\"tag\")"
            + ".Parse<global::TestApp.Endpoints.Tag>(default(global::TestApp.Endpoints.Tag));");
        handler.ShouldContain(
            "var p2 = binder.Query(\"shade\")"
            + ".ParseEnum<global::TestApp.Endpoints.Shade>((global::TestApp.Endpoints.Shade)(1));");
        handler.ShouldContain(
            "var p3 = binder.Query(\"maybe\").ParseNullableEnum<global::TestApp.Endpoints.Shade>(null);");
        handler.ShouldContain(
            "var p4 = binder.Query(\"later\")"
            + ".ParseNullableEnum<global::TestApp.Endpoints.Shade>((global::TestApp.Endpoints.Shade)(1));");
        handler.ShouldContain("var p5 = binder.Query(\"day\").ParseNullable<global::System.DateOnly>(null);");
        handler.ShouldContain(
            "var p6 = binder.Query(\"time\").Parse<global::System.TimeOnly>(default(global::System.TimeOnly));");
    }

    [Fact]
    public async Task Arrays_Are_Read_Through_The_Binder()
    {
        var run = await RunBinderShapes(
            """
            [FromQuery] int[] ids,
            [FromHeader(Name = "X-Ids")] int[] headerIds,
            [FromQuery] int?[] maybes,
            [FromQuery] string[] names,
            [FromQuery] string?[] labels,
            [FromHeader(Name = "X-Codes")] string[] codes,
            [FromQuery] Shade[] shades,
            [FromQuery] Shade?[] maybeShades,
            [FromQuery] Uri[] links,
            [FromQuery] Uri?[] maybeLinks,
            [FromQuery] Tag[] tags,
            [FromQuery] Tag?[] maybeTags,
            [FromQuery] DateOnly[] days,
            [FromQuery] DateTimeOffset?[] offsets,
            [FromHeader(Name = "X-Tags")] Tag?[] headerTags
            """);

        var handler = GeneratorRunner.Handler(run, "Subject");

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("var p0 = binder.QueryArray(\"ids\").Parse<int>();");
        handler.ShouldContain("var p1 = binder.HeaderArray(\"X-Ids\").Parse<int>();");
        handler.ShouldContain("var p2 = binder.QueryArray(\"maybes\").ParseNullable<int>();");
        handler.ShouldContain("var p3 = binder.QueryArray(\"names\").Value;");
        handler.ShouldContain("var p4 = binder.QueryArray(\"labels\").Value;");
        handler.ShouldContain("var p5 = binder.HeaderArray(\"X-Codes\").Value;");
        handler.ShouldContain("var p6 = binder.QueryArray(\"shades\").ParseEnum<global::TestApp.Endpoints.Shade>();");
        handler.ShouldContain(
            "var p7 = binder.QueryArray(\"maybeShades\").ParseNullableEnum<global::TestApp.Endpoints.Shade>();");
        handler.ShouldContain("var p8 = binder.QueryArray(\"links\").ParseUri();");
        handler.ShouldContain("var p9 = binder.QueryArray(\"maybeLinks\").ParseOptionalUri();");
        handler.ShouldContain("var p10 = binder.QueryArray(\"tags\").Parse<global::TestApp.Endpoints.Tag>();");
        handler.ShouldContain(
            "var p11 = binder.QueryArray(\"maybeTags\").ParseOptional<global::TestApp.Endpoints.Tag>();");
        handler.ShouldContain("var p12 = binder.QueryArray(\"days\").Parse<global::System.DateOnly>();");
        handler.ShouldContain(
            "var p13 = binder.QueryArray(\"offsets\").ParseNullable<global::System.DateTimeOffset>();");
        handler.ShouldContain(
            "var p14 = binder.HeaderArray(\"X-Tags\").ParseOptional<global::TestApp.Endpoints.Tag>();");
        handler.ShouldNotContain("for (var i");
    }

    [Fact]
    public async Task String_Values_Are_Read_Through_The_Binder()
    {
        var run = await RunBinderShapes(
            """
            [FromQuery] StringValues tags,
            [FromHeader(Name = "X-Tags")] StringValues headerTags,
            [FromQuery] StringValues? maybe,
            [FromQuery, NotNull] StringValues? pinned,
            [FromQuery] StringValues? none = null,
            [FromHeader(Name = "X-Extra")] StringValues extra = default
            """);

        var handler = GeneratorRunner.Handler(run, "Subject");

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        handler.ShouldContain("var p0 = binder.QueryValues(\"tags\").Required();");
        handler.ShouldContain("var p1 = binder.HeaderValues(\"X-Tags\").Required();");
        handler.ShouldContain("var p2 = binder.QueryValues(\"maybe\").ValueOrNull;");
        handler.ShouldContain("var p3 = binder.QueryValues(\"pinned\").ValueOrNull;");
        handler.ShouldContain(
            "global::Microsoft.Extensions.Primitives.StringValues? p4 = binder.QueryValues(\"none\").Value;");
        handler.ShouldContain("var p5 = binder.HeaderValues(\"X-Extra\").Value;");
    }

    [Fact]
    public async Task Files_Bindings_And_Bodies_Are_Read_Through_The_Binder()
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            {{BinderShapeTypes}}

            sealed class Uploaded : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/uploaded");

                public string Handle(
                    IFormFile avatar,
                    IFormFile? extra,
                    IFormFileCollection all,
                    Region region,
                    Region? maybe) => "";
            }

            sealed class Posted : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/posted");

                public string Handle(Thing thing) => "";
            }

            sealed class AllowedEmpty : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/allowed-empty");

                public string Handle(Thing? thing) => "";
            }
            """);

        var uploaded = GeneratorRunner.Handler(run, "Uploaded");

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        uploaded.ShouldContain("var p0 = binder.File(files, \"avatar\").Required();");
        uploaded.ShouldContain("var p1 = binder.File(files, \"extra\").Value;");
        uploaded.ShouldContain("var p2 = files;");
        uploaded.ShouldContain(
            "var p3 = binder.Required(await binder.BindAsync<global::TestApp.Endpoints.Region>(info3), \"region\");");
        uploaded.ShouldContain("var p4 = await binder.BindAsync<global::TestApp.Endpoints.Region>(info4);");
        GeneratorRunner.Handler(run, "Posted").ShouldContain("var p0 = binder.Body(b0);");
        GeneratorRunner.Handler(run, "AllowedEmpty").ShouldContain("var p0 = binder.Body(b0, allowEmpty: true);");
    }

    [Fact]
    public async Task Binder_Chains_Sit_Between_Awaits_Without_Crossing_Them()
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            {{BinderShapeTypes}}

            sealed class MixedBody : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/mixed/body/{id}");

                public async Task<string> Handle(
                    int id,
                    Region region,
                    [FromQuery] int[] ids,
                    [FromQuery] string?[] names,
                    [FromQuery] StringValues tags,
                    Thing thing,
                    [FromHeader(Name = "X-Days")] DateOnly?[] days,
                    Region? maybe,
                    Shade shade = Shade.Dark,
                    string? note = null)
                {
                    await Task.Yield();
                    return "";
                }
            }

            sealed class MixedFiles : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/mixed/files/{id}");

                public async Task<string> Handle(
                    int id,
                    Region region,
                    [FromQuery] int[] ids,
                    IFormFile avatar,
                    [FromQuery] Tag?[] tags,
                    IFormFile? extra,
                    IFormFileCollection all,
                    Region? maybe,
                    string? note = null)
                {
                    await Task.Yield();
                    return "";
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "MixedBody").ShouldMatch(
            @"(?s)binder\.BindAsync<.*binder\.BindAsync<.*RequestBody\.ReadAsync.*TryWriteErrorsAsync");
        GeneratorRunner.Handler(run, "MixedFiles").ShouldMatch(
            @"(?s)binder\.BindAsync<.*binder\.BindAsync<.*RequestForm\.ReadFilesAsync.*TryWriteErrorsAsync");
    }

    [Fact]
    public async Task The_Binder_Is_Declared_Only_When_Generated_Code_References_It()
    {
        var run = await GeneratorRunner.RunAsync(
            $$"""
            {{BinderShapeTypes}}

            sealed class NoInput : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/no-input");

                public string Handle(HttpContext context, CancellationToken token) => "";
            }

            sealed class AllFiles : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/all-files");

                public string Handle(IFormFileCollection files) => "";
            }

            sealed class OptionalText : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/optional-text");

                public string Handle(string? text, [FromQuery] string[] names) => "";
            }

            sealed class OptionalBinding : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/optional-binding");

                public string Handle(Region? region) => "";
            }

            sealed class OptionalFile : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/optional-file");

                public string Handle(IFormFile? file) => "";
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        GeneratorRunner.Handler(run, "NoInput").ShouldNotContain("binder");
        GeneratorRunner.Handler(run, "AllFiles").ShouldNotContain("binder");

        foreach (var endpoint in new[] { "OptionalText", "OptionalBinding", "OptionalFile" })
        {
            var invoke = GeneratorRunner.Handler(run, endpoint).Split("Task Invoke(")[1];

            invoke.ShouldContain("var binder = new RequestBinder(httpContext);");
            invoke.ShouldNotContain("TryWriteErrorsAsync");
        }
    }

    private const string BinderShapeTypes =
        """
        using System;
        using System.Diagnostics.CodeAnalysis;
        using System.Reflection;
        using System.Threading;
        using System.Threading.Tasks;
        using FluentEndpoints;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.Extensions.Primitives;

        namespace TestApp.Endpoints;

        enum Shade
        {
            Light,
            Dark,
        }

        sealed record Thing(string Name);

        sealed class Tag : IParsable<Tag>
        {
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

        sealed class Region : IBindableFromHttpContext<Region>
        {
            public static ValueTask<Region?> BindAsync(HttpContext context, ParameterInfo parameter)
                => ValueTask.FromResult<Region?>(new());
        }
        """;

    private static Task<GeneratorRun> RunBinderShapes(string parameters)
        => GeneratorRunner.RunAsync(
            $$"""
            {{BinderShapeTypes}}

            sealed class Subject : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapGet("/subject/{shade}");

                public string Handle(
                    {{parameters}}) => throw new NotSupportedException();
            }
            """);

    [Fact]
    public async Task Generated_Code_Compiles_Without_Warnings()
    {
        var run = await GeneratorRunner.RunAsync([.. SupportedShapes.Sources, SupportedShapes.Validators]);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.Values
            .SelectMany(source => Regex.Matches(source, @"using Endpoint = global::TestApp\.Endpoints\.(\w+);"))
            .Select(match => match.Groups[1].Value)
            .ShouldBe(
            [
                "AllowEmptyItem", "AnnotatedBody", "AnnotatedReferences", "AnnotatedValues", "ArrayAndItem", "Arrays",
                "BindContext", "BindGroups", "BindHidden", "BindInherited", "BindNames", "BindOptional", "BindPrivate",
                "BindWithArray", "BindWithBody", "BindWithFile", "BodyArray", "BodyArrayWithValues", "BodyTags",
                "BodyWithSpecials", "BodyWithValues", "Boxed", "BoxedAsync", "Counted", "CreateItem", "CustomValues",
                "DefaultedColor", "DefaultedCount", "DefaultedNumber", "DefaultedPrice", "DefaultedText", "Dto",
                "DtoAsync", "DtoValue", "Elements", "ExplicitAndArray", "ExplicitItem", "FloatDefaults", "FormAndArray",
                "GetBody",
                "GroupedFiles", "GroupedFilter", "GroupedGenerics", "GroupedJsonBag", "GroupedList", "GroupedMisc",
                "GroupedNames", "GroupedOverridden", "GroupedSearch", "GroupedSpecial", "GroupedTagsGet",
                "GroupedTagsPost", "GroupedUpdate",
                "InferredArray", "ListBody", "LocalNames", "MaybeCounted", "MetadataValues", "MixedSpecials",
                "NamedValues", "Nested", "Nothing", "NothingAsync", "NothingValue", "NullableBoxBody",
                "NullableCrateBody", "NullablePairBody",
                "NullableText", "NullableValues", "NullDto", "NullDtoTask", "NullResult", "NullResultTask", "NullTask",
                "ObliviousArrays", "ObliviousBody", "ObliviousBodyArray", "ObliviousBound", "ObliviousFiles",
                "ObliviousGroup", "ObliviousJson", "ObliviousRecordGroup",
                "ObliviousSpecials", "ObliviousText", "ObliviousValues", "OptionalArrays", "OptionalBodyArray",
                "OptionalItem", "OptionalNumber", "OptionalSpecials", "OptionalStructBody", "OptionalTags",
                "PagedList", "Polymorphic", "PricedValue", "PrimitiveBody", "QueryArray", "QueryValues", "RawBodies",
                "Result", "RouteOrQuery", "RouteValue", "Specials", "Streaming", "StringArrays", "StructBody", "Text",
                "TextAsync", "TextValue", "TwoArrays", "TypedArrays", "TypedResult", "Untyped", "UntypedAsync",
                "Upload", "UploadAll", "UploadAttributed", "UploadMany", "UploadNamed", "UploadOptional",
                "ValidatedKeys", "ValidatedLedger", "ValidatedPoints", "ValidatedTags", "DynamicBody",
                "GroupedDynamic",
            ],
            ignoreOrder: true);
        run.Sources[GeneratorRunner.ValidationHintName].ShouldMatch(
            @"internal sealed class EndpointValidation\(\s*ParameterValidator\[\] validators,\s*"
            + @"global::FluentEndpoints\.Validation\.ValidationLimits limits\)");
        run.Sources[GeneratorRunner.ValidationHintName].ShouldMatch(
            @"await validator\.ValidateAsync\(\s*value,\s*httpContext\.RequestServices,\s*limits,\s*"
            + @"httpContext\.RequestAborted\);");
        run.Sources[GeneratorRunner.ValidationHintName].ShouldContain("internal static class ErrorKeys");
        GeneratorRunner.Handler(run, "Untyped")
            .ShouldContain("ValueTask.FromResult<object?>((object?)endpoint.Handle())");
        GeneratorRunner.Handler(run, "Untyped")
            .ShouldContain("WriteObjectAsync(httpContext, (object?)endpoint.Handle(), ");
        GeneratorRunner.Handler(run, "UntypedAsync")
            .ShouldContain("return (object?)await EndpointTask.NotNull(endpoint.Handle());");
        GeneratorRunner.Handler(run, "UntypedAsync").ShouldMatch(
            @"var value = await EndpointTask\.NotNull\(endpoint\.Handle\(\)\);\s*"
            + @"await \S+\.WriteObjectAsync\(httpContext, \(object\?\)value, responseTypeInfo\);");
        GeneratorRunner.Handler(run, "DtoAsync").ShouldMatch(
            @"var value = await EndpointTask\.NotNull\(endpoint\.Handle\(\)\);\s*"
            + @"await \S+\.WriteJsonAsync\(httpContext, value, responseTypeInfo\);");
        GeneratorRunner.Handler(run, "DtoValue").ShouldMatch(
            @"var value = await endpoint\.Handle\(\);\s*"
            + @"await \S+\.WriteJsonAsync\(httpContext, value, responseTypeInfo\);");
        GeneratorRunner.Handler(run, "NothingValue").ShouldMatch(@"await endpoint\.Handle\(\);\s*return;");
        Regex.Count(GeneratorRunner.Handler(run, "NullTask"), @"EndpointTask\.NotNull\(endpoint\.Handle\(\)\)")
            .ShouldBe(2);
        Regex.Count(GeneratorRunner.Handler(run, "NullDtoTask"), @"EndpointTask\.NotNull\(endpoint\.Handle\(\)\)")
            .ShouldBe(2);
        Regex.Count(GeneratorRunner.Handler(run, "NullResultTask"), @"EndpointTask\.NotNull\(endpoint\.Handle\(\)\)")
            .ShouldBe(2);
        GeneratorRunner.Handler(run, "NullResult").ShouldNotContain("EndpointTask.NotNull");
        GeneratorRunner.Handler(run, "DynamicBody").ShouldNotContain("dynamic", Case.Sensitive);
        GeneratorRunner.Handler(run, "GroupedDynamic").ShouldNotContain("dynamic", Case.Sensitive);
        GeneratorRunner.Handler(run, "Specials").ShouldNotContain("RequestBinder");
        GeneratorRunner.Handler(run, "Specials").ShouldNotContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "MixedSpecials").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "CreateItem").ShouldContain("RequestBody.ReadAsync");
        GeneratorRunner.Handler(run, "CreateItem").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "Specials").ShouldNotContain("RequestBody");
        GeneratorRunner.Handler(run, "QueryValues").ShouldNotContain("RequestBody");
        GeneratorRunner.Handler(run, "Upload").ShouldContain("RequestForm.ReadFilesAsync");
        GeneratorRunner.Handler(run, "Upload").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "UploadMany").ShouldContain("ValidationProblem()");
        Regex.Count(GeneratorRunner.Handler(run, "UploadAll"), "RequestForm.ReadFilesAsync").ShouldBe(1);
        GeneratorRunner.Handler(run, "FormAndArray").ShouldNotContain("InvokeBody");
        GeneratorRunner.Handler(run, "Specials").ShouldNotContain("RequestForm");
        GeneratorRunner.Handler(run, "QueryValues").ShouldNotContain("RequestForm");
        GeneratorRunner.Handler(run, "GroupedSearch").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "GroupedSearch").ShouldContain("GetConstructor(");
        GeneratorRunner.Handler(run, "GroupedSearch").ShouldNotContain("RequestBody");
        GeneratorRunner.Handler(run, "GroupedSearch").ShouldNotContain("RequestForm");
        GeneratorRunner.Handler(run, "GroupedFilter").ShouldNotContain("GetConstructor(");
        GeneratorRunner.Handler(run, "GroupedUpdate").ShouldContain("RequestBody.ReadAsync");
        GeneratorRunner.Handler(run, "GroupedSpecial")
            .Split("Task Invoke(")[1]
            .ShouldNotContain("RequestBinder");
        GeneratorRunner.Handler(run, "GroupedSpecial").ShouldNotContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "GroupedTagsPost").ShouldContain("InvokeBody");
        GeneratorRunner.Handler(run, "GroupedTagsGet").ShouldContain("InvokeBody");
        Regex.Count(GeneratorRunner.Handler(run, "GroupedFiles"), "RequestForm.ReadFilesAsync").ShouldBe(1);
        GeneratorRunner.Handler(run, "GroupedFiles").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "GroupedList")
            .Split("CreateRequestDelegate(")[^1]
            .ShouldNotContain("GetProperty");
        GeneratorRunner.Handler(run, "BindContext").ShouldContain(
            "var p0 = binder.Required(await binder.BindAsync<global::TestApp.Endpoints.BoundContext>("
            + "info0), \"bound\");");
        GeneratorRunner.Handler(run, "BindContext").ShouldContain(
            "var p1 = await binder.BindAsync<global::TestApp.Endpoints.BoundContext>(info1);");
        GeneratorRunner.Handler(run, "BindContext")
            .Split("CreateRequestDelegate(")[^1]
            .ShouldContain("var info0 = HandleMethod.GetParameters()[0];");
        GeneratorRunner.Handler(run, "BindHidden").ShouldContain(
            "await binder.BindAsync<global::TestApp.Endpoints.BoundHidden>(info1)");
        GeneratorRunner.Handler(run, "BindHidden")
            .Split("CreateRequestDelegate(")[^1]
            .ShouldContain("var info1 = HandleMethod.GetParameters()[1];");
        GeneratorRunner.Handler(run, "BindInherited").ShouldContain(
            "await binder.BindAsync<global::TestApp.Endpoints.BoundDerived>(info0)");
        GeneratorRunner.Handler(run, "BindInherited").ShouldContain(
            "var p1 = binder.Required(await binder.BindAsync<global::TestApp.Endpoints.BoundGeneric<string?>>("
            + "info1), \"generic\");");
        GeneratorRunner.Handler(run, "BindInherited").ShouldContain(
            "var p2 = await binder.BindAsync<global::TestApp.Endpoints.BoundGeneric<string?>>("
            + "info2);");
        GeneratorRunner.Handler(run, "BindContext").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "BindOptional").ShouldContain("ValidationProblem()");
        GeneratorRunner.Handler(run, "BindOptional")
            .Split("Task Invoke(")[1]
            .ShouldNotContain("TryWriteErrorsAsync");
        Regex.Count(
                GeneratorRunner.Handler(run, "BindWithArray"),
                @"BindAsync<global::TestApp\.Endpoints\.BoundContext>")
            .ShouldBe(2);
        GeneratorRunner.Handler(run, "BindWithArray").ShouldContain("InvokeBody");
        GeneratorRunner.Handler(run, "BindWithBody").ShouldMatch(@"(?s)BindAsync<.*>\(.*\).*RequestBody\.ReadAsync");
        GeneratorRunner.Handler(run, "BindWithFile")
            .ShouldMatch(@"(?s)BindAsync<.*>\(.*\).*RequestForm\.ReadFilesAsync");
        GeneratorRunner.Handler(run, "BindPrivate").ShouldContain("RequestBody.ReadAsync");
        GeneratorRunner.Handler(run, "BindPrivate").ShouldNotContain("BoundPrivate.BindAsync");
        GeneratorRunner.Handler(run, "BindGroups")
            .Split("CreateRequestDelegate(")[^1]
            .ShouldContain("new PropertyParameterInfo(");
        GeneratorRunner.Handler(run, "BindNames").ShouldContain("BindAsync<global::TestApp.Endpoints.BoundContext>");
    }

    [Fact]
    public async Task Derived_And_Nullable_Types_Are_Not_Special()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.IO;
            using System.Threading;
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed class DerivedStream : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/derived/stream");

                public string Handle(MemoryStream stream) => "";
            }

            sealed class DerivedContext : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/derived/context");

                public string Handle(DefaultHttpContext context) => "";
            }

            sealed class NullableToken : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nullable/token");

                public string Handle(CancellationToken? token) => "";
            }
            """);

        foreach (var endpoint in new[] { "DerivedStream", "DerivedContext", "NullableToken" })
        {
            GeneratorRunner.Handler(run, endpoint).ShouldNotMatch(@"var p\d+ = httpContext(\.\w+)*;");
        }
    }

    [Fact]
    public async Task Nested_Type_With_A_Special_Name_Is_Not_Special()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using FluentEndpoints;
            using Microsoft.AspNetCore.Http;

            namespace TestApp.Endpoints;

            sealed class NestedContext : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nested/context");

                public string Handle(Lookalike.HttpContext context) => "";
            }

            sealed class GenericNestedContext : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/nested/generic-context");

                public string Handle(Microsoft.AspNetCore.Http<int>.HttpContext context) => "";
            }
            """,
            """
            namespace Microsoft.AspNetCore.Http;

            static class Lookalike
            {
                public sealed class HttpContext;
            }
            """,
            """
            namespace Microsoft.AspNetCore;

            static class Http<T>
            {
                public sealed class HttpContext;
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();

        foreach (var endpoint in new[] { "NestedContext", "GenericNestedContext" })
        {
            GeneratorRunner.Handler(run, endpoint).ShouldNotMatch(@"var p\d+ = httpContext(\.\w+)*;");
            GeneratorRunner.Handler(run, endpoint).ShouldContain("RequestBody.ReadAsync");
        }
    }

    [Fact]
    public async Task Endpoint_File_Imports_Framework_Namespaces_Inside_The_Generated_Namespace()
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

        run.Sources[GeneratorRunner.EndpointHintName("TestApp.Endpoints.Ping")].ReplaceLineEndings().ShouldStartWith(
            $$"""
            // <auto-generated />
            #pragma warning disable CS0612, CS0618
            #nullable enable

            namespace FluentEndpoints.Generated;

            using global::System;
            using global::System.CodeDom.Compiler;
            using global::System.Collections.Generic;
            using global::System.Reflection;
            using global::System.Threading.Tasks;
            using global::Microsoft.AspNetCore.Http;
            using global::Microsoft.AspNetCore.Routing;
            using global::Microsoft.Extensions.DependencyInjection;
            using Endpoint = global::TestApp.Endpoints.Ping;

            internal static partial class Assembly_TestApp
            {
                internal static void Map_TestApp_Endpoints_Ping(IEndpointRouteBuilder routes)
                    => EndpointHandler.Map(routes);
            }

            [GeneratedCode("FluentEndpoints.Generators", "{{typeof(ExtensionsGenerator).Assembly.GetName().Version}}")]
            file static class EndpointHandler
            {
                private static readonly MethodInfo HandleMethod
                    = typeof(Endpoint).GetMethod(nameof(Endpoint.Handle), EndpointBuilder.HandleFlags)!;
            """.ReplaceLineEndings(),
            Case.Sensitive);
    }

    [Fact]
    public async Task Obsolete_User_Code_Adds_No_Warnings()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System;
            using FluentEndpoints;
            using FluentEndpoints.Validation;

            namespace TestApp;

            [Obsolete]
            sealed record OldDto(string Name);

            [Obsolete]
            sealed class Old : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/old");

                [Obsolete("use New")]
                public string Handle(OldDto dto) => dto.Name;
            }

            [Obsolete]
            sealed class OldDtoValidator : Validator<OldDto>
            {
                public OldDtoValidator() => RuleFor(x => x.Name).NotEmpty();
            }
            """);

        run.CompilationDiagnostics
            .Where(diagnostic => diagnostic.Location.SourceTree?.FilePath is not (null or ""))
            .ShouldBeEmpty();
        run.Sources.Values.ShouldNotBeEmpty();
        run.Sources.Values.ShouldAllBe(source => source.Contains("#pragma warning disable CS0612, CS0618"));
    }

    [Fact]
    public async Task Await_Segments_And_Members_Compile()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            using System.Collections.Generic;
            using System.Reflection;
            using System.Threading.Tasks;
            using FluentEndpoints;
            using FluentEndpoints.Validation;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            namespace TestApp.await;

            sealed record Dto(string Name);

            sealed class @await
            {
                public sealed record Item(string Name);
            }

            enum Color { Red, Green }

            struct Point
            {
                public int X { get; set; }
            }

            sealed class Binder : IBindableFromHttpContext<Binder>
            {
                public static ValueTask<Binder?> BindAsync(HttpContext context, ParameterInfo parameter)
                    => new((Binder?)null);
            }

            sealed class DtoValidator : Validator<Dto>
            {
                public DtoValidator() => RuleFor(x => x.Name).NotEmpty();
            }

            sealed class Group
            {
                [FromQuery]
                public int Page { get; set; }

                [FromHeader(Name = "X-Tenant")]
                public string? Tenant { get; set; }

                [FromQuery]
                public int @await { get; set; }
            }

            sealed class Post : IEndpoint
            {
                public static void Map(IEndpointBuilder builder)
                    => builder
                        .MapPost("/post")
                        .AddEndpointFilter((context, next) => next(context));

                public Task<Dto> Handle(Dto dto, Color color, [AsParameters] Group group, Binder binder)
                    => Task.FromResult(dto);
            }

            sealed class PostPoint : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/point");

                public Task<Point> Handle(Point point, Color? color) => Task.FromResult(point);
            }

            sealed class PostMany : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/many");

                public Task<List<Dto>> Handle(List<Dto> dtos) => Task.FromResult(dtos);
            }

            sealed class PostItem : IEndpoint
            {
                public static void Map(IEndpointBuilder builder) => builder.MapPost("/item");

                public Task<@await.Item> Handle(@await.Item item) => Task.FromResult(item);
            }
            """,
            """
            using Microsoft.AspNetCore.Routing;

            namespace TestApp;

            static class Routes
            {
                public static void MapAwait(IEndpointRouteBuilder routes)
                {
                    routes.MapFluentEndpoints(x => x.@await);
                }
            }
            """);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Generated_Code_Binds_Framework_Types_When_User_Types_Share_Their_Names()
    {
        var lookalikes = """
            sealed class HttpContext;
            sealed class Results;
            sealed class Task;
            sealed class ValueTask;
            sealed class MethodInfo;
            sealed class StringValues;
            sealed class IEndpointRouteBuilder;
            sealed class EndpointFilterInvocationContext;
            sealed class GeneratedCodeAttribute;
            """;

        var run = await GeneratorRunner.RunAsync(
            $"""
            global using RequestDelegateFactoryOptions = System.Object;

            {lookalikes}
            """,
            $"""
            namespace FluentEndpoints;

            {lookalikes}
            """,
            ValidatedEndpoint);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.PlaceOrder"));
        run.Sources.ShouldContainKey(GeneratorRunner.ValidationHintName);
    }

    [Fact]
    public async Task Runtime_Helpers_Bind_When_An_Imported_Namespace_Declares_Their_Names()
    {
        var run = await GeneratorRunner.RunAsync(
        [
            .. SupportedShapes.Sources,
            SupportedShapes.Validators,
            """
            namespace System.CodeDom.Compiler;

            sealed class EndpointBuilder;
            sealed class RequestBody;
            sealed class JsonBody<T>;
            sealed class EndpointJson;
            sealed class RequestForm;
            sealed class RequestErrors;
            sealed class RequestBinder;
            sealed class EndpointMetadata;
            sealed class PropertyParameterInfo;
            sealed class ParameterBindingMetadata;
            sealed class EndpointFilters;
            sealed class ResponseWriter;
            sealed class ErrorKeyMap;
            sealed class ErrorKeyMember;
            sealed class ValidatorMetadata;
            sealed class Validator<T>;
            sealed class IValidator<T>;
            """,
        ]);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Generated_Usings_Ignore_User_Namespaces_With_Imported_Names()
    {
        var run = await GeneratorRunner.RunAsync(
            """
            namespace FluentEndpoints.System
            {
                sealed class Marker;
            }

            namespace FluentEndpoints.Microsoft
            {
                sealed class Marker;
            }

            namespace FluentEndpoints.FluentEndpoints
            {
                sealed class Marker;
            }

            namespace Microsoft.Extensions.DependencyInjection.Microsoft
            {
                sealed class Marker;
            }
            """,
            ValidatedEndpoint);

        run.AnalyzerDiagnostics.ShouldBeEmpty();
        run.CompilationDiagnostics.ShouldBeEmpty();
        run.Sources.ShouldContainKey(GeneratorRunner.EndpointHintName("TestApp.Endpoints.PlaceOrder"));
        run.Sources.ShouldContainKey(GeneratorRunner.ValidationHintName);
        run.Sources.ShouldContainKey(GeneratorRunner.RegistrationHintName);
    }

    private const string ValidatedEndpoint =
        """
        using FluentEndpoints;
        using FluentEndpoints.Validation;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;

        namespace TestApp.Endpoints;

        sealed record Order(string Name);

        sealed class OrderValidator : Validator<Order>
        {
            public OrderValidator() => RuleFor(x => x.Name).NotEmpty();
        }

        sealed class PlaceOrder : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapPost("/orders/{id}")
                    .AddEndpointFilter((context, next) => next(context));

            public string Handle(
                int id,
                string? note,
                [FromQuery] Microsoft.Extensions.Primitives.StringValues tags,
                Order order) => order.Name;
        }
        """;
}
