using System.Diagnostics.CodeAnalysis;
using FluentEndpoints.Validation;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers validators in dependency injection.</summary>
public static class ValidatorServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers <typeparamref name="TValidator"/> as a singleton, also as <see cref="Validator{T}"/>, and
        /// <see cref="IValidator{T}"/> as a scoped service: the validator bound to the scope it is resolved from.
        /// </summary>
        /// <remarks>The last registration for a type wins.</remarks>
        public IServiceCollection AddValidator<
            T,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator>()
            where TValidator : Validator<T>
        {
            services.TryAddSingleton<TValidator>();
            services.AddSingleton<Validator<T>>(provider => provider.GetRequiredService<TValidator>());
            return services.AddScoped(provider => provider
                .GetRequiredService<Validator<T>>()
                .WithServices(provider));
        }
    }
}
