using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Tally(int Value);

sealed class TallyAudit
{
    public int Checks { get; set; }
}

sealed class TalliesValidator : Validator<Tally[]>
{
    public TalliesValidator()
        => RuleForEach(x => x).Must((Tally _, TallyAudit audit) =>
        {
            audit.Checks++;
            return false;
        });
}

sealed class PostTallies : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/tallies");

    public int Handle(Tally[] tallies) => tallies.Length;
}
