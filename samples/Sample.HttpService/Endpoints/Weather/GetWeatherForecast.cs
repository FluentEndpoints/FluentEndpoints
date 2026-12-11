using FluentEndpoints;
using FluentEndpoints.Validation;

namespace Sample.HttpService.Endpoints.Weather;

public record WeatherForecast(DateOnly Date, int TemperatureC, string Summary);

public record ForecastQuery(int Days = 5);

sealed class ForecastQueryValidator : Validator<ForecastQuery>
{
    public ForecastQueryValidator()
    {
        RuleFor(x => x.Days).InclusiveBetween(1, 14);
    }
}

sealed class GetWeatherForecast : IEndpoint
{
    private static readonly string[] s_summaries =
        ["Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"];

    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/weatherforecast");

    public WeatherForecast[] Handle([AsParameters] ForecastQuery query)
        => Enumerable.Range(1, query.Days)
            .Select(index => new WeatherForecast(
                DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                Random.Shared.Next(-20, 55),
                s_summaries[Random.Shared.Next(s_summaries.Length)]))
            .ToArray();
}
