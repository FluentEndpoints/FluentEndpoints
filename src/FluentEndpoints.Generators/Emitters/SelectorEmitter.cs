using System.CodeDom.Compiler;
using FluentEndpoints.Generators.Models;

namespace FluentEndpoints.Generators.Emitters;

internal static class SelectorEmitter
{
    public static void Write(IndentedTextWriter writer, EndpointTreeNode root, string container)
    {
        writer.WriteLine(
            "/// <summary>Selects which endpoints "
            + "<see cref=\"FluentEndpointsEndpointRouteBuilderExtensions.MapFluentEndpoints"
            + $"(IEndpointRouteBuilder,global::System.Func{{{container}.{root.ClassName},IEndpointGroup}})\"/> maps: "
            + "the whole assembly (<c>x => x</c>) or a namespace node.</summary>");
        WriteNode(writer, root, container);
    }

    private static void WriteNode(IndentedTextWriter writer, EndpointTreeNode node, string container)
    {
        writer.WriteLine($"[GeneratedCode(\"{Constants.ToolName}\", \"{Constants.Version}\")]");
        writer.WriteLine($"internal sealed class {node.ClassName} : IEndpointGroup");
        writer.WriteLine("{");
        writer.Indent++;

        foreach (var child in node.Children)
        {
            writer.Write("public ");

            if (child.Name
                is "Equals"
                or "GetHashCode"
                or "GetType"
                or "ToString"
                or "MemberwiseClone"
                or "ReferenceEquals")
            {
                writer.Write("new ");
            }

            writer.WriteLine($"{child.ClassName} {ParameterEmitter.Identifier(child.Name)} {{ get; }} = new();");
        }

        if (node.Children.Count > 0)
        {
            writer.WriteLineNoTabs(string.Empty);
        }

        WriteMap(writer, node, container);

        foreach (var child in node.Children)
        {
            writer.WriteLineNoTabs(string.Empty);
            WriteNode(writer, child, container);
        }

        writer.Indent--;
        writer.WriteLine("}");
    }

    private static void WriteMap(IndentedTextWriter writer, EndpointTreeNode node, string container)
    {
        writer.WriteLine(
            "void IEndpointGroup.Map(IEndpointRouteBuilder routes, IReadOnlySet<IEndpointGroup>? excluded)");
        writer.WriteLine("{");
        writer.Indent++;

        if (node.Endpoints.Count > 0 || node.Children.Count > 0)
        {
            ParameterEmitter.WriteBranch(writer, "if (excluded?.Contains(this) == true)", "return;");
        }

        foreach (var endpoint in node.Endpoints)
        {
            writer.WriteLine(
                $"global::FluentEndpoints.Generated.{container}."
                + $"{GeneratedNames.MapMethod(endpoint.MetadataName)}(routes);");
        }

        foreach (var child in node.Children)
        {
            writer.WriteLine(
                $"((IEndpointGroup)this.{ParameterEmitter.Identifier(child.Name)}).Map(routes, excluded);");
        }

        writer.Indent--;
        writer.WriteLine("}");
    }
}
