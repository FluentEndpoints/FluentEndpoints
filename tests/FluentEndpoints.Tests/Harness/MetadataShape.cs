using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace FluentEndpoints.Tests.Harness;

public static class MetadataShape
{
    public const string ValidationProblem = "produces 400 HttpValidationProblemDetails application/problem+json";

    public static IReadOnlyList<string> Of(Endpoint endpoint)
    {
        List<string> shape = [];

        foreach (var item in endpoint.Metadata)
        {
            var line = item switch
            {
                IProducesResponseTypeMetadata r =>
                    $"produces {r.StatusCode} {r.Type?.Name} {string.Join(", ", r.ContentTypes)}",
                IAcceptsMetadata a =>
                    $"accepts {a.RequestType?.Name} {string.Join(", ", a.ContentTypes)} optional={a.IsOptional}",
                IParameterBindingMetadata p =>
                    $"parameter {p.Name} tryParse={p.HasTryParse} bindAsync={p.HasBindAsync} optional={p.IsOptional}",
                IAntiforgeryMetadata f => $"antiforgery {f.RequiresValidation}",
                IDisableCookieRedirectMetadata => "disable-cookie-redirect",
                ITagsMetadata t => $"tags {string.Join(", ", t.Tags)}",
                _ => null,
            };

            if (line is not null)
            {
                shape.Add(line);
            }
        }

        return shape;
    }
}
