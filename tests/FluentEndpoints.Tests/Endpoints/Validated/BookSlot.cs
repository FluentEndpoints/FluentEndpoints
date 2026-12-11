using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

readonly record struct Slot(int Hour) : IParsable<Slot>
{
    public static Slot Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Slot result)
    {
        var parsed = int.TryParse(s, provider, out var hour);
        result = new(hour);

        return parsed;
    }
}

sealed class SlotValidator : Validator<Slot?>
{
    public SlotValidator()
        => RuleFor(x => x).Must(slot => slot.Hour < 24);
}

sealed class LenientRatingValidator : Validator<Rating?>;

sealed class BookSlot : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/slots");

    public string Handle(Slot? slot) => $"{slot?.Hour}";
}
