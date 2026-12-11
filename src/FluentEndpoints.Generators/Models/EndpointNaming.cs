using System;
using System.Collections.Immutable;
using System.Linq;
using FluentEndpoints.Generators.Emitters;

namespace FluentEndpoints.Generators.Models;

internal sealed record EndpointNaming(string MetadataName, string HintName, string EndpointName)
{
    public static EquatableArray<EndpointNaming> Resolve(
        EquatableArray<EndpointIdentity> endpoints,
        string rootNamespace)
    {
        var candidates = endpoints
            .Select(endpoint => new[]
            {
                endpoint.Name,
                string.Join(
                    ".",
                    EndpointTreeNode.RelativeSegments(endpoint.Namespace, rootNamespace).Append(endpoint.Name)),
                endpoint.MetadataName.Replace('+', '.'),
            })
            .ToArray();
        var chosen = new int[candidates.Length];

        while (Enumerable
            .Range(0, candidates.Length)
            .GroupBy(i => candidates[i][chosen[i]], StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .SelectMany(group => group)
            .Where(i => chosen[i] < candidates[i].Length - 1)
            .ToArray() is { Length: > 0 } shared)
        {
            foreach (var i in shared)
            {
                chosen[i]++;
            }
        }

        var metadataNames = endpoints.ToLookup(endpoint => endpoint.MetadataName, StringComparer.OrdinalIgnoreCase);

        return new EquatableArray<EndpointNaming>(
            endpoints
                .Select((endpoint, i) => new EndpointNaming(
                    endpoint.MetadataName,
                    GeneratedNames.EndpointHintName(
                        endpoint.MetadataName,
                        metadataNames[endpoint.MetadataName].Count() > 1),
                    candidates[i][chosen[i]]))
                .Where((naming, i) => naming.EndpointName != endpoints[i].Name
                    || naming.HintName != GeneratedNames.EndpointHintName(naming.MetadataName, caseCollision: false))
                .OrderBy(naming => naming.MetadataName, StringComparer.Ordinal)
                .ToImmutableArray());
    }
}
