using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Benchmarks;

sealed record RequestShape(
    string Scenario,
    string? Endpoint,
    int? Status,
    string? Id = null,
    string Query = "",
    string? Tenant = null,
    byte[]? Body = null)
{
    private static readonly byte[] Pen = """{"name":"pen","quantity":2}"""u8.ToArray();

    public static RequestShape[] All { get; } =
    [
        new("Harness", null, null),
        new("GetItem", nameof(GetItem), 200, Id: "42"),
        new(
            "Values",
            nameof(GetValues),
            200,
            Query: "?number=7&optional=3&id=0f8fad5b-d9cb-469f-a165-70867728950e&day=Friday&name=pen"),
        new("Search", nameof(Search), 200, Query: "?term=pen&page=2", Tenant: "contoso"),
        new("Text", nameof(GetText), 200),
        new("Result", nameof(GetResult), 200, Id: "42"),
        new("BindAsync", nameof(GetPaged), 200, Query: "?page=2"),
        new("Valid", nameof(SaveItem), 200, "42", "?version=3", Body: Pen),
        new("LargeBody", nameof(SaveItems), 200, Body: Encoding.UTF8.GetBytes(Items(200, "pen"))),
        new("Filtered", nameof(SaveFilteredItem), 200, "42", "?version=3", Body: Pen),
        new("Suspended", nameof(SaveSuspendedItem), 200, "42", "?version=3", Body: Pen),
        new("SuspendedFiltered", nameof(SaveSuspendedFilteredItem), 200, "42", "?version=3", Body: Pen),
        new("WithDependency", nameof(GetClock), 200, Id: "42"),
        new("ValidationSuccess", nameof(SaveOrder), 200, "42", "?version=3", Body: Pen),
        new(
            "ValidationError",
            nameof(SaveOrder),
            400,
            "42",
            "?version=3",
            Body: """{"name":"","quantity":0}"""u8.ToArray()),
        new(
            "NestedValidationError",
            nameof(SaveCart),
            400,
            Body: """
                {"lines":[{"product":{"name":""},"quantity":1},{"product":{"name":""},"quantity":2}]}
                """u8.ToArray()),
        new("ManyErrors", nameof(SaveBatch), 400, Body: Encoding.UTF8.GetBytes($$"""{"items":{{Items(1000, "")}}}""")),
        new("BindingError", nameof(SaveItem), 400, "forty-two", "?version=3", Body: Pen),
        new("MalformedJson", nameof(SaveItem), 400, "42", "?version=3", Body: """{"name":"""u8.ToArray()),
    ];

    private static string Items(int count, string name)
        => "[" + string.Join(',', Enumerable.Repeat($$"""{"name":"{{name}}","quantity":2}""", count)) + "]";
}

sealed class Exchange(RequestShape shape, RequestDelegate? handler, IServiceScopeFactory scopes)
{
    private readonly BenchmarkConnection _connection = new(shape.Body);

    public RequestShape Shape => shape;

    public async ValueTask SendAsync(Action<int, string>? inspect = null)
    {
        var context = new DefaultHttpContext { ServiceScopeFactory = scopes };
        context.Features.Set<IHttpRequestBodyDetectionFeature>(_connection);
        context.Features.Set<IRequestBodyPipeFeature>(_connection);
        context.Features.Set<IHttpResponseBodyFeature>(_connection);
        context.Request.QueryString = new(shape.Query);

        if (shape.Id is not null)
        {
            context.Request.RouteValues["id"] = shape.Id;
        }

        if (shape.Tenant is not null)
        {
            context.Request.Headers["X-Tenant"] = shape.Tenant;
        }

        if (shape.Body is not null)
        {
            context.Request.ContentType = "application/json; charset=utf-8";
        }

        _connection.BeginRequest();

        if (handler is not null)
        {
            await handler(context);
        }

        inspect?.Invoke(context.Response.StatusCode, _connection.ReadResponse());
        _connection.EndRequest();

        if (context.Features.Get<IServiceProvidersFeature>() is IAsyncDisposable services)
        {
            await services.DisposeAsync();
        }
    }
}
