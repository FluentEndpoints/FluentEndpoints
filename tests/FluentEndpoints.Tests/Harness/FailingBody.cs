using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Tests.Harness;

public static class FailingBody
{
    public static async Task<Exchange> SendAsync(Exception failure, Func<HttpRequestMessage> request)
    {
        void UseFailingBody(WebApplication app)
            => app.Use((context, next) =>
            {
                context.Request.Body = new FailingStream(failure);
                return next(context);
            });

        await using var generated = await TestApp.StartAsync(
            EndpointApps.MapGenerated,
            builder => builder.Services.AddFluentEndpoints(),
            UseFailingBody);
        await using var rdf = await TestApp.StartAsync(
            EndpointApps.MapRdf,
            builder => builder.Services.AddFluentEndpoints(),
            UseFailingBody);

        return new(await generated.SendAsync(request()), await rdf.SendAsync(request()));
    }
}

file sealed class FailingStream(Exception failure) : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush() => throw new NotSupportedException();

    public override int Read(byte[] buffer, int offset, int count) => throw failure;

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        => throw failure;

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
