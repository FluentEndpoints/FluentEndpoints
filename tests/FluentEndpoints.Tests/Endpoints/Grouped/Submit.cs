using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Grouped;

sealed record Submission([FromForm(Name = "doc")] IFormFile Document, IFormFileCollection Files, string? Note);

sealed class Submit : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/grouped/submit")
            .DisableAntiforgery();

    public string Handle([AsParameters] Submission submission)
        => $"{submission.Document.FileName}:{submission.Files.Count}:{submission.Note}";
}
