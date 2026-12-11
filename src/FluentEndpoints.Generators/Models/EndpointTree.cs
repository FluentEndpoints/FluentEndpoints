using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentEndpoints.Generators.Models;

internal sealed class EndpointTreeNode
{
    public const string EndpointsSegment = "Endpoints";

    private EndpointTreeNode(string name, EndpointTreeNode? parent)
    {
        Name = name;
        Parent = parent;
        ClassName = (name.Length == 0 ? EndpointsSegment : name) + "Group";
    }

    private EndpointTreeNode? Parent { get; }

    public string Name { get; }

    public string ClassName { get; private set; }

    public List<EndpointTreeNode> Children { get; } = [];

    public List<EndpointIdentity> Endpoints { get; } = [];

    public static EndpointTreeNode Build(IEnumerable<EndpointIdentity> endpoints, string rootNamespace)
    {
        var root = new EndpointTreeNode(string.Empty, null);

        foreach (var endpoint in endpoints)
        {
            var node = root;
            var segments = RelativeSegments(endpoint.Namespace, rootNamespace);

            for (var depth = 0; depth < segments.Length; depth++)
            {
                var child = node.Children.FirstOrDefault(c => c.Name == segments[depth]);
                if (child is null)
                {
                    child = new EndpointTreeNode(segments[depth], node);
                    node.Children.Add(child);
                }

                node = child;
            }

            node.Endpoints.Add(endpoint);
        }

        root.AvoidClashes();

        return root;
    }

    private void AvoidClashes()
    {
        var name = ClassName;

        for (var number = 2; Clashes(); number++)
        {
            ClassName = name + number;
        }

        foreach (var child in Children)
        {
            child.AvoidClashes();
        }
    }

    private bool Clashes()
    {
        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.ClassName == ClassName)
            {
                return true;
            }
        }

        return ClassName == "IEndpointGroup"
            || (Parent?.Children.Any(c => c.Name == ClassName) ?? false)
            || Children.Any(c => c.Name == ClassName);
    }

    public static string SafeNamespace(string name)
        => string.Join(
            ".",
            name
                .Split('.')
                .Select(segment =>
                {
                    var safe = string.Concat(segment.Select(c => char.IsLetterOrDigit(c) ? c : '_'));

                    return safe.Length > 0 && char.IsDigit(safe[0]) ? $"_{safe}" : safe;
                }));

    internal static string[] RelativeSegments(string @namespace, string rootNamespace)
    {
        if (@namespace.Length == 0)
        {
            return [];
        }

        var endpointsRoot = rootNamespace.Length == 0 ? EndpointsSegment : $"{rootNamespace}.{EndpointsSegment}";

        var relative = Strip(@namespace, endpointsRoot)
            ?? Strip(@namespace, rootNamespace)
            ?? Strip(@namespace, EndpointsSegment)
            ?? @namespace;

        return relative.Length == 0 ? [] : relative.Split('.');
    }

    private static string? Strip(string ns, string prefix)
    {
        if (prefix.Length == 0)
        {
            return null;
        }

        if (ns == prefix)
        {
            return string.Empty;
        }

        return ns.StartsWith(prefix + ".", StringComparison.Ordinal)
            ? ns.Substring(prefix.Length + 1)
            : null;
    }
}
