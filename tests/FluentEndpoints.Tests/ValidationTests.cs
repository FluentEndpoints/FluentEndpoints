using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentEndpoints.Tests.Endpoints.Ordering;
using FluentEndpoints.Tests.Endpoints.Validated;
using FluentEndpoints.Tests.Harness;
using FluentEndpoints.Tests.Models;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ValidationTests(EndpointApps apps)
{
    private const string ValidOrder = """{"name":"pen","lines":[{"price":2}],"ref":"r-1"}""";

    private const string InvalidOrder = """{"name":"","lines":[{"price":0}],"ref":""}""";

    private const string NamelessOrder = """{"name":"","lines":[],"ref":"r-1"}""";

    [Fact]
    public async Task Validation_Errors_Use_Json_Names()
    {
        var request = Requests.Json(
            HttpMethod.Post,
            "/validated/orders",
            InvalidOrder);

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["name"] = ["'Name' must not be empty."],
                ["lines[0].price"] = ["'Price' must be greater than 0."],
                ["ref"] = ["'Reference' must not be empty."],
            });
    }

    [Fact]
    public async Task Derived_Member_Errors_Use_Json_Names()
    {
        var request = Requests.Json(
            HttpMethod.Post,
            "/validated/shapes",
            """{"shape":{"$type":"circle","radius":-1}}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["shape.radius"] = ["'Radius' must be greater than 0."] });
    }

    [Fact]
    public async Task Other_Derived_Types_Pass_A_Derived_Validator()
    {
        var request = Requests.Json(
            HttpMethod.Post,
            "/validated/shapes",
            """{"shape":{"$type":"square","side":-1}}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AsParameters_Errors_Use_Request_Names()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/orders?number=0&size=500");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["Number"] = ["'Number' must be greater than 0."],
                ["size"] = ["'Size' must be less than or equal to 100."],
            });
    }

    [Fact]
    public async Task Errors_From_Several_Parameters_Are_Merged()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/combined?number=0&size=5", NamelessOrder);

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["name"] = ["'Name' must not be empty."],
                ["Number"] = ["'Number' must be greater than 0."],
            });
    }

    [Fact]
    public async Task Valid_Request_Reaches_Handle()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/combined?number=2&size=5", ValidOrder);

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("pen:2");
    }

    [Fact]
    public async Task Parameter_Without_A_Validator_Is_Not_Validated()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/plain", """{"name":"","quantity":0}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe(":0");
    }

    [Fact]
    public async Task DisableValidation_Skips_The_Validator()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/unchecked", NamelessOrder);

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe(":0");
    }

    [Fact]
    public async Task Validators_Receive_The_Request_Aborted_Token()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/probe", "{}");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("true");
    }

    [Fact]
    public async Task Validation_Runs_Before_Filters()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        using var valid = await apps.Generated.Client.SendAsync(
            Requests.Json(HttpMethod.Post, "/validated/filtered", ValidOrder),
            cancellationToken);
        using var invalid = await apps.Generated.Client.SendAsync(
            Requests.Json(HttpMethod.Post, "/validated/filtered", NamelessOrder),
            cancellationToken);

        valid.Headers.GetValues("X-Filter").ShouldBe(["ran"]);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        invalid.Headers.Contains("X-Filter").ShouldBeFalse();
    }

    [Fact]
    public async Task Method_Dependent_Body_Errors_Use_Json_Names()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/grades", """[{"value":1},{"value":0}]""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["[1].value"] = ["'Value' must be greater than 0."] });
    }

    [Fact]
    public async Task Query_Array_Errors_Use_The_Request_Name()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/grades?grades=1&grades=0");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["grades[1].Value"] = ["'Value' must be greater than 0."] });
    }

    [Fact]
    public async Task Query_Bound_Group_Member_Keeps_Its_Clr_Names_Below_The_Request_Name()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/reports?grades=1&grades=0");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["Grades[1].Value"] = ["'Value' must be greater than 0."] });
    }

    [Fact]
    public async Task Body_Names_Without_A_Known_Json_Name_Take_The_Naming_Policy()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/parcels", """{"ref":"p-1","grams":45000}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(
                new Dictionary<string, string[]>
                {
                    ["ref.checkDigit"] = ["'Reference' must end with its check digit."],
                    ["kilograms"] = ["'Kilograms' must be less than 30."],
                    ["packing.slats"] = ["'Slats' must be greater than 0."],
                });
    }

    [Fact]
    public async Task Json_Name_Below_A_Renamed_Member_Is_Used()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/envelopes", """{"c":{"t":""}}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["c.t"] = ["'Text' must not be empty."] });
    }

    [Fact]
    public async Task Value_Type_Parameters_Are_Validated_Whether_Nullable_Or_Not()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/ratings?overall=0&story=9");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["overall.Stars"] = ["'Stars' must be greater than 0."],
                ["story.Stars"] = ["'Stars' must be less than or equal to 5."],
            });
    }

    [Fact]
    public async Task Absent_Nullable_Value_Type_Is_Not_Validated()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/ratings?overall=4");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("4:");
    }

    [Fact]
    public async Task Nullable_Value_Parameter_Falls_Back_To_A_Validator_For_The_Nullable_Type()
    {
        var invalid = new HttpRequestMessage(HttpMethod.Get, "/validated/slots?slot=25");
        var valid = new HttpRequestMessage(HttpMethod.Get, "/validated/slots?slot=9");
        var absent = new HttpRequestMessage(HttpMethod.Get, "/validated/slots");

        var rejected = await apps.Generated.SendAsync(invalid);
        var accepted = await apps.Generated.SendAsync(valid);
        var skipped = await apps.Generated.SendAsync(absent);

        rejected.Status.ShouldBe(HttpStatusCode.BadRequest);
        rejected.Errors().ShouldBe(new Dictionary<string, string[]> { ["slot"] = ["'Slot' is invalid."] });
        accepted.Status.ShouldBe(HttpStatusCode.OK);
        accepted.Body.ShouldBe("9");
        skipped.Status.ShouldBe(HttpStatusCode.OK);
        skipped.Body.ShouldBeEmpty();
    }

    [Fact]
    public async Task Validator_For_The_Value_Type_Wins_Over_The_Nullable_Fallback()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validated/ratings?overall=4&story=9");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["story.Stars"] = ["'Stars' must be less than or equal to 5."],
            });
    }

    [Fact]
    public async Task More_Than_Eight_Validated_Parameters_Are_Validated()
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/validated/seasons?e1=1&e2=2&e3=3&e4=4&e5=5&e6=1&e7=2&e8=3&e9=6");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["e9.Stars"] = ["'Stars' must be less than or equal to 5."] });
    }

    [Fact]
    public async Task More_Than_Eight_Valid_Parameters_Reach_Handle()
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/validated/seasons?e1=1&e2=2&e3=3&e4=4&e5=5&e6=1&e7=2&e8=3&e9=4");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe("25");
    }

    [Fact]
    public async Task Body_Member_Errors_Use_The_Json_Keys()
    {
        var invalid = Requests.Json(HttpMethod.Put, "/validated/amendments/1", """{"title":""}""");
        var malformed = Requests.Json(HttpMethod.Put, "/validated/amendments/1", """{"title":1}""");

        var validation = await apps.Generated.SendAsync(invalid);
        var json = await apps.Generated.SendAsync(malformed);

        validation.Status.ShouldBe(HttpStatusCode.BadRequest);
        validation
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["title"] = ["'Title' must not be empty."] });
        json.Errors().Keys.ShouldBe(["title"]);
    }

    [Fact]
    public async Task Method_Dependent_Body_Member_Errors_Use_The_Json_Keys()
    {
        var invalid = Requests.Json(HttpMethod.Post, "/validated/labels", """["a",""]""");
        var malformed = Requests.Json(HttpMethod.Post, "/validated/labels", """["a",1]""");

        var validation = await apps.Generated.SendAsync(invalid);
        var json = await apps.Generated.SendAsync(malformed);

        validation.Status.ShouldBe(HttpStatusCode.BadRequest);
        validation
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["[1]"] = ["'Names' must not be empty."] });
        json.Errors().Keys.ShouldBe(["[1]"]);
    }

    [Fact]
    public async Task Json_Naming_Policy_Of_A_Type_Names_Json_Errors_And_Schema_But_Not_Validation_Errors()
    {
        var invalid = Requests.Json(HttpMethod.Post, "/validated/applicants", """{"first_name":"","age":1}""");
        var malformed = Requests.Json(HttpMethod.Post, "/validated/applicants", """{"first_name":5,"age":1}""");

        var validation = await apps.Generated.SendAsync(invalid);
        var json = await apps.Generated.SendAsync(malformed);
        using var document = JsonDocument.Parse(
            await apps.Generated.Client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken));

        validation.Status.ShouldBe(HttpStatusCode.BadRequest);
        validation
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["firstName"] = ["'First Name' must not be empty."] });
        json.Status.ShouldBe(HttpStatusCode.BadRequest);
        json.Errors().Keys.ShouldBe(["first_name"]);
        document.RootElement
            .GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(nameof(Applicant))
            .GetProperty("properties")
            .EnumerateObject()
            .Select(property => property.Name)
            .ShouldBe(["first_name", "age"]);
    }

    [Fact]
    public async Task Validator_With_An_Argument_Leaves_A_Validated_Build_Working()
    {
        var request = Requests.Json(HttpMethod.Put, "/validated/amendments/1", """{"title":""}""");

        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Host.UseDefaultServiceProvider(options => options.ValidateOnBuild = true);
                builder.Services.AddFluentEndpoints();
            });
        var reply = await app.SendAsync(request);

        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["title"] = ["'Title' must not be empty."] });
    }

    [Fact]
    public async Task Validator_Next_To_A_Fragment_With_An_Argument_Is_Bound_And_Runs()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/coupons", """{"code":"TOO-LONG"}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["code"] = ["'Code' must be at most 5 characters long."] });
    }

    [Fact]
    public async Task Field_Errors_Use_Json_Names()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/vouchers", """{"code":"","n":0}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(
                new Dictionary<string, string[]>
                {
                    ["code"] = ["'Code' must not be empty."],
                    ["n"] = ["'Number' must be greater than 0."],
                });
    }

    [Fact]
    public async Task Renamed_Json_Names_Take_The_Dictionary_Key_Policy()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder => builder.Services
                .ConfigureHttpJsonOptions(options =>
                    options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseUpper)
                .AddFluentEndpoints());
        var request = Requests.Json(HttpMethod.Post, "/validated/vouchers", """{"code":"","n":0}""");

        var reply = await app.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(
                new Dictionary<string, string[]>
                {
                    ["CODE"] = ["'Code' must not be empty."],
                    ["N"] = ["'Number' must be greater than 0."],
                });
    }

    [Fact]
    public async Task Validators_Run_Before_A_Filter_That_Rejects()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Ordering),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddSingleton<TicketAudit>();
            });

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/ordering/tickets", """{"note":"x"}"""));

        reply.Status.ShouldBe(HttpStatusCode.Forbidden);
        app.Services
            .GetRequiredService<TicketAudit>()
            .Validations
            .ShouldBe(1);
    }

    [Fact]
    public async Task Naming_Policies_Stay_Per_App_Under_Concurrent_Requests()
    {
        await using var plain = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder => builder.Services.AddFluentEndpoints());
        await using var upper = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.ConfigureHttpJsonOptions(
                    options => options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper);
            });

        var plainReplies = new List<Task<Reply>>();
        var upperReplies = new List<Task<Reply>>();
        for (var i = 0; i < 20; i++)
        {
            plainReplies.Add(plain.SendAsync(Requests.Json(HttpMethod.Post, "/validated/orders", InvalidOrder)));
            upperReplies.Add(upper.SendAsync(Requests.Json(HttpMethod.Post, "/validated/orders", InvalidOrder)));
        }

        await Task.WhenAll(plainReplies.Concat(upperReplies));

        plainReplies.ShouldAllBe(reply => reply.Result.Errors()
            .Keys
            .Order()
            .SequenceEqual(new[] { "lines[0].price", "name", "ref" }));
        upperReplies.ShouldAllBe(reply => reply.Result.Errors()
            .Keys
            .Order()
            .SequenceEqual(new[] { "LINES[0].PRICE", "NAME", "ref" }));
    }

    [Fact]
    public async Task Cyclic_Payload_Reports_Each_Object_Once_On_Its_Path()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.ConfigureHttpJsonOptions(
                    options => options.SerializerOptions.ReferenceHandler = ReferenceHandler.Preserve);
            });
        var cyclic = Requests.Json(
            HttpMethod.Post,
            "/validated/trees",
            """{"$id":"1","name":"","children":{"$id":"2","$values":[{"$ref":"1"}]}}""");

        var reply = await app.SendAsync(cyclic);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["name"] = ["'Name' must not be empty."] });
    }

    [Fact]
    public async Task Payload_Sharing_Objects_Beyond_The_Object_Limit_Answers_400()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.ConfigureHttpJsonOptions(
                    options => options.SerializerOptions.ReferenceHandler = ReferenceHandler.Preserve);
            });
        var node = """{"$id":"16","name":"n","children":{"$id":"c16","$values":[]}}""";
        for (var level = 15; level >= 1; level--)
        {
            node = $$$"""
                {"$id":"{{{level}}}","name":"n","children":
                {"$id":"c{{{level}}}","$values":[{{{node}}},{"$ref":"{{{level + 1}}}"}]}}
                """;
        }

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", node));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                [""] = ["The value is nested too deeply or holds too many objects to validate."],
            });
    }

    [Fact]
    public async Task Hand_Registered_IValidator_Fails_When_Endpoints_Are_Built()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddScoped<IValidator<Item>, ItemCheck>();
            }));

        failure.Message.ShouldBe(
            "'Item' has an IValidator<Item> registered directly; "
            + "register it with AddValidator<Item, TValidator>() so endpoints can use it.");
    }

    [Fact]
    public async Task Hand_Registered_IValidator_For_A_Nullable_Type_Fails_When_Endpoints_Are_Built()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Body),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddScoped<IValidator<int?>, NumberCheck>();
            }));

        failure.Message.ShouldBe(
            "'Int32?' has an IValidator<Int32?> registered directly; "
            + "register it with AddValidator<Int32?, TValidator>() so endpoints can use it.");
    }

    [Fact]
    public async Task Open_Generic_IValidator_Registration_Leaves_Endpoint_Build_Working()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services
                    .AddScoped(typeof(IValidator<>), typeof(FailingOpenGenericValidator<>))
                    .AddScoped<IValidator<Item>, ItemCheck>();
            });

        var invalid = await app.SendAsync(Requests.Json(
            HttpMethod.Post,
            "/validated/orders",
            InvalidOrder));
        var valid = await app.SendAsync(new(HttpMethod.Get, "/validated/ratings?overall=4"));

        invalid.Status.ShouldBe(HttpStatusCode.BadRequest);
        invalid
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["name"] = ["'Name' must not be empty."],
                ["lines[0].price"] = ["'Price' must be greater than 0."],
                ["ref"] = ["'Reference' must not be empty."],
            });
        valid.Status.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Errors_In_One_Response_Are_Capped_By_Default()
    {
        var request = Requests.Json(HttpMethod.Post, "/validated/grades", ZeroValues(300));
        var expected = Enumerable
            .Range(0, 200)
            .ToDictionary(i => $"[{i}].value", _ => new[] { "'Value' must be greater than 0." });
        expected[""] = ["The maximum number of errors has been reached."];

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.Errors().ShouldBe(expected);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Error_Cap_Is_Configurable(bool problemDetails)
    {
        await using var app = await StartValidatedAsync(problemDetails, options => options.MaxValidationErrors = 3);

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/grades", ZeroValues(10)));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.HasTraceId().ShouldBe(problemDetails);
        reply.Errors().Keys.ShouldBe(["[0].value", "[1].value", "[2].value", ""]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Capped_Body_Codes_Mark_The_Cut(bool problemDetails)
    {
        await using var app = await StartValidatedAsync(problemDetails, options => options.MaxValidationErrors = 3);

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/grades", ZeroValues(10)));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.HasTraceId().ShouldBe(problemDetails);
        reply.ErrorCodes().ShouldBe(
            """{"[0].value":["GreaterThan"],"[1].value":["GreaterThan"],"[2].value":["GreaterThan"],"":[null]}""");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Error_Codes_Mirror_The_Errors(bool problemDetails)
    {
        await using var app = await StartValidatedAsync(problemDetails, _ => { });

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/orders", InvalidOrder));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.HasTraceId().ShouldBe(problemDetails);
        reply.Errors().Keys.ShouldBe(["name", "ref", "lines[0].price"]);
        reply.ErrorCodes().ShouldBe("""{"name":["NotEmpty"],"ref":["NotEmpty"],"lines[0].price":["GreaterThan"]}""");
    }

    [Fact]
    public async Task Message_Provider_From_Request_Services_Shapes_The_400()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.AddSingleton<IValidationMessageProvider, GermanMessages>();
            });

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/orders", InvalidOrder));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]>
            {
                ["name"] = ["'Name' darf nicht leer sein."],
                ["lines[0].price"] = ["'Price' muss groesser als 0 sein. {limt} {2} {"],
                ["ref"] = ["'Reference' darf nicht leer sein."],
            });
    }

    [Fact]
    public async Task Validators_Stop_One_Past_The_Error_Cap()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services
                    .AddSingleton<TallyAudit>()
                    .Configure<FluentEndpointsOptions>(options => options.MaxValidationErrors = 3);
            });

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/tallies", ZeroValues(100)));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.Errors().Keys.ShouldBe(["[0]", "[1]", "[2]", ""]);
        app.Services
            .GetRequiredService<TallyAudit>()
            .Checks
            .ShouldBe(4);
    }

    [Fact]
    public async Task Error_Cap_Can_Be_Turned_Off()
    {
        await using var app = await TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure<FluentEndpointsOptions>(
                    options => options.MaxValidationErrors = int.MaxValue);
            });

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/grades", ZeroValues(300)));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.Errors().Count.ShouldBe(300);
        reply.Errors().ShouldNotContainKey("");
    }

    [Fact]
    public void Validation_Limits_Below_One_Are_Rejected()
    {
        var options = new FluentEndpointsOptions();

        Should.Throw<ArgumentOutOfRangeException>(() => options.MaxValidationErrors = 0);
        Should.Throw<ArgumentOutOfRangeException>(() => options.MaxValidationDepth = 0);
        Should.Throw<ArgumentOutOfRangeException>(() => options.MaxValidatedObjects = 0);
    }

    [Fact]
    public async Task A_Reference_Chain_Deeper_Than_The_Depth_Limit_Answers_400()
    {
        await using var app = await StartPreservingAsync(_ => { });
        var nodes = Enumerable
            .Range(1, 70)
            .Select(id => id == 1
                ? """{"$id":"1","name":"n","children":[]}"""
                : $$$"""{"$id":"{{{id}}}","name":"n","children":[{"$ref":"{{{id - 1}}}"}]}""");
        var body = $$"""{"name":"root","children":[{{string.Join(",", nodes)}}]}""";

        var reply = await app.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", body));

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply.Errors().ShouldBe(new Dictionary<string, string[]> { [""] = [TooLarge] });
        reply.ErrorCodes().ShouldBe("""{"":[null]}""");
    }

    [Fact]
    public async Task Each_Validation_Limit_Applies_On_Its_Own()
    {
        await using var shallow = await StartPreservingAsync(options => options.MaxValidationDepth = 2);
        await using var small = await StartPreservingAsync(options => options.MaxValidatedObjects = 6);
        const string deep = """
            {"name":"a","children":[{"name":"b","children":[{"name":"c","children":[{"name":"d"}]}]}]}
            """;
        const string wide = """{"name":"a","children":[{"name":"b"},{"name":"c"},{"name":"d"},{"name":"e"}]}""";

        var deepOnShallow = await shallow.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", deep));
        var wideOnShallow = await shallow.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", wide));
        var deepOnSmall = await small.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", deep));
        var wideOnSmall = await small.SendAsync(Requests.Json(HttpMethod.Post, "/validated/trees", wide));

        deepOnShallow.Errors().ShouldBe(new Dictionary<string, string[]> { [""] = [TooLarge] });
        wideOnShallow.Status.ShouldBe(HttpStatusCode.OK);
        deepOnSmall.Status.ShouldBe(HttpStatusCode.OK);
        wideOnSmall.Errors().ShouldBe(new Dictionary<string, string[]> { [""] = [TooLarge] });
    }

    private const string TooLarge = "The value is nested too deeply or holds too many objects to validate.";

    private static Task<TestApp> StartValidatedAsync(bool problemDetails, Action<FluentEndpointsOptions> configure)
        => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure(configure);

                if (problemDetails)
                {
                    builder.Services.AddProblemDetails();
                }
            });

    private static Task<TestApp> StartPreservingAsync(Action<FluentEndpointsOptions> configure)
        => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Validated),
            builder =>
            {
                builder.Services.AddFluentEndpoints();
                builder.Services.Configure(configure);
                builder.Services.ConfigureHttpJsonOptions(
                    options => options.SerializerOptions.ReferenceHandler = ReferenceHandler.Preserve);
            });

    private static string ZeroValues(int count)
        => $"[{string.Join(",", Enumerable.Repeat("""{"value":0}""", count))}]";
}

file sealed class FailingOpenGenericValidator<T> : IValidator<T>
{
    public ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(new ValidationResult([new ValidationError("open-generic", "must not run")]));
}

file sealed class ItemCheck : IValidator<Item>
{
    public ValueTask<ValidationResult> ValidateAsync(Item instance, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(ValidationResult.Success);
}

file sealed class NumberCheck : IValidator<int?>
{
    public ValueTask<ValidationResult> ValidateAsync(int? instance, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(ValidationResult.Success);
}

file sealed class GermanMessages : IValidationMessageProvider
{
    public string? GetMessage(string errorCode)
        => errorCode switch
        {
            "NotEmpty" => "'{PropertyName}' darf nicht leer sein.",
            "GreaterThan" => "'{PropertyName}' muss groesser als {limit} sein. {limt} {2} {",
            _ => null,
        };
}
