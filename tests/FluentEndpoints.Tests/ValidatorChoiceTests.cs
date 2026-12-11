using System.Net;
using FluentEndpoints.Tests.Endpoints.Faulty.BothChoices;
using FluentEndpoints.Tests.Endpoints.Validated;
using FluentEndpoints.Tests.Harness;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class ValidatorChoiceTests(EndpointApps apps)
{
    [Fact]
    public async Task Chosen_Validator_Runs()
    {
        var request = Requests.Json(HttpMethod.Put, "/chosen/address", """{"city":"Berlin","zip":""}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.BadRequest);
        reply
            .Errors()
            .ShouldBe(new Dictionary<string, string[]> { ["zip"] = ["'Zip' must not be empty."] });
    }

    [Fact]
    public async Task Chosen_Validator_For_A_Nullable_Type_Runs()
    {
        var invalid = new HttpRequestMessage(HttpMethod.Get, "/chosen/seats?seat=7");
        var valid = new HttpRequestMessage(HttpMethod.Get, "/chosen/seats?seat=2");

        var rejected = await apps.Generated.SendAsync(invalid);
        var accepted = await apps.Generated.SendAsync(valid);

        rejected.Status.ShouldBe(HttpStatusCode.BadRequest);
        rejected.Errors().ShouldBe(new Dictionary<string, string[]> { ["seat"] = ["'Seat' is invalid."] });
        accepted.Status.ShouldBe(HttpStatusCode.OK);
        accepted.Body.ShouldBe("2");
    }

    [Fact]
    public async Task Disabled_Validation_Skips_Validators()
    {
        var request = Requests.Json(HttpMethod.Put, "/chosen/raw", """{"city":"","zip":""}""");

        var reply = await apps.Generated.SendAsync(request);

        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.Body.ShouldBe(":");
    }

    [Fact]
    public async Task Choice_That_Fits_No_Parameter_Fails_When_Endpoints_Are_Built()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.WrongChoice),
            builder => builder.Services.AddFluentEndpoints()));

        failure.Message.ShouldBe(Unused(typeof(OrderValidator)));
    }

    [Fact]
    public async Task Choice_On_An_Endpoint_Without_Validated_Parameters_Fails_When_Endpoints_Are_Built()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.UnusedChoice),
            builder => builder.Services.AddFluentEndpoints()));

        failure.Message.ShouldBe(Unused(typeof(PageValidator)));
    }

    [Fact]
    public async Task Choice_For_The_Nullable_Type_Next_To_One_For_The_Value_Type_Fails_When_Endpoints_Are_Built()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => TestApp.StartAsync(
            routes => routes.MapFluentEndpoints(x => x.Faulty.BothChoices),
            builder => builder.Services.AddFluentEndpoints()));

        failure.Message.ShouldBe(Unused(typeof(NullableBenchValidator)));
    }

    private static string Unused(Type validator)
        => $"'{validator}' chosen with AddValidation<TValidator>() validates no parameter of this endpoint. "
            + "A choice applies to one endpoint: call AddValidation on the endpoint that takes the validated type, "
            + "not on a group.";
}
