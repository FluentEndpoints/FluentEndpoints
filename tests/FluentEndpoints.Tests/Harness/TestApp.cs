using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace FluentEndpoints.Tests.Harness;

public sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplication _app;

    private readonly RouteEndpoint[] _endpoints;

    private TestApp(WebApplication app)
    {
        _app = app;
        _endpoints =
        [
            .. ((IEndpointRouteBuilder)app).DataSources
                .SelectMany(source => source.Endpoints)
                .OfType<RouteEndpoint>(),
        ];
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public IReadOnlyList<RouteEndpoint> Endpoints => _endpoints;

    public IServiceProvider Services => _app.Services;

    public static async Task<TestApp> StartAsync(
        Action<IEndpointRouteBuilder> map,
        Action<WebApplicationBuilder>? configure = null,
        Action<WebApplication>? use = null,
        string environment = "Production")
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        configure?.Invoke(builder);

        var app = builder.Build();
        use?.Invoke(app);
        map(app);
        await app.StartAsync();

        return new(app);
    }

    public RouteEndpoint Endpoint(string name)
        => _endpoints.Single(endpoint => endpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == name);

    public async Task<Reply> SendAsync(HttpRequestMessage request)
    {
        using var response = await Client.SendAsync(request);

        return new(
            response.StatusCode,
            response.Content.Headers.ContentType?.ToString(),
            await response.Content.ReadAsStringAsync(),
            string.Join(
                '\n',
                response.Headers
                    .Concat(response.Content.Headers)
                    .Where(header => header.Key != "Content-Type")
                    .Select(header => $"{header.Key}: {string.Join(", ", header.Value)}")
                    .Order(StringComparer.OrdinalIgnoreCase)));
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}

public static class Requests
{
    public static HttpRequestMessage Json(HttpMethod method, string uri, string json)
        => new(method, uri) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public static HttpRequestMessage Form(string uri, params (string Name, string FileName, string Content)[] files)
    {
        var form = new MultipartFormDataContent { { new StringContent("x"), "note" } };

        foreach (var (name, fileName, content) in files)
        {
            form.Add(new StringContent(content), name, fileName);
        }

        return new(HttpMethod.Post, uri) { Content = form };
    }
}
