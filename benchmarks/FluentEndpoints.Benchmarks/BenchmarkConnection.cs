using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using Microsoft.AspNetCore.Http.Features;

namespace FluentEndpoints.Benchmarks;

sealed class BenchmarkConnection(byte[]? body)
    : IHttpRequestBodyDetectionFeature, IRequestBodyPipeFeature, IHttpResponseBodyFeature
{
    private static readonly PipeOptions Options = new(MemoryPool<byte>.Shared, pauseWriterThreshold: 0);

    private readonly Pipe _request = new(Options);

    private readonly Pipe _response = new(Options);

    public bool CanHaveBody => body is not null;

    public PipeReader Reader => _request.Reader;

    public PipeWriter Writer => _response.Writer;

    public Stream Stream => field ??= _response.Writer.AsStream(leaveOpen: true);

    public void DisableBuffering()
    {
    }

    public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SendFileAsync(string path, long offset, long? count, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task CompleteAsync() => _response.Writer.CompleteAsync().AsTask();

    public void BeginRequest()
    {
        if (body is not null)
        {
            _request.Writer.Write(body);
        }

        _request.Writer.Complete();
    }

    public string ReadResponse()
    {
        _response.Writer.Complete();
        _response.Reader.TryRead(out var result);
        var text = Encoding.UTF8.GetString(result.Buffer);
        _response.Reader.AdvanceTo(result.Buffer.End);

        return text;
    }

    public void EndRequest()
    {
        _request.Reader.Complete();
        _response.Writer.Complete();
        _response.Reader.Complete();
        _request.Reset();
        _response.Reset();
    }
}
