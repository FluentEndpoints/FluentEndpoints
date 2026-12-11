using Microsoft.AspNetCore.Builder;

namespace FluentEndpoints;

/// <summary>Chooses the validator of an endpoint.</summary>
public static class ValidationExtensions
{
    extension(RouteHandlerBuilder builder)
    {
        /// <summary>
        /// Picks <typeparamref name="TValidator"/> to validate the endpoint's parameters of the type it validates,
        /// in place of the validator registered for that type.
        /// </summary>
        /// <remarks>
        /// A choice that fits no parameter of the endpoint fails when ASP.NET builds the endpoint, usually on the first
        /// request.
        /// </remarks>
        public RouteHandlerBuilder AddValidation<TValidator>() where TValidator : class
            => builder.WithMetadata(new ValidatorMetadata(typeof(TValidator)));
    }

    extension(IEndpointConventionBuilder builder)
    {
        /// <summary>
        /// Picks <typeparamref name="TValidator"/> to validate the endpoint's parameters of the type it validates,
        /// in place of the validator registered for that type. Use it after conventions that return
        /// <see cref="IEndpointConventionBuilder"/>.
        /// </summary>
        /// <remarks>
        /// The choice belongs to one endpoint: on a group, every endpoint without a parameter of that type fails when
        /// ASP.NET builds it, usually on the first request.
        /// </remarks>
        public IEndpointConventionBuilder AddValidation<TValidator>() where TValidator : class
            => builder.WithMetadata(new ValidatorMetadata(typeof(TValidator)));
    }
}
