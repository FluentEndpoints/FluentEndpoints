using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints;

/// <summary>Shortcuts that map the endpoint to one HTTP method.</summary>
public static class EndpointBuilderExtensions
{
    extension(IEndpointBuilder builder)
    {
        /// <summary>Maps the endpoint to HTTP GET requests that match <paramref name="pattern"/>.</summary>
        public RouteHandlerBuilder MapGet([StringSyntax("Route")] string pattern)
            => builder.Map(HttpMethod.Get, pattern);

        /// <summary>Maps the endpoint to HTTP PUT requests that match <paramref name="pattern"/>.</summary>
        public RouteHandlerBuilder MapPut([StringSyntax("Route")] string pattern)
            => builder.Map(HttpMethod.Put, pattern);

        /// <summary>Maps the endpoint to HTTP POST requests that match <paramref name="pattern"/>.</summary>
        public RouteHandlerBuilder MapPost([StringSyntax("Route")] string pattern)
            => builder.Map(HttpMethod.Post, pattern);

        /// <summary>Maps the endpoint to HTTP DELETE requests that match <paramref name="pattern"/>.</summary>
        public RouteHandlerBuilder MapDelete([StringSyntax("Route")] string pattern)
            => builder.Map(HttpMethod.Delete, pattern);

        /// <summary>Maps the endpoint to HTTP PATCH requests that match <paramref name="pattern"/>.</summary>
        public RouteHandlerBuilder MapPatch([StringSyntax("Route")] string pattern)
            => builder.Map(HttpMethod.Patch, pattern);
    }
}
