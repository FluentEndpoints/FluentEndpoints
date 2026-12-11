using Aspire.Hosting;
using Microsoft.Extensions.Logging;

namespace Sample.Tests;

public sealed class AspireAppFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public TimeSpan DefaultTimeout { get; } = TimeSpan.FromSeconds(30);

    public static CancellationToken CancellationToken
        => TestContext.Current.CancellationToken;

    public async Task<HttpClient> CreateHttpClientAsync(string resourceName)
    {
        ArgumentNullException.ThrowIfNull(_app);

        await _app.ResourceNotifications
            .WaitForResourceHealthyAsync(resourceName, CancellationToken)
            .WaitAsync(DefaultTimeout, CancellationToken);

        return _app.CreateHttpClient(resourceName);
    }

    public async ValueTask InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Sample_AppHost>(CancellationToken);

        appHost.Services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Debug);
            logging.AddFilter(appHost.Environment.ApplicationName, LogLevel.Debug);
            logging.AddFilter("Aspire.", LogLevel.Debug);
        });

        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        _app = await appHost
            .BuildAsync(CancellationToken)
            .WaitAsync(DefaultTimeout, CancellationToken);

        await _app
            .StartAsync(CancellationToken)
            .WaitAsync(DefaultTimeout, CancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        return _app?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}
