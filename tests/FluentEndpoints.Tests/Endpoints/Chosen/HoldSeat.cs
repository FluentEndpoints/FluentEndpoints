using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Chosen;

readonly record struct Seat(int Row) : IParsable<Seat>
{
    public static Seat Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Seat result)
    {
        var parsed = int.TryParse(s, provider, out var row);
        result = new(row);

        return parsed;
    }
}

sealed class SeatValidator : Validator<Seat?>;

sealed class FrontSeatValidator : Validator<Seat?>
{
    public FrontSeatValidator()
        => RuleFor(x => x).Must(seat => seat.Row <= 5);
}

sealed class HoldSeat : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/chosen/seats")
            .AddValidation<FrontSeatValidator>();

    public string Handle(Seat? seat) => $"{seat?.Row}";
}
