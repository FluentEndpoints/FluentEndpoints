using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace FluentEndpoints.Generated;

internal sealed class ProblemJsonOptionsSetup : IPostConfigureOptions<JsonOptions>
{
    public void PostConfigure(string? name, JsonOptions options)
        => options.SerializerOptions.TypeInfoResolverChain.Add(ProblemJsonContext.Default);
}
