using System.Text;

namespace FluentEndpoints.Generators.Emitters;

internal static class GeneratedNames
{
    public static string AssemblyClass(string assemblyName) => Identifier("Assembly", assemblyName);

    public static string MapMethod(string metadataName) => Identifier("Map", metadataName);

    public static string KeyMapField(string type) => Identifier("Json", type.Replace("global::", string.Empty));

    public static string EndpointHintName(string metadataName, bool caseCollision)
    {
        if (!caseCollision)
        {
            return $"{metadataName}.Endpoint.g.cs";
        }

        var hash = 2166136261u;
        foreach (var c in metadataName)
        {
            hash = (hash ^ c) * 16777619;
        }

        return $"{metadataName}-{hash:x8}.Endpoint.g.cs";
    }

    private static string Identifier(string prefix, string name)
    {
        var identifier = new StringBuilder(prefix).Append('_');

        foreach (var c in name)
        {
            if (char.IsLetterOrDigit(c))
            {
                identifier.Append(c);
            }
            else if (c == '.')
            {
                identifier.Append('_');
            }
            else
            {
                identifier.Append($"_{(int)c}_");
            }
        }

        return identifier.ToString();
    }
}
