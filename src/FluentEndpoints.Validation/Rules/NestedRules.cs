namespace FluentEndpoints.Validation;

/// <summary>Rules that validate the members of a nested object.</summary>
public static class NestedRules
{
    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule)
    {
        /// <summary>Validates a non-null value with rules declared in place, at this member's path.</summary>
        /// <param name="rules">Declares the rules through its parameter.</param>
        public IRuleBuilder<T, TProperty> ChildRules(Action<IValidationRules<TProperty>> rules)
        {
            ArgumentNullException.ThrowIfNull(rules);
            return rule.SetValidator(new InlineValidator<TProperty>(rules));
        }

        /// <summary>
        /// Validates the value at this member's path with <paramref name="validator"/> when the value is a
        /// <typeparamref name="TDerived"/>; any other value passes.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// <typeparamref name="TDerived"/> is not the member's type or a type derived from it.
        /// </exception>
        public IRuleBuilder<T, TProperty> SetDerivedValidator<TDerived>(IValidator<TDerived> validator)
            where TDerived : TProperty
        {
            ArgumentNullException.ThrowIfNull(validator);
            return ((IRuleChain<T, TProperty>)rule).AddDerivedValidator(() => validator);
        }
    }
}
