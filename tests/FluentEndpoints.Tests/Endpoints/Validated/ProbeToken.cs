using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class Probe
{
    [JsonIgnore]
    public CancellationToken Token { get; set; }
}

sealed class SlowValidator : Validator<Probe>
{
    public SlowValidator()
        => RuleFor(x => x).MustAsync(async (probe, token) =>
        {
            await Task.Yield();
            probe.Token = token;

            return true;
        });
}

sealed class ProbeToken : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/probe");

    public bool Handle(Probe probe, CancellationToken token) => probe.Token.CanBeCanceled && probe.Token == token;
}
