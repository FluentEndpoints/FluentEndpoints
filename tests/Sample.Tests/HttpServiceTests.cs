using System.Net.Http.Json;
using System.Text.Json;
using Sample.AppHost;
using Shouldly;

namespace Sample.Tests;

public class HttpServiceTests(AspireAppFixture app)
{
    [Fact]
    public async Task Get_Root_Returns_Ok()
    {
        var httpClient = await app.CreateHttpClientAsync(Services.HttpService);

        var response = await httpClient.GetAsync("/", AspireAppFixture.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Get_WeatherForecast_Returns_Ok_And_Five_Forecasts()
    {
        var httpClient = await app.CreateHttpClientAsync(Services.HttpService);

        var response = await httpClient.GetAsync("/weatherforecast", AspireAppFixture.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<WeatherForecast[]>(
            JsonSerializerOptions.Web,
            AspireAppFixture.CancellationToken);
        result.ShouldNotBeNull();
        result.Length.ShouldBe(5);
        result.ShouldAllBe(x => x.Date != default);
        result.ShouldAllBe(x => x.TemperatureC >= -20 && x.TemperatureC <= 55);
        result.ShouldAllBe(x => !string.IsNullOrEmpty(x.Summary));
    }

    [Fact]
    public async Task Get_WeatherForecast_With_Invalid_Days_Returns_BadRequest()
    {
        var httpClient = await app.CreateHttpClientAsync(Services.HttpService);

        var response = await httpClient.GetAsync("/weatherforecast?days=0", AspireAppFixture.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(AspireAppFixture.CancellationToken);
        problem
            .GetProperty("errors")
            .TryGetProperty("Days", out _)
            .ShouldBeTrue();
    }
}

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary);
