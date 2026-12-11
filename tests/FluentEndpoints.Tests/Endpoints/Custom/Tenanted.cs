using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Custom;

sealed class Tenant(string name) : IBindableFromHttpContext<Tenant>
{
    public string Name => name;

    public static ValueTask<Tenant?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Tenant?>(
            context.Request.Headers.TryGetValue("X-Tenant", out var value)
                ? new($"{value}@{parameter.Name}")
                : null);
}

sealed class Tenanted : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/custom/tenanted");

    public string Handle(Tenant tenant)
        => tenant.Name;
}
