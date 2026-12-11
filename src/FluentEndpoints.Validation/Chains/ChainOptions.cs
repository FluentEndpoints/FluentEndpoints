namespace FluentEndpoints.Validation;

/// <summary>Options for a whole rule chain.</summary>
public static class ChainOptions
{
    extension<T, TProperty>(IRuleBuilder<T, TProperty> rule)
    {
        /// <summary>
        /// Stops the chain after the first rule, <c>SetValidator</c> or <see cref="NestedRules.ChildRules"/> step that
        /// adds a failure.
        /// </summary>
        public IRuleBuilder<T, TProperty> StopOnFirstFailure()
        {
            Chain(rule).SetStopOnFirstFailure();
            return rule;
        }

        /// <summary>Sets the display name that <c>{PropertyName}</c> shows in the chain's messages.</summary>
        public IRuleBuilder<T, TProperty> WithName(string displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }

        /// <summary>
        /// Sets the display name that <c>{PropertyName}</c> shows in the chain's messages, computed from the object
        /// that the member belongs to.
        /// </summary>
        /// <remarks>The function runs each time the name is read.</remarks>
        public IRuleBuilder<T, TProperty> WithName(Func<T, string> displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }
    }

    extension<T, TProperty>(IRuleOptions<T, TProperty> rule)
    {
        /// <summary>
        /// Stops the chain after the first rule, <c>SetValidator</c> or <see cref="NestedRules.ChildRules"/> step that
        /// adds a failure.
        /// </summary>
        public IRuleOptions<T, TProperty> StopOnFirstFailure()
        {
            Chain(rule).SetStopOnFirstFailure();
            return rule;
        }

        /// <summary>Sets the display name that <c>{PropertyName}</c> shows in the chain's messages.</summary>
        public IRuleOptions<T, TProperty> WithName(string displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }

        /// <summary>
        /// Sets the display name that <c>{PropertyName}</c> shows in the chain's messages, computed from the object
        /// that the member belongs to.
        /// </summary>
        /// <remarks>The function runs each time the name is read.</remarks>
        public IRuleOptions<T, TProperty> WithName(Func<T, string> displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }
    }

    extension<T, TProperty>(INullableRuleBuilder<T, TProperty> rule) where TProperty : struct
    {
        /// <summary>
        /// Stops the chain after the first rule, <c>SetValidator</c> or <see cref="NestedRules.ChildRules"/> step that
        /// adds a failure.
        /// </summary>
        public INullableRuleBuilder<T, TProperty> StopOnFirstFailure()
        {
            Chain(rule).SetStopOnFirstFailure();
            return rule;
        }

        /// <summary>Sets the display name that <c>{PropertyName}</c> shows in the chain's messages.</summary>
        public INullableRuleBuilder<T, TProperty> WithName(string displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }

        /// <summary>
        /// Sets the display name that <c>{PropertyName}</c> shows in the chain's messages, computed from the object
        /// that the member belongs to.
        /// </summary>
        /// <remarks>The function runs each time the name is read.</remarks>
        public INullableRuleBuilder<T, TProperty> WithName(Func<T, string> displayName)
        {
            Chain(rule).SetDisplayName(displayName);
            return rule;
        }
    }

    private static IRuleChain<T, TProperty> Chain<T, TProperty>(IRuleBuilder<T, TProperty> rule) =>
        (IRuleChain<T, TProperty>)rule;
}
