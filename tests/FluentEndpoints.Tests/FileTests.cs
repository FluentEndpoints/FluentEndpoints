using System.Net;
using System.Text;
using FluentEndpoints.Tests.Endpoints.Faulty.FormAndBody;
using FluentEndpoints.Tests.Endpoints.Files;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class FileTests(EndpointApps apps)
{
    [Fact]
    public async Task File_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/upload", ("file", "a.txt", "hello")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a.txt:5");
    }

    [Fact]
    public async Task Files_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form(
            "/files/many",
            ("first", "a.txt", "hello"),
            ("second", "b.txt", "hi")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("2:a.txt,b.txt");
    }

    [Fact]
    public async Task Empty_Collection_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/many"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("0:");
    }

    [Fact]
    public async Task Named_File_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/named", ("doc", "a.txt", "hello")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("doc:a.txt:5");
    }

    [Fact]
    public async Task Optional_File_May_Be_Missing_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/optional"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task Optional_File_Binds_A_Present_File_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/optional", ("file", "a.txt", "hello")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a.txt:5");
    }

    [Fact]
    public async Task Oblivious_File_Is_Optional_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/oblivious"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task File_Files_And_Route_Value_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form(
            "/files/all/7",
            ("file", "a.txt", "hello"),
            ("other", "b.txt", "hi")));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("7:a.txt:2");
    }

    [Fact]
    public async Task Non_Form_Content_Answers_415_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/files/upload")
        {
            Content = new StringContent("hello", Encoding.UTF8, "text/plain"),
        });

        exchange.ShouldMatch(HttpStatusCode.UnsupportedMediaType);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("text/plain", true, 415, "")]
    [InlineData(null, true, 415, "")]
    [InlineData("text/plain", false, 400, "")]
    [InlineData("multipart/form-data; boundary=x", true, 200, "a.txt:5")]
    public async Task Request_Delegate_Checks_The_Request_Like_Rdf(
        string? contentType,
        bool canHaveBody,
        int status,
        string body)
    {
        var generated = await InvokeAsync(apps.Generated, contentType, canHaveBody);
        var rdf = await InvokeAsync(apps.Rdf, contentType, canHaveBody);

        rdf.ShouldBe((status, body));
        generated.ShouldBe(rdf);
    }

    [Fact]
    public async Task Missing_Antiforgery_Token_Answers_400_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/protected", ("file", "a.txt", "hello")));

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Valid_Antiforgery_Token_Binds_Like_Rdf()
    {
        var exchange = new Exchange(
            await apps.Generated.SendAsync(WithToken(apps.Generated)),
            await apps.Rdf.SendAsync(WithToken(apps.Rdf)));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("a.txt:5");
    }

    [Fact]
    public async Task Form_Without_A_Boundary_Answers_400_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Post, "/files/upload")
        {
            Content = new StringContent("hello", Encoding.UTF8, "multipart/form-data"),
        });

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Oversized_Form_Answers_413_Like_Rdf()
    {
        var exchange = await SendWithFailingBodyAsync(
            new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge));

        exchange.ShouldMatch(HttpStatusCode.RequestEntityTooLarge);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unreadable_Form_Answers_400_Like_Rdf()
    {
        var exchange = await SendWithFailingBodyAsync(new IOException("The client went away."));

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Missing_File_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/upload"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["file"] = ["'file' is required."] });
    }

    [Fact]
    public async Task Missing_Named_File_Is_Keyed_By_Its_Form_Name()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/named", ("file", "a.txt", "hello")));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["doc"] = ["'doc' is required."] });
    }

    [Fact]
    public async Task Missing_File_And_Invalid_Value_Are_Reported_Together()
    {
        var exchange = await apps.SendAsync(() => Requests.Form("/files/all/abc"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["id"] = ["The value 'abc' is not valid for 'id'."],
                ["file"] = ["'file' is required."],
            });
    }

    [Fact]
    public async Task Form_And_Body_Fail_When_Endpoints_Are_Built()
    {
        var generated = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.FormAndBody),
            builder => builder.Services.AddFluentEndpoints()));

        generated.Message.ShouldContain("'file'");
        generated.Message.ShouldContain("'ids'");
        await Should.ThrowAsync<InvalidOperationException>(
            () => TestApp.StartAsync(routes => routes.MapWithRdf(
                typeof(PostWithFormAndIds).Assembly,
                type => type == typeof(PostWithFormAndIds))));
    }

    [Fact]
    public void File_Metadata_Lists_The_Accepted_Type_And_Requires_Antiforgery()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Protected)));

        shape.ShouldBe(
        [
            MetadataShape.ValidationProblem,
            "parameter file tryParse=False bindAsync=False optional=False",
            "accepts IFormFile multipart/form-data optional=False",
            "antiforgery True",
            "produces 200 String text/plain",
        ]);
    }

    [Theory]
    [InlineData(nameof(Upload))]
    [InlineData(nameof(UploadMany))]
    [InlineData(nameof(UploadOptional))]
    public void Endpoints_With_Files_Declare_A_Validation_Problem(string endpoint)
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(endpoint));

        shape.ShouldContain(MetadataShape.ValidationProblem);
    }

    [Theory]
    [InlineData(nameof(Upload))]
    [InlineData(nameof(UploadMany))]
    [InlineData(nameof(UploadNamed))]
    [InlineData(nameof(UploadOptional))]
    [InlineData(nameof(ObliviousUpload))]
    [InlineData(nameof(UploadAll))]
    [InlineData(nameof(Protected))]
    public void File_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    private static async Task<(int Status, string Body)> InvokeAsync(
        TestApp app,
        string? contentType,
        bool canHaveBody)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Features.Set<IHttpRequestBodyDetectionFeature>(new BodyDetection(canHaveBody));
        context.Request.Method = HttpMethods.Post;
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream(
            Encoding.UTF8.GetBytes(
                "--x\r\n"
                + "Content-Disposition: form-data; name=\"file\"; filename=\"a.txt\"\r\n\r\n"
                + "hello\r\n"
                + "--x--\r\n"));
        context.Response.Body = new MemoryStream();

        await app.Endpoint(nameof(Upload)).RequestDelegate!(context);

        context.Response.Body.Position = 0;

        return (
            context.Response.StatusCode,
            await new StreamReader(context.Response.Body).ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    private static HttpRequestMessage WithToken(TestApp app)
    {
        var context = new DefaultHttpContext();
        var tokens = app.Services
            .GetRequiredService<IAntiforgery>()
            .GetAndStoreTokens(context);
        var request = Requests.Form("/files/protected", ("file", "a.txt", "hello"));
        request.Headers.Add("Cookie", context.Response.Headers.SetCookie.ToString().Split(';')[0]);
        request.Headers.Add(tokens.HeaderName!, tokens.RequestToken);

        return request;
    }

    private static Task<Exchange> SendWithFailingBodyAsync(Exception failure)
        => FailingBody.SendAsync(failure, () => Requests.Form("/files/upload", ("file", "a.txt", "hello")));
}

file sealed class BodyDetection(bool canHaveBody) : IHttpRequestBodyDetectionFeature
{
    public bool CanHaveBody => canHaveBody;
}
