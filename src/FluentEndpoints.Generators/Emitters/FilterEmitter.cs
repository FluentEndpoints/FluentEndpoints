using System.CodeDom.Compiler;
using System.Linq;
using FluentEndpoints.Generators.Models;

namespace FluentEndpoints.Generators.Emitters;

internal static class FilterEmitter
{
    public static void WritePipeline(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var isAsync = endpoint.Response.Awaitable != Awaitable.None;
        var (open, close) = ResponseEmitter.Call(endpoint.Response, "endpoint");
        var (returnOpen, returnClose) = isAsync ? ("return ", ";") : ("return ValueTask.FromResult<object?>(", ");");

        writer.WriteLine(
            "var pipeline = EndpointFilters.Build(options, HandleMethod, "
            + (isAsync ? "static async context =>" : "static context =>"));
        writer.WriteLine("{");
        writer.Indent++;
        writer.WriteLine("var endpoint = context.HttpContext.RequestServices.GetRequiredService<Endpoint>();");

        if (endpoint.Response.Kind == ResponseKind.Void)
        {
            WriteCall(open, $"{close};");
            writer.WriteLine($"{returnOpen}Results.Empty{returnClose}");
        }
        else
        {
            WriteCall(
                returnOpen + (endpoint.Response.Kind == ResponseKind.Object ? "(object?)" : string.Empty) + open,
                close + returnClose);
        }

        writer.Indent--;
        writer.WriteLine("});");
        writer.WriteLineNoTabs(string.Empty);

        void WriteCall(string head, string tail)
        {
            writer.Write(head);
            writer.Indent++;

            for (var i = 0; i < endpoint.Parameters.Count; i++)
            {
                if (endpoint.Parameters.Count > 1)
                {
                    writer.WriteLine(i == 0 ? string.Empty : ",");
                }

                writer.Write(
                    $"context.GetArgument<{endpoint.Parameters[i].Type}>({i})"
                    + (endpoint.Parameters[i].DisallowsNull ? "!" : string.Empty));
            }

            writer.WriteLine(tail);
            writer.Indent--;
        }
    }

    public static void WriteCall(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var parameters = endpoint.Parameters;
        var arguments = string.Join(", ", parameters.Select(ParameterEmitter.Argument));
        var invocationContext = parameters.Count switch
        {
            0 => "EndpointFilterInvocationContext.Create(httpContext)",
            <= 8 => $"EndpointFilterInvocationContext.Create(httpContext, {arguments})",
            _ => $"new DefaultEndpointFilterInvocationContext(httpContext, {arguments})",
        };

        writer.WriteLine($"var result = await pipeline.InvokeAsync({invocationContext});");
        writer.WriteLine("await pipeline.WriteAsync(httpContext, result);");
    }
}
