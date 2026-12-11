using System.Globalization;
using System.Net;
using FluentEndpoints.Tests.Endpoints.GeneratedOnly;
using FluentEndpoints.Tests.Endpoints.Prefixed;
using FluentEndpoints.Tests.Endpoints.Values;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ValueTests(EndpointApps apps)
{
    [Fact]
    public async Task Route_Value_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/route/42"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Query_Values_With_Defaults_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/query?name=a"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Query_Values_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/query?name=a&page=2&size=3&color=Blue&id=8f1c6e0a-4c0b-4b8e-9a0a-1f2e3d4c5b6a&day=2026-01-31"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Named_Values_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/named/x?q=y")
        {
            Headers = { { "X-Tenant", "t" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task IParsable_Types_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/custom?point=1,2&money=3.50"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_Name_Missing_From_The_Route_Binds_From_The_Query()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/either/1?other=2"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Parameters_Named_Like_Generated_Locals_Bind()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/locals?httpContext=a&endpoint=b&errors=c&options=d&services=e"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Oblivious_Reference_Parameters_Are_Optional()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/oblivious"));

        exchange.ShouldMatch(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Nullability_Attributes_Leave_Values_Optional_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/annotated?required=a&number=1&allowed=b"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a 1   b ");
    }

    [Theory]
    [InlineData("/values/annotated?number=1&allowed=b")]
    [InlineData("/values/annotated?required=a&allowed=b")]
    [InlineData("/values/annotated?required=a&number=1")]
    public async Task Nullability_Attributes_Make_Values_Required_Like_Rdf(string uri)
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, uri));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/arrays?ids=1&ids=2&names=a&tags=x&tags=y")
        {
            Headers = { { "X-Codes", "c1, c2" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1,2] [a] 2:x,y [c1,c2]");
    }

    [Fact]
    public async Task Missing_Arrays_Bind_Empty_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/arrays?tags=x"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[] [] 1:x []");
    }

    [Fact]
    public async Task Empty_String_Value_Binds_As_Present_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/arrays?tags="));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[] [] 1: []");
    }

    [Fact]
    public async Task Explicit_Query_Array_Binds_On_Post_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/values/arrays?ids=1&ids=2"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1,2]");
    }

    [Fact]
    public async Task Optional_Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/optional-arrays?ids=1&numbers=2&numbers=&numbers=3&names=a&tags=x&links=http://a.test&links="));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1] [2,null,3] [a] 1:x [http://a.test/,null] 0:");
    }

    [Fact]
    public async Task Missing_Optional_Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/optional-arrays"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[] [] [] : [] 0:");
    }

    [Fact]
    public async Task Nullable_String_Values_With_A_Default_Bind_Empty_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/optional-arrays?tags=x"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[] [] [] 1:x [] 0:");
    }

    [Fact]
    public async Task Oblivious_Array_Elements_Are_Optional()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/oblivious-arrays?links=http://a.test&links=&links=b"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[http://a.test/,null,b]");
    }

    [Fact]
    public async Task Typed_Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/typed-arrays?colors=Red&colors=2&points=1,2&money=3.50"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[Red,Blue] [Point { X = 1, Y = 2 }] [Money { Amount = 3.50 }]");
    }

    [Fact]
    public async Task Header_Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/header-arrays?q=a&q=b")
        {
            Headers = { { "X-Ids", "1, 2" }, { "X-Tags", "t" }, { "X-Opt", "o" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1,2] 1:t 1:o [a,b]");
    }

    [Fact]
    public async Task Missing_Header_Arrays_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/values/header-arrays")
        {
            Headers = { { "X-Tags", "t" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[] 1:t : []");
    }

    [Fact]
    public async Task Values_Parse_With_The_Invariant_Culture()
    {
        await using var generated = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints(),
            UseGermanCulture);
        await using var rdf = await TestApp.StartAsync(
            EndpointApps.MapRdf,
            builder => builder.Services.AddFluentEndpoints(),
            UseGermanCulture);

        var exchange = new Exchange(
            await generated.SendAsync(new(HttpMethod.Get, "/values/price?price=1.5")),
            await rdf.SendAsync(new(HttpMethod.Get, "/values/price?price=1.5")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1.5");
    }

    [Theory]
    [InlineData(nameof(RouteValue))]
    [InlineData(nameof(QueryValues))]
    [InlineData(nameof(NamedValues))]
    [InlineData(nameof(CustomValues))]
    [InlineData(nameof(RouteOrQuery))]
    [InlineData(nameof(LocalNames))]
    [InlineData(nameof(ObliviousValues))]
    [InlineData(nameof(AnnotatedValues))]
    [InlineData(nameof(PricedValue))]
    [InlineData(nameof(HalfDefault))]
    [InlineData(nameof(DatesDefault))]
    [InlineData(nameof(Arrays))]
    [InlineData(nameof(QueryArray))]
    [InlineData(nameof(OptionalArrays))]
    [InlineData(nameof(ObliviousArrays))]
    [InlineData(nameof(TypedArrays))]
    [InlineData(nameof(HeaderArrays))]
    public void Value_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    [Fact]
    public async Task Struct_Default_Binds_Like_Rdf()
    {
        var defaulted = await apps.SendAsync(() => new(HttpMethod.Get, "/values/half"));
        var given = await apps.SendAsync(() => new(HttpMethod.Get, "/values/half?value=1.5"));

        defaulted.ShouldMatch(HttpStatusCode.OK);
        defaulted.Rdf.Body.ShouldBe("0");
        given.ShouldMatch(HttpStatusCode.OK);
        given.Rdf.Body.ShouldBe("1.5");
    }

    [Fact]
    public async Task Date_Defaults_Bind_Like_Rdf()
    {
        var defaulted = await apps.SendAsync(() => new(HttpMethod.Get, "/values/dates"));
        var given = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/values/dates?dt=2024-01-02T03:04:05&dto=2024-01-02T03:04:05%2B03:00&day=2024-02-03"
            + "&time=10:00&span=1.02:03:04&id=8f1c6e0a-4c0b-4b8e-9a0a-1f2e3d4c5b6a"));
        var invalid = await apps.SendAsync(() => new(HttpMethod.Get, "/values/dates?day=x"));

        defaulted.ShouldMatch(HttpStatusCode.OK);
        defaulted.Rdf.Body.ShouldBe(
            "0001-01-01T00:00:00.0000000 Unspecified 0001-01-01T00:00:00.0000000+00:00 0001-01-01 "
            + "00:00:00.0000000 00:00:00 00000000-0000-0000-0000-000000000000");
        given.ShouldMatch(HttpStatusCode.OK);
        given.Rdf.Body.ShouldBe(
            "2024-01-02T03:04:05.0000000 Unspecified 2024-01-02T03:04:05.0000000+03:00 2024-02-03 "
            + "10:00:00.0000000 1.02:03:04 8f1c6e0a-4c0b-4b8e-9a0a-1f2e3d4c5b6a");
        invalid.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        invalid.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Native_Int_Default_Binds_Where_Rdf_Fails_At_Startup()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.GeneratedOnly),
            builder => builder.Services.AddFluentEndpoints());

        var defaulted = await app.SendAsync(new(HttpMethod.Get, "/generated-only/nint"));
        var given = await app.SendAsync(new(HttpMethod.Get, "/generated-only/nint?value=7"));

        defaulted.Status.ShouldBe(HttpStatusCode.OK);
        defaulted.Body.ShouldBe("0");
        given.Body.ShouldBe("7");
        var failure = await Should.ThrowAsync<InvalidCastException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(NativeIntDefault).Assembly,
                type => type == typeof(NativeIntDefault))));
        failure.Message.ShouldContain("'System.Int32' to 'System.IntPtr'");
    }

    [Theory]
    [InlineData("/tenants/7/things?id=9")]
    [InlineData("/tenants/7/things")]
    [InlineData("/tenants/7/explicit?id=9")]
    [InlineData("/tenants/7/explicit")]
    public async Task Route_Parameter_Supplied_By_A_Group_Prefix_Binds_Like_Rdf(string uri)
    {
        await using var generated = await TestApp.StartAsync(
            routes => routes.MapGroup("/tenants/{id}").MapFluentEndpoints(x => x.Prefixed),
            builder => builder.Services.AddFluentEndpoints());
        await using var rdf = await TestApp.StartAsync(
            routes => routes.MapGroup("/tenants/{id}").MapWithRdf(
                typeof(InferredId).Assembly,
                type => type.Namespace == typeof(InferredId).Namespace),
            builder => builder.Services.AddFluentEndpoints());

        var generatedReply = await generated.SendAsync(new(HttpMethod.Get, uri));
        var rdfReply = await rdf.SendAsync(new(HttpMethod.Get, uri));

        generatedReply.ShouldBe(rdfReply);
        generatedReply.Status.ShouldBe(HttpStatusCode.OK);
        generatedReply.Body.ShouldBe("7");
    }

    private static void UseGermanCulture(WebApplication app)
        => app.Use((context, next) =>
        {
            CultureInfo.CurrentCulture = new("de-DE");
            CultureInfo.CurrentUICulture = new("de-DE");
            return next(context);
        });
}
