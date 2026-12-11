using System.IO.Pipelines;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentEndpoints.Tests.Endpoints.Body;
using FluentEndpoints.Tests.Endpoints.Faulty.InferredBody;
using FluentEndpoints.Tests.Endpoints.Faulty.TwoBodies;
using FluentEndpoints.Tests.Endpoints.Validated;
using FluentEndpoints.Tests.Harness;
using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class BodyTests(EndpointApps apps)
{
    [Fact]
    public async Task Body_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/items",
            """{"name":"a","quantity":2}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a:2");
    }

    [Fact]
    public async Task Explicit_Body_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/explicit",
            """{"name":"b","quantity":3}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("b:3");
    }

    [Fact]
    public async Task Body_Is_Echoed_As_Json_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/echo",
            """{"name":"f","quantity":7}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.ContentType.ShouldBe("application/json; charset=utf-8");
        exchange.Rdf.Body.ShouldBe("""{"name":"f","quantity":7}""");
    }

    [Fact]
    public async Task Explicit_Body_Binds_On_Get_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/body/explicit-get")
        {
            Content = new StringContent("""{"name":"g","quantity":1}""", Encoding.UTF8, "application/json"),
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("g:1");
    }

    [Fact]
    public async Task Optional_Body_Binds_A_Present_Body_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/optional",
            """{"name":"c","quantity":4}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("c:4");
    }

    [Fact]
    public async Task Optional_Body_Accepts_An_Empty_Request_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/optional"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task Allowed_Empty_Body_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/allow-empty"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("empty");
    }

    [Fact]
    public async Task Oblivious_Body_Is_Optional_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/oblivious"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task Missing_Body_Binds_The_Declared_Default_Of_A_String_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/defaulted-text"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("x");
    }

    [Fact]
    public async Task Null_Body_Binds_The_Declared_Default_Of_A_String_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/defaulted-text", "null"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("x");
    }

    [Fact]
    public async Task Null_Body_Binds_The_Declared_Default_Of_A_Nullable_Number_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/defaulted-number", "null"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("v5");
    }

    [Fact]
    public async Task Missing_Body_Binds_Zero_Instead_Of_The_Declared_Default_Of_A_Nullable_Number_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/defaulted-number"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("v0");
    }

    [Fact]
    public async Task Missing_Body_Binds_Zero_To_A_Nullable_Number_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/optional-number"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("v0");
    }

    [Fact]
    public async Task Null_Body_Binds_Null_To_A_Nullable_Number_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/optional-number", "null"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("vnull");
    }

    [Fact]
    public async Task Missing_Body_Binds_The_Default_Struct_To_A_Nullable_Struct_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/optional-pair"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("0,0");
    }

    [Fact]
    public async Task Null_Body_Binds_Null_To_A_Nullable_Struct_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/optional-pair", "null"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("null");
    }

    [Fact]
    public async Task Missing_Body_Ignores_The_Declared_Default_Of_A_Number_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/defaulted-count"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("v0");
    }

    [Fact]
    public async Task Null_Body_Binds_The_Declared_Default_Of_A_Nullable_Enum_Where_Rdf_Throws()
    {
        var reply = await apps.Generated.SendAsync(Requests.Json(HttpMethod.Post, "/body/defaulted-color", "null"));

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("Blue");
        await Should.ThrowAsync<InvalidCastException>(
            () => apps.Rdf.SendAsync(Requests.Json(HttpMethod.Post, "/body/defaulted-color", "null")));
    }

    [Fact]
    public async Task Wrong_Content_Type_Answers_415_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/items")
        {
            Content = new StringContent("""{"name":"a","quantity":2}""", Encoding.UTF8, "text/plain"),
        });

        exchange.ShouldMatch(HttpStatusCode.UnsupportedMediaType);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("text/plain", 415, "")]
    [InlineData(null, 415, "")]
    [InlineData("application/json; charset=utf-8", 200, "a:2")]
    [InlineData("application/vnd.x+json", 200, "a:2")]
    public async Task Request_Delegate_Checks_The_Content_Type_Like_Rdf(string? contentType, int status, string body)
    {
        var generated = await InvokeAsync(apps.Generated, contentType);
        var rdf = await InvokeAsync(apps.Rdf, contentType);

        rdf.ShouldBe((status, body));
        generated.ShouldBe(rdf);
    }

    [Theory]
    [InlineData("application/json; charset=utf-8")]
    [InlineData("application/vnd.x+json")]
    public async Task Json_Content_Types_With_Charset_Or_Suffix_Are_Read(string contentType)
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/items")
        {
            Content = new StringContent("""{"name":"d","quantity":5}""")
            {
                Headers = { ContentType = MediaTypeHeaderValue.Parse(contentType) },
            },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("d:5");
    }

    [Theory]
    [InlineData("application/json; charset=bogus")]
    [InlineData("application/json; charset=utf-7")]
    [InlineData("application/json; charset=\"\"")]
    [InlineData("application/json; charset=")]
    [InlineData("application/vnd.x+json; charset=bogus")]
    public async Task Unusable_Charset_Answers_415_Where_Rdf_Throws(string contentType)
    {
        var generated = await InvokeAsync(apps.Generated, contentType);

        generated.ShouldBe((415, ""));
        await Should.ThrowAsync<InvalidOperationException>(() => InvokeAsync(apps.Rdf, contentType));
    }

    [Fact]
    public async Task Body_Is_Read_Through_The_Body_Reader()
    {
        await using var scope = apps.Generated.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var unreadable = new MemoryStream();
        unreadable.Dispose();
        context.Features.Set<IHttpRequestBodyDetectionFeature>(new BodyDetection());
        context.Features.Set<IRequestBodyPipeFeature>(new BodyPipe("""{"name":"a","quantity":2}"""u8.ToArray()));
        context.Request.Method = HttpMethods.Post;
        context.Request.ContentType = "application/json";
        context.Request.Body = unreadable;
        context.Response.Body = new MemoryStream();

        await apps.Generated.Endpoint(nameof(CreateItem)).RequestDelegate!(context);

        context.Response.Body.Position = 0;
        context.Response.StatusCode.ShouldBe(200);
        (await new StreamReader(context.Response.Body).ReadToEndAsync(TestContext.Current.CancellationToken))
            .ShouldBe("a:2");
    }

    [Theory]
    [InlineData("APPLICATION/JSON")]
    [InlineData("Application/Json; Charset=UTF-8")]
    [InlineData("application/json;charset=utf-8")]
    [InlineData("application/problem+json; charset=utf-8")]
    public async Task Json_Content_Types_Match_Rdf(string contentType)
    {
        var exchange = await apps.SendAsync(() =>
        {
            var content = new ByteArrayContent("""{"name":"a","quantity":2}"""u8.ToArray());
            content.Headers.TryAddWithoutValidation("Content-Type", contentType);

            return new HttpRequestMessage(HttpMethod.Post, "/body/items") { Content = content };
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a:2");
    }

    [Theory]
    [InlineData("application/json; charset=\"utf-8\"")]
    [InlineData("application/json; charset=\"iso-8859-1\"")]
    public async Task Quoted_Charset_Is_Read_Where_Rdf_Throws(string contentType)
    {
        var generated = await InvokeAsync(apps.Generated, contentType);

        generated.ShouldBe((200, "a:2"));
        await Should.ThrowAsync<InvalidOperationException>(() => InvokeAsync(apps.Rdf, contentType));
    }

    [Theory]
    [InlineData("application/json; charset=UTF-8", "utf-8")]
    [InlineData("application/json; charset=iso-8859-1", "iso-8859-1")]
    [InlineData("application/json; charset=utf-16", "utf-16")]
    [InlineData("application/json; charset", "utf-8")]
    [InlineData("application/json; charset=unicode-1-1-utf-8", "utf-8")]
    public async Task Known_Charsets_Are_Read_Like_Rdf(string contentType, string encoding)
    {
        var exchange = await apps.SendAsync(() =>
        {
            var content = new ByteArrayContent(
                Encoding.GetEncoding(encoding).GetBytes("""{"name":"a","quantity":2}"""));
            content.Headers.TryAddWithoutValidation("Content-Type", contentType);

            return new HttpRequestMessage(HttpMethod.Post, "/body/items") { Content = content };
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a:2");
    }

    [Fact]
    public async Task Body_And_Route_Values_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Put,
            "/body/items/7?note=n",
            """{"name":"e","quantity":6}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("7:e:6:n");
    }

    [Fact]
    public async Task Unattributed_Array_Binds_From_The_Body_On_Post_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/ids", "[1,2,3]"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("[1,2,3]");
    }

    [Fact]
    public async Task Oversized_Body_Answers_413_Like_Rdf()
    {
        var exchange = await SendWithFailingBodyAsync(
            new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge));

        exchange.ShouldMatch(HttpStatusCode.RequestEntityTooLarge);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unreadable_Body_Answers_400_Like_Rdf()
    {
        var exchange = await SendWithFailingBodyAsync(new IOException("The client went away."));

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Missing_Body_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/items"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { [""] = ["A request body is required."] });
    }

    [Fact]
    public async Task Null_Body_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/items", "null"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { [""] = ["A request body is required."] });
    }

    [Fact]
    public async Task Missing_Array_Body_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/body/ids"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(
            new Dictionary<string, string[]> { [""] = ["A request body is required."] });
    }

    [Fact]
    public async Task Invalid_Json_Value_Is_Keyed_By_Its_Path()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/items",
            """{"name":"a","quantity":"x"}"""));

        var errors = exchange.Generated.Errors();

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        errors.Keys.ShouldBe(["quantity"]);
        errors["quantity"]
            .ShouldHaveSingleItem()
            .ShouldStartWith("The JSON value could not be converted to ");
    }

    [Fact]
    public async Task Invalid_Property_Value_Keeps_The_Serializer_Message()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/body/required-members",
            """{"name":"a","count":"x"}"""));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["count"] = ["The JSON value could not be converted to System.Int32."],
        });
    }

    [Fact]
    public async Task Invalid_Array_Item_Is_Keyed_By_Its_Index()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/ids", """[1,"x"]"""));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["[1]"] = ["The JSON value could not be converted to System.Int32."],
        });
    }

    [Fact]
    public async Task Malformed_Json_Is_A_Body_Level_Error()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/items", "{"));

        var errors = exchange.Generated.Errors();

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        errors.Keys.ShouldBe([""]);
        errors[""]
            .ShouldHaveSingleItem()
            .ShouldNotContain(" Path: ");
    }

    [Fact]
    public async Task Missing_Required_Members_Are_Reported()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/required-members", "{}"));

        var errors = exchange.Generated.Errors();

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        errors.Keys.ShouldBe([""]);
        errors[""]
            .ShouldHaveSingleItem()
            .ShouldContain("missing required properties including: 'name'");
    }

    [Fact]
    public async Task Body_And_Value_Errors_Are_Reported_Together()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Put, "/body/items/abc"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Errors().ShouldBe(new Dictionary<string, string[]>
        {
            ["id"] = ["The value 'abc' is not valid for 'id'."],
            [""] = ["A request body is required."],
        });
    }

    [Fact]
    public async Task Service_Registered_Type_Binds_From_The_Body()
    {
        await using var app = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddSingleton(new Item("di", 1));
            });

        var reply = await app.SendAsync(Requests.Json(
            HttpMethod.Post,
            "/body/items",
            """{"name":"body","quantity":2}"""));

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("body:2");
    }

    [Fact]
    public async Task Inferred_Body_On_Get_Fails_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.InferredBody),
            builder => builder.Services.AddFluentEndpoints()));
        var rdf = await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(GetWithBody).Assembly,
                type => type == typeof(GetWithBody))));

        generated.Message.ShouldBe(
            rdf.Message.Replace(
                "Did you mean to register the \"Body (Inferred)\" parameter(s) as a Service "
                + "or apply the [FromServices] or [FromBody] attribute?",
                "Did you mean to inject the \"Body (Inferred)\" parameter(s) through the endpoint constructor "
                + "or apply the [FromQuery], [FromHeader] or [FromBody] attribute?"));
        generated.Message.ShouldNotContain("[FromServices]");
        generated.Message.ShouldContain("item                | Body (Inferred)");
    }

    [Fact]
    public async Task Several_Bodies_Fail_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.TwoBodies),
            builder => builder.Services.AddFluentEndpoints()));

        generated.Message.ShouldContain("'ids'");
        generated.Message.ShouldContain("'tags'");
        await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(PostWithTwoBodies).Assembly,
                type => type == typeof(PostWithTwoBodies))));
    }

    [Fact]
    public void Body_Metadata_Lists_The_Accepted_Type_And_Disables_Cookie_Redirect()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(CreateItem)));

        shape.ShouldBe(
        [
            MetadataShape.ValidationProblem,
            "accepts Item application/json optional=False",
            "parameter item tryParse=False bindAsync=False optional=False",
            "disable-cookie-redirect",
            "produces 200 String text/plain",
        ]);
    }

    [Theory]
    [InlineData(nameof(CreateItem))]
    [InlineData(nameof(OptionalItem))]
    [InlineData(nameof(BodyArray))]
    public void Endpoints_With_A_Body_Declare_A_Validation_Problem(string endpoint)
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(endpoint));

        shape.ShouldContain(MetadataShape.ValidationProblem);
    }

    [Theory]
    [InlineData(nameof(CreateItem))]
    [InlineData(nameof(EchoItem))]
    [InlineData(nameof(ExplicitItem))]
    [InlineData(nameof(ExplicitGet))]
    [InlineData(nameof(OptionalItem))]
    [InlineData(nameof(AllowEmpty))]
    [InlineData(nameof(RequiredMembers))]
    [InlineData(nameof(ObliviousBody))]
    [InlineData(nameof(ItemWithId))]
    [InlineData(nameof(BodyArray))]
    [InlineData(nameof(GetGrades))]
    [InlineData(nameof(PostGrades))]
    public void Body_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    private static async Task<(int Status, string Body)> InvokeAsync(TestApp app, string? contentType)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Features.Set<IHttpRequestBodyDetectionFeature>(new BodyDetection());
        context.Request.Method = HttpMethods.Post;
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream("""{"name":"a","quantity":2}"""u8.ToArray());
        context.Response.Body = new MemoryStream();

        await app.Endpoint(nameof(CreateItem)).RequestDelegate!(context);

        context.Response.Body.Position = 0;

        return (
            context.Response.StatusCode,
            await new StreamReader(context.Response.Body).ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    private static Task<Exchange> SendWithFailingBodyAsync(Exception failure)
        => FailingBody.SendAsync(
            failure,
            () => Requests.Json(HttpMethod.Post, "/body/items", """{"name":"a","quantity":2}"""));
}

file sealed class BodyDetection : IHttpRequestBodyDetectionFeature
{
    public bool CanHaveBody => true;
}

file sealed class BodyPipe(byte[] body) : IRequestBodyPipeFeature
{
    public PipeReader Reader { get; } = PipeReader.Create(new MemoryStream(body));
}
