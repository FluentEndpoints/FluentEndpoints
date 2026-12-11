using System.Net;
using System.Text.Json;
using Shouldly;

namespace FluentEndpoints.Tests.Harness;

public sealed record Reply(HttpStatusCode Status, string? ContentType, string Body, string Headers = "")
{
    public bool HasTraceId()
    {
        using var document = JsonDocument.Parse(Body);

        return document.RootElement.TryGetProperty("traceId", out _);
    }

    public IReadOnlyDictionary<string, string[]> Errors()
    {
        using var document = JsonDocument.Parse(Body);

        return document.RootElement
            .GetProperty("errors")
            .Deserialize<Dictionary<string, string[]>>()!;
    }

    public string? ErrorCodes()
    {
        using var document = JsonDocument.Parse(Body);

        return document.RootElement.TryGetProperty("errorCodes", out var codes) ? codes.GetRawText() : null;
    }
}

public sealed record Exchange(Reply Generated, Reply Rdf)
{
    public void ShouldMatch(HttpStatusCode status)
    {
        Rdf.Status.ShouldBe(status);
        Generated.ShouldBe(Rdf);
    }

    public void ShouldMatchRdf()
    {
        Generated.Status.ShouldBe(Rdf.Status);

        if (Rdf.Status != HttpStatusCode.BadRequest)
        {
            Generated.ShouldBe(Rdf);
        }
    }
}

public static class ErrorAssertions
{
    public static void ShouldBe(
        this IReadOnlyDictionary<string, string[]> actual,
        IReadOnlyDictionary<string, string[]> expected)
        => Lines(actual).ShouldBe(Lines(expected));

    private static IEnumerable<string> Lines(IReadOnlyDictionary<string, string[]> errors)
        => errors
            .OrderBy(error => error.Key, StringComparer.Ordinal)
            .Select(error => $"{error.Key}: {string.Join(" | ", error.Value)}");
}
