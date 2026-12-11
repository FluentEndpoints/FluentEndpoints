using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints;

/// <summary>Maps the endpoint that is being built. <see cref="IEndpoint.Map"/> receives it.</summary>
public interface IEndpointBuilder
{
    /// <summary>Maps the endpoint to an HTTP method and a route pattern, as in a minimal API.</summary>
    RouteHandlerBuilder Map(HttpMethod method, [StringSyntax("Route")] string pattern);
}
