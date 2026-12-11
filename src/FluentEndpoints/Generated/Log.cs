using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FluentEndpoints.Generated;

internal static partial class Log
{
    public static ILogger Create(HttpContext context)
        => context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("FluentEndpoints");

    [LoggerMessage(
        EventId = 1,
        EventName = "RequestValueRejected",
        Level = LogLevel.Debug,
        Message = "Rejected the request value '{Key}': {Message}")]
    public static partial void RequestValueRejected(ILogger logger, string key, string message);

    [LoggerMessage(
        EventId = 2,
        EventName = "UnexpectedJsonContentType",
        Level = LogLevel.Debug,
        Message = "Expected a supported JSON media type but got \"{ContentType}\".")]
    public static partial void UnexpectedJsonContentType(ILogger logger, string? contentType);

    [LoggerMessage(
        EventId = 3,
        EventName = "RequestBodyIOException",
        Level = LogLevel.Debug,
        Message = "Reading the request body failed with an IOException.")]
    public static partial void RequestBodyIOException(ILogger logger, IOException exception);

    [LoggerMessage(
        EventId = 4,
        EventName = "UnexpectedRequestWithoutBody",
        Level = LogLevel.Debug,
        Message = "Unexpected request without body, failed to read the request body as form.")]
    public static partial void UnexpectedRequestWithoutBody(ILogger logger);

    [LoggerMessage(
        EventId = 5,
        EventName = "InvalidAntiforgeryToken",
        Level = LogLevel.Debug,
        Message = "Invalid anti-forgery token found when reading the request body as form.")]
    public static partial void InvalidAntiforgeryToken(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 6,
        EventName = "UnexpectedFormContentType",
        Level = LogLevel.Debug,
        Message = "Expected a supported form media type but got \"{ContentType}\".")]
    public static partial void UnexpectedFormContentType(ILogger logger, string? contentType);

    [LoggerMessage(
        EventId = 7,
        EventName = "InvalidFormRequestBody",
        Level = LogLevel.Debug,
        Message = "Failed to read the request body as form.")]
    public static partial void InvalidFormRequestBody(ILogger logger, InvalidDataException exception);
}
