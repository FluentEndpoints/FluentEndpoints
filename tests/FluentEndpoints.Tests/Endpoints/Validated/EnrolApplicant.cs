using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

[JsonNamingPolicy(JsonKnownNamingPolicy.SnakeCaseLower)]
sealed record Applicant(string FirstName, int Age);

sealed class ApplicantValidator : Validator<Applicant>
{
    public ApplicantValidator() => RuleFor(x => x.FirstName).NotEmpty();
}

sealed class EnrolApplicant : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/applicants");

    public string Handle(Applicant applicant) => applicant.FirstName;
}
