using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

abstract class Bindable<T> : IBindableFromHttpContext<T>
    where T : Bindable<T>, new()
{
    public static ValueTask<T?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<T?>(new T());
}

sealed class Shared : Bindable<Shared>;

sealed class Based : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/based");

    public string Handle(Shared shared)
        => shared.GetType().Name;
}
