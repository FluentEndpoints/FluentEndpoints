using System.Diagnostics.CodeAnalysis;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

class TrimmableBase
{
    [RequiresUnreferencedCode("Reflects over arbitrary types.")]
    public string BaseHelper() => "base";
}

sealed class Trimmable : TrimmableBase, IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/trimmable");

    public string Handle() => "trimmable";

    [RequiresUnreferencedCode("Reflects over arbitrary types.")]
    public string Helper() => "helper";

    public string Describe([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
        => type.FullName ?? string.Empty;
}
