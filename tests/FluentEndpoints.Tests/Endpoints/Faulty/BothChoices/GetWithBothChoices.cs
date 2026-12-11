using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Faulty.BothChoices;

readonly record struct Bench(int Row) : IParsable<Bench>
{
    public static Bench Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Bench result)
    {
        var parsed = int.TryParse(s, provider, out var row);
        result = new(row);

        return parsed;
    }
}

sealed class BenchValidator : Validator<Bench>;

sealed class NullableBenchValidator : Validator<Bench?>;

sealed class GetWithBothChoices : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapGet("/chosen/benches")
            .AddValidation<BenchValidator>()
            .AddValidation<NullableBenchValidator>();

    public string Handle(Bench? bench) => $"{bench?.Row}";
}
