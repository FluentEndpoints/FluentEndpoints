using System.IO.Pipelines;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using FluentEndpoints.Generated;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FluentEndpoints.Tests;

public class RequestErrorsTests
{
    public static TheoryData<string, bool, (string Key, string Message, string? Code)[]> Cases => new()
    {
        { "one error", true, [("a", "first", "A")] },
        { "same key twice in a row", true, [("a", "first", "A"), ("a", "second", null)] },
        { "a, b, a", true, [("a", "first", null), ("b", "second", "B"), ("a", "third", "C")] },
        {
            "empty key",
            true,
            [(string.Empty, "first", "Required"), ("a", "second", "Invalid"), (string.Empty, "third", null)]
        },
        {
            "characters that need escaping",
            true,
            [
                ("a", "<script>", "<b>"),
                ("a", "it's", null),
                ("b", "caf\u00e9", "caf\u00e9"),
                ("b", "line\u2028separator", null),
                ("c", "say \"hi\"", "\"q\""),
            ]
        },
        {
            "ten thousand errors over five thousand keys",
            true,
            [
                .. Enumerable
                    .Range(0, 10_000)
                    .Select(i => ($"key{i * 7 % 5_000}", $"message {i}", i % 3 == 0 ? null : $"code{i % 3}")),
            ]
        },
        { "one error, codes off", false, [("a", "first", "A")] },
        { "a, b, a, codes off", false, [("a", "first", null), ("b", "second", "B"), ("a", "third", "C")] },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Fallback_Writes_What_The_Serializer_Writes(
        string name,
        bool includeErrorCodes,
        (string Key, string Message, string? Code)[] entries)
    {
        var options = new JsonOptions();
        var context = CreateContext(options, int.MaxValue, includeErrorCodes);

        var written = await Write(context, entries);

        written.ShouldBeTrue(name);
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        context.Response.ContentType.ShouldBe("application/problem+json");
        Body(context).ShouldBe(Oracle(options.SerializerOptions, entries, includeErrorCodes));
    }

    [Fact]
    public async Task Problem_Details_Service_Gets_Codes_Aligned_With_The_Messages()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails();
        var context = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            Response = { Body = new MemoryStream() },
        };

        await Write(context, [("a", "first", null), ("b", "second", "B"), ("a", "third", "C")]);

        using var body = JsonDocument.Parse(Body(context));
        body.RootElement
            .GetProperty("errors")
            .GetRawText()
            .ShouldBe("""{"a":["first","third"],"b":["second"]}""");
        body.RootElement
            .GetProperty("errorCodes")
            .GetRawText()
            .ShouldBe("""{"a":[null,"C"],"b":["B"]}""");
        body.RootElement.TryGetProperty("traceId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Fallback_Cuts_At_The_Default_Cap()
    {
        var options = new JsonOptions();
        var context = CreateContext(options, null);
        (string Key, string Message, string? Code)[] entries =
        [
            (string.Empty, "first", "First"),
            .. Enumerable.Range(1, 299).Select(i => ($"key{i}", $"message {i}", (string?)$"code{i}")),
        ];

        await Write(context, entries);

        Body(context).ShouldBe(
            Oracle(
                options.SerializerOptions,
                [.. entries.Take(200), (string.Empty, "The maximum number of errors has been reached.", null)],
                true));
    }

    [Fact]
    public async Task Fallback_Flushes_A_Large_Body_Along_The_Way()
    {
        var options = new JsonOptions();
        var body = new CountingStream();
        var context = CreateContext(options, int.MaxValue);
        context.Response.Body = body;
        var entries = Enumerable
            .Range(0, 10_000)
            .Select(i => ($"key{i}", $"message {i}", (string?)$"code{i}"))
            .ToArray();

        await Write(context, entries);

        body.Flushes.ShouldBeGreaterThan(5);
        body.ToArray().ShouldBe(Oracle(options.SerializerOptions, entries, true));
    }

    [Fact]
    public async Task Fallback_Stops_At_The_First_Flush_When_The_Client_Has_Gone()
    {
        var pipe = new Pipe();
        var writer = new CountingPipeWriter(pipe.Writer);
        var context = CreateContext(new JsonOptions(), int.MaxValue);
        context.Features.Set<IHttpResponseBodyFeature>(new PipeBodyFeature(writer));
        await pipe.Reader.CompleteAsync();
        var entries = Enumerable
            .Range(0, 10_000)
            .Select(i => ($"key{i}", $"message {i}", (string?)$"code{i}"))
            .ToArray();

        var written = await Write(context, entries);

        written.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        writer.Flushes.ShouldBe(1);
    }

    [Fact]
    public async Task Fallback_Swallows_A_Client_Abort()
    {
        var context = CreateContext(new JsonOptions(), int.MaxValue);
        context.RequestAborted = new CancellationToken(true);

        var written = await Write(context, [("a", "first", null), ("b", "second", null)]);

        written.ShouldBeTrue();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Fallback_Takes_The_App_Writer_Options_And_Key_Policy_But_Not_Its_Naming_Policy()
    {
        var options = new JsonOptions();
        options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.SerializerOptions.WriteIndented = true;
        options.SerializerOptions.IndentSize = 4;
        options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseUpper;
        options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.KebabCaseLower;
        var context = CreateContext(options, int.MaxValue);
        (string Key, string Message, string? Code)[] entries =
        [
            ("lines[0].price", "must be <b>positive</b>", "<b>"),
            ("page", "first", null),
            ("PAGE", "second", null),
            ("page", "third", "Third"),
        ];

        await Write(context, entries);

        Body(context).ShouldBe(Oracle(options.SerializerOptions, entries, true));
        Encoding.UTF8.GetString(Body(context)).ShouldContain("\"LINES[0].PRICE\"");
    }

    private static DefaultHttpContext CreateContext(JsonOptions json, int? maxErrors, bool includeErrorCodes = true)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(json));
        services.Configure<FluentEndpointsOptions>(options =>
        {
            options.IncludeErrorCodes = includeErrorCodes;

            if (maxErrors is { } max)
            {
                options.MaxValidationErrors = max;
            }
        });

        return new()
        {
            RequestServices = services.BuildServiceProvider(),
            Response = { Body = new MemoryStream() },
        };
    }

    private static async Task<bool> Write(HttpContext context, (string Key, string Message, string? Code)[] entries)
    {
        var errors = new RequestErrors();

        foreach (var (key, message, code) in entries)
        {
            errors.Add(key, message, code);
        }

        return await errors.TryWriteAsync(context);
    }

    private static byte[] Body(HttpContext context) => ((MemoryStream)context.Response.Body).ToArray();

    private static byte[] Oracle(
        JsonSerializerOptions options,
        (string Key, string Message, string? Code)[] entries,
        bool includeErrorCodes)
    {
        var problem = new HttpValidationProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
            Title = "One or more validation errors occurred.",
            Status = StatusCodes.Status400BadRequest,
        };

        foreach (var group in entries.GroupBy(entry => entry.Key))
        {
            problem.Errors[group.Key] = [.. group.Select(entry => entry.Message)];
        }

        if (includeErrorCodes)
        {
            problem.Extensions["errorCodes"] = entries
                .GroupBy(entry => entry.Key)
                .ToDictionary(group => group.Key, group => group.Select(entry => entry.Code).ToArray());
        }

        return JsonSerializer.SerializeToUtf8Bytes(problem, options);
    }

    private sealed class CountingStream : MemoryStream
    {
        public int Flushes { get; private set; }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            Flushes++;
            return base.FlushAsync(cancellationToken);
        }
    }

    private sealed class CountingPipeWriter(PipeWriter inner) : PipeWriter
    {
        public int Flushes { get; private set; }

        public override void Advance(int bytes) => inner.Advance(bytes);

        public override Memory<byte> GetMemory(int sizeHint = 0) => inner.GetMemory(sizeHint);

        public override Span<byte> GetSpan(int sizeHint = 0) => inner.GetSpan(sizeHint);

        public override void CancelPendingFlush() => inner.CancelPendingFlush();

        public override void Complete(Exception? exception = null) => inner.Complete(exception);

        public override ValueTask<FlushResult> FlushAsync(CancellationToken cancellationToken = default)
        {
            Flushes++;
            return inner.FlushAsync(cancellationToken);
        }
    }

    private sealed class PipeBodyFeature(PipeWriter writer) : IHttpResponseBodyFeature
    {
        public Stream Stream => writer.AsStream();

        public PipeWriter Writer => writer;

        public void DisableBuffering()
        {
        }

        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SendFileAsync(
            string path,
            long offset,
            long? count,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task CompleteAsync() => Task.CompletedTask;
    }
}
