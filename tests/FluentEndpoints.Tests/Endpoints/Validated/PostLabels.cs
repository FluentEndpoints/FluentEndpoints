using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Labels(string[] Names);

sealed class LabelsValidator : Validator<Labels>
{
    public LabelsValidator() => RuleForEach(x => x.Names).NotEmpty();
}

sealed class PostLabels : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/labels");

    public string Handle([AsParameters] Labels labels) => string.Join(",", labels.Names);
}
