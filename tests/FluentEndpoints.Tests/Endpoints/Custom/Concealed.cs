using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Secret : IBindableFromHttpContext<Secret>
{
    static ValueTask<Secret?> IBindableFromHttpContext<Secret>.BindAsync(
        HttpContext context,
        ParameterInfo parameter)
        => ValueTask.FromResult<Secret?>(new());
}

sealed class Concealed : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/concealed");

    public string Handle(Secret secret)
        => secret.GetType().Name;
}
