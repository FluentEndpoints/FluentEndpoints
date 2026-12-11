using System.Text.Json.Serialization;
using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Letter([property: JsonPropertyName("t")] string Text);

sealed record Envelope<T>([property: JsonPropertyName("c")] T Content);

sealed class EnvelopeValidator : Validator<Envelope<Letter>>
{
    public EnvelopeValidator()
        => RuleFor(x => x.Content)
            .ChildRules(letter => letter.RuleFor(x => x.Text).NotEmpty());
}

sealed class PostEnvelope : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/envelopes");

    public string Handle(Envelope<Letter> envelope) => envelope.Content.Text;
}
