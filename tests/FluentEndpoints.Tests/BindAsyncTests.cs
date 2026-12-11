using System.Net;
using FluentEndpoints.Tests.Endpoints.Custom;
using FluentEndpoints.Tests.Harness;
using Shouldly;

namespace FluentEndpoints.Tests;

public class BindAsyncTests(EndpointApps apps)
{
    [Fact]
    public async Task Context_Binding_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/paged?page=2"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("page 2");
    }

    [Fact]
    public async Task Parameter_Binding_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/located"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("location Location 0 Handle");
    }

    [Fact]
    public async Task Interface_Binding_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/tenanted")
        {
            Headers = { { "X-Tenant", "acme" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("acme@tenant");
    }

    [Fact]
    public async Task Nullable_Parameter_Binds_A_Value_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/maybe-paged?page=3"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("page 3");
    }

    [Fact]
    public async Task Nullable_Parameter_Binds_Null_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/maybe-paged"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task Oblivious_Reference_Parameters_Are_Optional()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/oblivious-paged"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("none");
    }

    [Fact]
    public async Task Inherited_Method_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/based"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("Shared");
    }

    [Fact]
    public async Task Explicit_Interface_Implementation_Binds_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/concealed"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("Secret");
    }

    [Fact]
    public async Task Non_Public_BindAsync_Is_Ignored_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => Requests.Json(
            HttpMethod.Post,
            "/custom/drafted",
            """{"name":"posted"}"""));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("posted");
    }

    [Fact]
    public async Task Constructor_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/staged?page=4&note=hi")
        {
            Headers = { { "X-Tenant", "acme" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("4 | Location Location -1 Location | acme@Tenant | hi");
    }

    [Fact]
    public async Task Optional_Constructor_Member_Binds_Null_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/staged?page=4"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("4 | Location Location -1 Location |  | ");
    }

    [Fact]
    public async Task Settable_Members_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/furnished?zone=north"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1 | north | Location Location -1 Location");
    }

    [Fact]
    public async Task Optional_Settable_Members_Bind_Null_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/furnished"));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("0 |  | Location Location -1 Location");
    }

    [Fact]
    public async Task A_Binding_May_Read_And_Rewind_The_Body_Like_Rdf()
    {
        const string json = """{"name":"pen","quantity":3}""";

        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/custom/digested", json));

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe($"pen:{json.Length}");
    }

    [Fact]
    public async Task Bindings_Run_Before_The_Body_Is_Read_Like_Rdf()
    {
        var exchange = await FailingBody.SendAsync(
            new IOException("The client went away."),
            () => Requests.Json(HttpMethod.Post, "/custom/beaconed", """{"name":"pen","quantity":3}"""));

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.ContentType.ShouldBe("text/x-bound");
    }

    [Fact]
    public async Task Bindings_Run_Before_The_Form_Is_Read_Like_Rdf()
    {
        var exchange = await FailingBody.SendAsync(
            new IOException("The client went away."),
            () => Requests.Form("/custom/beaconed-upload", ("file", "a.txt", "hello")));

        exchange.ShouldMatch(HttpStatusCode.BadRequest);
        exchange.Rdf.ContentType.ShouldBe("text/x-bound");
    }

    [Theory]
    [InlineData("/custom/ordered/7", HttpStatusCode.OK)]
    [InlineData("/custom/ordered/abc", HttpStatusCode.BadRequest)]
    public async Task Bindings_Run_In_Declaration_Order_Like_Rdf(string uri, HttpStatusCode status)
    {
        var generated = await SendAsync(apps.Generated, uri);
        var rdf = await SendAsync(apps.Rdf, uri);

        rdf.ShouldBe((status, "beta,alpha"));
        generated.ShouldBe(rdf);
    }

    [Fact]
    public async Task Null_From_BindAsync_For_A_Required_Parameter_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/paged"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.ContentType.ShouldBe("application/problem+json");
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["paging"] = ["'paging' is required."] });
    }

    [Fact]
    public async Task Null_From_BindAsync_For_A_Required_Interface_Type_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/tenanted"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["tenant"] = ["'tenant' is required."] });
    }

    [Fact]
    public async Task Null_From_BindAsync_For_A_Required_Member_Answers_A_Validation_Problem()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/staged"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["Paging"] = ["'Paging' is required."] });
    }

    [Fact]
    public async Task Array_Body_And_A_Binding_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() =>
        {
            var request = Requests.Json(HttpMethod.Post, "/custom/tallied", "[1,2,3]");
            request.Headers.Add("X-Tenant", "acme");

            return request;
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("1,2,3 acme@tenant");
    }

    [Fact]
    public async Task Several_Bindings_And_Values_Bind_Like_Rdf()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/combined/7?page=2")
        {
            Headers = { { "X-Tenant", "acme" } },
        });

        exchange.ShouldMatch(HttpStatusCode.OK);
        exchange.Rdf.Body.ShouldBe("7 2 acme@tenant");
    }

    [Fact]
    public async Task Missing_Bindings_And_Invalid_Values_Are_Reported_Together()
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, "/custom/combined/abc"));

        exchange.Rdf.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated.Status.ShouldBe(HttpStatusCode.BadRequest);
        exchange.Generated
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["id"] = ["The value 'abc' is not valid for 'id'."],
                ["paging"] = ["'paging' is required."],
                ["tenant"] = ["'tenant' is required."],
            });
    }

    [Fact]
    public void BindAsync_Metadata_Lists_The_Parameter()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Paged)));

        shape.ShouldBe(
        [
            MetadataShape.ValidationProblem,
            "parameter paging tryParse=False bindAsync=True optional=False",
            "produces 200 String text/plain",
        ]);
    }

    [Fact]
    public void Member_Metadata_Lists_Each_Member()
    {
        var shape = MetadataShape.Of(apps.Generated.Endpoint(nameof(Staged)));

        shape.ShouldBe(
        [
            MetadataShape.ValidationProblem,
            "parameter Paging tryParse=False bindAsync=True optional=False",
            "parameter Location tryParse=False bindAsync=True optional=False",
            "parameter Tenant tryParse=False bindAsync=True optional=True",
            "parameter Note tryParse=True bindAsync=False optional=True",
            "produces 200 String text/plain",
        ]);
    }

    [Theory]
    [InlineData(nameof(Paged))]
    [InlineData(nameof(MaybePaged))]
    [InlineData(nameof(ObliviousPaged))]
    [InlineData(nameof(Located))]
    [InlineData(nameof(Tenanted))]
    [InlineData(nameof(Based))]
    [InlineData(nameof(Tallied))]
    [InlineData(nameof(Concealed))]
    [InlineData(nameof(Drafted))]
    [InlineData(nameof(Beaconed))]
    [InlineData(nameof(BeaconedUpload))]
    [InlineData(nameof(Digested))]
    [InlineData(nameof(Ordered))]
    [InlineData(nameof(Combined))]
    [InlineData(nameof(Staged))]
    [InlineData(nameof(Furnished))]
    public void BindAsync_Metadata_Matches_Rdf(string endpoint)
    {
        var generated = MetadataShape.Of(apps.Generated.Endpoint(endpoint));
        var rdf = MetadataShape.Of(apps.Rdf.Endpoint(endpoint));

        generated
            .Where(line => line != MetadataShape.ValidationProblem)
            .ShouldBe(rdf);
    }

    private static async Task<(HttpStatusCode Status, string Order)> SendAsync(TestApp app, string uri)
    {
        using var response = await app.Client.GetAsync(uri, TestContext.Current.CancellationToken);

        return (response.StatusCode, string.Join(',', response.Headers.GetValues("X-Order")));
    }
}
