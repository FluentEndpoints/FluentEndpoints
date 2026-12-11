namespace FluentEndpoints.Validation;

internal static class PropertyPaths
{
    public static string Combine(string prefix, string member, int index = -1)
    {
        if (index < 0)
        {
            return prefix.Length == 0 ? member : member.Length == 0 ? prefix : $"{prefix}.{member}";
        }

        return prefix.Length == 0 || member.Length == 0 ? $"{prefix}{member}[{index}]" : $"{prefix}.{member}[{index}]";
    }

    public static string Append(string path, string relative) =>
        relative.Length == 0 ? path
        : path.Length == 0 ? relative
        : relative[0] == '[' ? path + relative
        : $"{path}.{relative}";
}
