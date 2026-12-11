namespace FluentEndpoints.Tests.Endpoints.Parity;

static class Display
{
    public static string Join<T>(T[]? values) => values is null ? "null" : $"[{string.Join('|', values)}]";
}
