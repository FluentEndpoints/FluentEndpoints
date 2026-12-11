namespace FluentEndpoints.Validation;

/// <summary>
/// Rules whose predicate takes services, named by the lambda's parameter types as in a minimal API handler.
/// </summary>
public static class ServiceRules
{
    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule)
    {
        /// <summary>
        /// Fails when <paramref name="predicate"/>, which also receives a service, returns <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> Must<TService>(Func<TProperty, TService, bool> predicate)
            where TService : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.Must((value, context) => predicate(value, context.GetRequiredService<TService>()));
        }

        /// <summary>
        /// Fails when <paramref name="predicate"/>, which also receives two services, returns
        /// <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> Must<TService1, TService2>(
            Func<TProperty, TService1, TService2, bool> predicate)
            where TService1 : class
            where TService2 : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.Must((value, context) => predicate(
                value,
                context.GetRequiredService<TService1>(),
                context.GetRequiredService<TService2>()));
        }

        /// <summary>
        /// Fails when <paramref name="predicate"/>, which also receives three services, returns
        /// <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> Must<TService1, TService2, TService3>(
            Func<TProperty, TService1, TService2, TService3, bool> predicate)
            where TService1 : class
            where TService2 : class
            where TService3 : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.Must((value, context) => predicate(
                value,
                context.GetRequiredService<TService1>(),
                context.GetRequiredService<TService2>(),
                context.GetRequiredService<TService3>()));
        }

        /// <summary>
        /// Fails when the asynchronous <paramref name="predicate"/>, which also receives a service, returns
        /// <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> MustAsync<TService>(
            Func<TProperty, TService, CancellationToken, ValueTask<bool>> predicate)
            where TService : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.MustAsync((value, context, cancellationToken) =>
                predicate(value, context.GetRequiredService<TService>(), cancellationToken));
        }

        /// <summary>
        /// Fails when the asynchronous <paramref name="predicate"/>, which also receives two services, returns
        /// <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> MustAsync<TService1, TService2>(
            Func<TProperty, TService1, TService2, CancellationToken, ValueTask<bool>> predicate)
            where TService1 : class
            where TService2 : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.MustAsync((value, context, cancellationToken) => predicate(
                value,
                context.GetRequiredService<TService1>(),
                context.GetRequiredService<TService2>(),
                cancellationToken));
        }

        /// <summary>
        /// Fails when the asynchronous <paramref name="predicate"/>, which also receives three services, returns
        /// <see langword="false"/>.
        /// </summary>
        /// <param name="predicate">Never receives <see langword="null"/>.</param>
        /// <remarks>Without services the rule throws <see cref="InvalidOperationException"/> when it runs.</remarks>
        public IRuleOptions<T, TProperty> MustAsync<TService1, TService2, TService3>(
            Func<TProperty, TService1, TService2, TService3, CancellationToken, ValueTask<bool>> predicate)
            where TService1 : class
            where TService2 : class
            where TService3 : class
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return rule.MustAsync((value, context, cancellationToken) => predicate(
                value,
                context.GetRequiredService<TService1>(),
                context.GetRequiredService<TService2>(),
                context.GetRequiredService<TService3>(),
                cancellationToken));
        }
    }
}
