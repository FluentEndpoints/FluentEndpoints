using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

readonly record struct Rating(int Stars) : IParsable<Rating>
{
    public static Rating Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Rating result)
    {
        var parsed = int.TryParse(s, provider, out var stars);
        result = new(stars);

        return parsed;
    }
}

sealed class RatingValidator : Validator<Rating>
{
    public RatingValidator()
        => RuleFor(x => x.Stars)
            .GreaterThan(0)
            .LessThanOrEqualTo(5);
}

sealed class RateEpisode : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/ratings");

    public string Handle(Rating overall, Rating? story) => $"{overall.Stars}:{story?.Stars}";
}
