using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Validated;

readonly record struct Mark([property: JsonPropertyName("v")] int Value) : IParsable<Mark>
{
    public static Mark Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Mark result)
    {
        var parsed = int.TryParse(s, provider, out var value);
        result = new(value);

        return parsed;
    }
}

sealed record Report(Mark[] Grades);

sealed class ReportValidator : Validator<Report>
{
    public ReportValidator()
        => RuleForEach(x => x.Grades).ChildRules(grade => grade.RuleFor(x => x.Value).GreaterThan(0));
}

sealed class GetReport : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/reports");

    public int Handle([AsParameters] Report report) => report.Grades.Length;
}
