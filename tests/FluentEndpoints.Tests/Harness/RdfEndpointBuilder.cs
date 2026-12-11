using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Tests.Harness;

public sealed class RdfEndpointBuilder(IEndpointRouteBuilder routes, Type endpoint) : IEndpointBuilder
{
    public RouteHandlerBuilder Map(HttpMethod method, string pattern)
    {
        var handle = endpoint.GetMethod("Handle")!;
        Func<Delegate, RequestDelegateFactoryOptions, RequestDelegateMetadataResult?, RequestDelegateResult> create =
            (_, options, metadata) => RequestDelegateFactory.Create(
                handle,
                context => context.RequestServices.GetRequiredService(endpoint),
                options,
                metadata);

        return RouteHandlerServices
            .Map(routes, pattern, create, [method.Method], RequestDelegateFactory.InferMetadata, create, handle)
            .WithName(endpoint.Name);
    }
}

public static class RdfMapping
{
    public static void MapWithRdf(
        this IEndpointRouteBuilder routes,
        Assembly assembly,
        Func<Type, bool>? include = null)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type is { IsClass: true, IsAbstract: false }
                && type.IsAssignableTo(typeof(IEndpoint))
                && (include?.Invoke(type) ?? true))
            {
                typeof(RdfMapping)
                    .GetMethod(nameof(Map), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(type)
                    .Invoke(null, [routes]);
            }
        }
    }

    private static void Map<T>(IEndpointRouteBuilder routes)
        where T : IEndpoint
        => T.Map(new RdfEndpointBuilder(routes, typeof(T)));
}
