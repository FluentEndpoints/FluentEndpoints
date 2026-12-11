using System.Net;
using System.Reflection;
using FluentEndpoints.Tests.Endpoints.Faulty.BodyMembers;
using FluentEndpoints.Tests.Endpoints.Faulty.InferredBodyMember;
using FluentEndpoints.Tests.Endpoints.Faulty.RouteMember;
using FluentEndpoints.Tests.Endpoints.Grouped;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class AsParametersTests(EndpointApps apps)
{
    [Fact]
    public async Task Constructor_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/search/north?page=2&q=pears")
        {
            Headers = { { "X-Tenant", "acme" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("north 2 pears acme");
    }

    [Fact]
    public async Task Optional_Constructor_Member_Binds_Null_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/search/north?page=2")
        {
            Headers = { { "X-Tenant", "acme" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("north 2  acme");
    }

    [Fact]
    public async Task Settable_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/filter?top=5&desc=true"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("5 True");
    }

    [Fact]
    public async Task Body_Member_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Put,
            "/grouped/update/7",
            """{"name":"pen","quantity":3}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("7:pen:3");
    }

    [Fact]
    public async Task Several_Groups_And_Plain_Parameters_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/list/5?page=3&sort=name")
        {
            Headers = { { "X-Desc", "true" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("5 3/20 name True");
    }

    [Fact]
    public async Task Constructor_Defaults_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/list/5"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("5 1/20  ");
    }

    [Fact]
    public async Task Special_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/ambient"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("GET True False");
    }

    [Fact]
    public async Task File_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form(
            "/grouped/submit?note=hi",
            ("doc", "a.txt", "hello"),
            ("other", "b.txt", "hi")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a.txt:2:hi");
    }

    [Fact]
    public async Task Array_Member_Binds_From_The_Body_On_Post_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/grouped/tags", """["a","b"]"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a,b");
    }

    [Fact]
    public async Task Array_Member_Binds_From_The_Query_On_Get_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/tags?tags=a&tags=b"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a,b");
    }

    [Fact]
    public async Task Property_Attributes_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/titled/5?label=hi"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("5 hi");
    }

    [Fact]
    public async Task Parameterless_Constructor_Is_Preferred_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/chosen?limit=3"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("3");
    }

    [Fact]
    public async Task Struct_Constructor_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/ranged?from=1&to=5"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1-5");
    }

    [Fact]
    public async Task Inherited_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(
            HttpMethod.Get,
            "/grouped/inherited?limit=4&label=x&hidden=z&twice=9"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("4 x");
    }

    [Fact]
    public async Task Overridden_Required_Member_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/overridden?page=3"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("3");
    }

    [Fact]
    public async Task Names_Differing_By_Case_Or_Sharing_A_Request_Name_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/mirrored?page=3&size=5"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("3 3/5 3");
    }

    [Fact]
    public async Task Oblivious_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/oblivious?kind=a"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a none");
    }

    [Fact]
    public async Task Metadata_Provider_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/locate?point=1,2&money=3.50&total=4"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1,2 3.50 4");
    }

    [Fact]
    public async Task Guarded_Constructor_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/guarded?name=x"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("x");
    }

    [Fact]
    public async Task Member_Errors_Use_Member_Request_Names()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/search/a?page=x"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["Page"] = ["The value 'x' is not valid for 'Page'."],
                ["X-Tenant"] = ["'X-Tenant' is required."],
            });
    }

    [Fact]
    public async Task Missing_Settable_Member_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/filter?top=5"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["Desc"] = ["'Desc' is required."] });
    }

    [Fact]
    public async Task Missing_Required_Oblivious_Member_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/oblivious"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["Kind"] = ["'Kind' is required."] });
    }

    [Fact]
    public async Task Missing_Body_Member_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Put, "/grouped/update/7"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { [""] = ["A request body is required."] });
    }

    [Fact]
    public async Task Member_And_Body_Errors_Are_Reported_Together()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Put, "/grouped/update/abc"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["Id"] = ["The value 'abc' is not valid for 'Id'."],
                [""] = ["A request body is required."],
            });
    }

    [Fact]
    public async Task Missing_File_Member_Is_Keyed_By_Its_Form_Name()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/grouped/submit"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["doc"] = ["'doc' is required."] });
    }

    [Fact]
    public async Task Nullability_Attributes_On_Members_Leave_Them_Optional_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/annotated?required=a"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a   ");
    }

    [Fact]
    public async Task Nullability_Attributes_On_Members_Make_Them_Required_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/grouped/annotated?label=b"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Constructor_Is_Not_Called_When_A_Member_Fails_To_Bind()
    {
        var generated = await apps.Generated.SendAsync(new(HttpMethod.Get, "/grouped/guarded"));

        generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["Name"] = ["'Name' is required."] });
        await Should.ThrowAsync<ArgumentNullException>(
            () => apps.Rdf.SendAsync(new(HttpMethod.Get, "/grouped/guarded")));
    }

    [Fact]
    public async Task Inferred_Body_Member_On_Get_Fails_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.InferredBodyMember),
            builder => builder.Services.AddFluentEndpoints()));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(GetWithBodyMember).Assembly,
                type => type == typeof(GetWithBodyMember))));

        generated.Message.ShouldBe(
            rdf.Message.Replace(
                "Did you mean to register the \"Body (Inferred)\" parameter(s) as a Service "
                + "or apply the [FromServices] or [FromBody] attribute?",
                "Did you mean to inject the \"Body (Inferred)\" parameter(s) through the endpoint constructor "
                + "or apply the [FromQuery], [FromHeader] or [FromBody] attribute?"));
        generated.Message.ShouldContain("Payload             | Body (Inferred)");
        generated.Message.ShouldContain("group               | As Parameter (Attribute)");
    }

    [Fact]
    public async Task Route_Member_Missing_From_The_Route_Fails_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.RouteMember),
            builder => builder.Services.AddFluentEndpoints()));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(GetWithRouteMember).Assembly,
                type => type == typeof(GetWithRouteMember))));

        generated.Message.ShouldBe(rdf.Message);
        generated.Message.ShouldBe("'Missing' is not a route parameter.");
    }

    [Fact]
    public async Task Several_Body_Members_Fail_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.BodyMembers),
            builder => builder.Services.AddFluentEndpoints()));

        generated.Message.ShouldContain("'Ids'");
        generated.Message.ShouldContain("'Names'");
        await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(PostWithBodyMembers).Assembly,
                type => type == typeof(PostWithBodyMembers))));
    }

    [Fact]
    public void Member_Metadata_Lists_Each_Member_And_Not_The_Group()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Search)));

        shape.ShouldBe(
        [
            MetadataShape.ValidationProblem,
            "parameter Area tryParse=True bindAsync=False optional=False",
            "parameter Page tryParse=True bindAsync=False optional=False",
            "parameter Term tryParse=False bindAsync=False optional=True",
            "parameter Tenant tryParse=False bindAsync=False optional=False",
            "produces 200 String text/plain",
        ]);
    }

    [Theory]
    [InlineData(nameof(Search))]
    [InlineData(nameof(Filter))]
    [InlineData(nameof(Update))]
    [InlineData(nameof(Submit))]
    public void Endpoints_With_Request_Members_Declare_A_Validation_Problem(string endpoint)
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(endpoint));

        shape.ShouldContain(MetadataShape.ValidationProblem);
    }

    [Fact]
    public void Endpoints_With_Only_Special_Members_Do_Not_Declare_A_Validation_Problem()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Ambient)));

        shape.ShouldNotContain(MetadataShape.ValidationProblem);
    }

    [Theory]
    [InlineData(nameof(Search))]
    [InlineData(nameof(Filter))]
    [InlineData(nameof(Update))]
    [InlineData(nameof(Listing))]
    [InlineData(nameof(Ambient))]
    [InlineData(nameof(Locate))]
    [InlineData(nameof(Titled))]
    [InlineData(nameof(Chosen))]
    [InlineData(nameof(Ranged))]
    [InlineData(nameof(Submit))]
    [InlineData(nameof(PostTags))]
    [InlineData(nameof(GetTags))]
    [InlineData(nameof(Guarded))]
    [InlineData(nameof(Inherited))]
    [InlineData(nameof(ObliviousGroup))]
    [InlineData(nameof(Overridden))]
    [InlineData(nameof(Mirrored))]
    [InlineData(nameof(Annotated))]
    public void AsParameters_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    [Theory]
    [InlineData(nameof(Search))]
    [InlineData(nameof(Filter))]
    [InlineData(nameof(Update))]
    [InlineData(nameof(Listing))]
    [InlineData(nameof(Submit))]
    [InlineData(nameof(Locate))]
    [InlineData(nameof(Titled))]
    [InlineData(nameof(Chosen))]
    [InlineData(nameof(Ranged))]
    [InlineData(nameof(Inherited))]
    [InlineData(nameof(ObliviousGroup))]
    [InlineData(nameof(Overridden))]
    [InlineData(nameof(Mirrored))]
    public void Member_Parameter_Infos_Match_Rdf(string endpoint)
    {
        var generated = Describe(apps.Generated.Endpoint(endpoint));
        var rdf = Describe(apps.Rdf.Endpoint(endpoint));

        generated.ShouldBe(rdf);
    }

    [Fact]
    public void Member_Parameter_Infos_Return_Typed_Attribute_Arrays()
    {
        var term = apps.Generated
            .Endpoint(nameof(Search))
            .Metadata
            .OfType<IParameterBindingMetadata>()
            .Single(metadata => metadata.Name == "Term");

        var attributes = term.ParameterInfo.GetCustomAttributes<FromQueryAttribute>();

        attributes
            .Select(attribute => attribute.Name)
            .ShouldBe(["q"]);
    }

    private static IEnumerable<string> Describe(Endpoint endpoint)
        => endpoint.Metadata
            .OfType<IParameterBindingMetadata>()
            .Select(metadata => string.Join(
                " ",
                metadata.Name,
                metadata.ParameterInfo.Name,
                metadata.ParameterInfo.ParameterType.Name,
                metadata.ParameterInfo.Member.DeclaringType!.Name,
                metadata.ParameterInfo.Member.Name,
                metadata.ParameterInfo.Position,
                metadata.ParameterInfo.HasDefaultValue,
                metadata.ParameterInfo.DefaultValue,
                metadata.ParameterInfo.RawDefaultValue,
                metadata.ParameterInfo.MetadataToken,
                metadata.ParameterInfo.IsDefined(typeof(FromQueryAttribute), false),
                metadata.ParameterInfo.IsDefined(typeof(FromHeaderAttribute), false),
                string.Join(
                    ",",
                    metadata.ParameterInfo
                        .GetCustomAttributes()
                        .Select(attribute => attribute.GetType().Name)),
                string.Join(
                    ",",
                    metadata.ParameterInfo
                        .GetCustomAttributes(inherit: true)
                        .Select(attribute => attribute.GetType().Name)),
                string.Join(
                    ",",
                    metadata.ParameterInfo.CustomAttributes.Select(attribute => attribute.AttributeType.Name))));
}
