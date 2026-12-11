using System.CodeDom.Compiler;
using System.Linq;
using FluentEndpoints.Generators.Models;

namespace FluentEndpoints.Generators.Emitters;

internal static class ResponseEmitter
{
    public static void WriteTypeInfo(IndentedTextWriter writer, ResponseModel response)
    {
        if (response.JsonType is null)
        {
            return;
        }

        writer.WriteLine($"var responseTypeInfo = EndpointJson.TypeInfo<{response.JsonType}>(options);");
        writer.WriteLineNoTabs(string.Empty);
    }

    public static void Write(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var (open, close) = Call(endpoint.Response, "endpoint");
        var call = open + string.Join(", ", endpoint.Parameters.Select(ParameterEmitter.Argument)) + close;

        if (endpoint.Response.Awaitable != Awaitable.None && endpoint.Response.Kind != ResponseKind.Void)
        {
            writer.WriteLine($"var value = {call};");
            call = "value";
        }

        writer.WriteLine(endpoint.Response.Kind switch
        {
            ResponseKind.Text => $"await ResponseWriter.WriteTextAsync(httpContext, {call});",
            ResponseKind.Result => $"await ResponseWriter.ExecuteAsync(httpContext, {call});",
            ResponseKind.Json => $"await ResponseWriter.WriteJsonAsync(httpContext, {call}, responseTypeInfo);",
            ResponseKind.Object
                => $"await ResponseWriter.WriteObjectAsync(httpContext, (object?){call}, responseTypeInfo);",
            _ => $"{call};",
        });
    }

    public static (string Open, string Close) Call(ResponseModel response, string receiver)
        => response.Awaitable switch
        {
            Awaitable.None => ($"{receiver}.Handle(", ")"),
            Awaitable.ValueTask => ($"await {receiver}.Handle(", ")"),
            _ => ($"await EndpointTask.NotNull({receiver}.Handle(", "))"),
        };
}
