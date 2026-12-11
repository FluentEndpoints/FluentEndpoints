using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

readonly record struct Grade(int Value) : IParsable<Grade>
{
    public static Grade Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Grade result)
    {
        var parsed = int.TryParse(s, provider, out var value);
        result = new(value);

        return parsed;
    }
}

sealed class GradesValidator : Validator<Grade[]>
{
    public GradesValidator()
        => RuleForEach(x => x).ChildRules(grade => grade.RuleFor(x => x.Value).GreaterThan(0));
}

sealed class PostGrades : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/grades");

    public int Handle(Grade[] grades) => grades.Length;
}
