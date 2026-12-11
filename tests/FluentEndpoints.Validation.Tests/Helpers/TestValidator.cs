using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation.Tests.Helpers;

internal sealed class TestValidator<T> : Validator<T>
{
    public TestValidator(Action<TestValidator<T>> configure) => configure(this);

    public new IRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null) =>
        base.RuleFor(selector, expression);

    public new ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null) =>
        base.RuleForEach(selector, expression);

    public new INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TProperty : struct =>
        base.RuleFor(selector, expression);

    public new INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TItem : struct =>
        base.RuleForEach(selector, expression);

    public new IValidationRules<T> When(Func<T, bool> condition) => base.When(condition);

    public new IConditionBuilder<T> When(Func<T, bool> condition, Action<IValidationRules<T>> rules) =>
        base.When(condition, rules);

    public new IValidationRules<T> WhenAsync(Func<T, CancellationToken, ValueTask<bool>> condition) =>
        base.WhenAsync(condition);

    public new IValidationRules<T> WhenAsync<TService>(
        Func<T, TService, CancellationToken, ValueTask<bool>> condition)
        where TService : class =>
        base.WhenAsync(condition);

    public new IValidationRules<T> WhenAsync<TService1, TService2>(
        Func<T, TService1, TService2, CancellationToken, ValueTask<bool>> condition)
        where TService1 : class
        where TService2 : class =>
        base.WhenAsync(condition);

    public new IValidationRules<T> WhenAsync<TService1, TService2, TService3>(
        Func<T, TService1, TService2, TService3, CancellationToken, ValueTask<bool>> condition)
        where TService1 : class
        where TService2 : class
        where TService3 : class =>
        base.WhenAsync(condition);

    public new IValidationRules<T> WhenValid() => base.WhenValid();

    public new void WhenValid(Action<IValidationRules<T>> rules) => base.WhenValid(rules);

    public new void Include(IValidator<T> validator) => base.Include(validator);

    public new void Include<TValidator>() where TValidator : IValidator<T>, new() => base.Include<TValidator>();
}
