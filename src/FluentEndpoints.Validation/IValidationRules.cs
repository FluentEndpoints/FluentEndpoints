using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// Declares rules in one scope, such as a <see cref="Validator{T}.When(Func{T,bool},Action{IValidationRules{T}})"/> or
/// <see cref="NestedRules.ChildRules"/> block or the delegate of an <see cref="InlineValidator{T}"/>.
/// </summary>
[SuppressMessage(
    "ApiDesign",
    "RS0026",
    Justification = "The only optional parameter is the compiler-filled [CallerArgumentExpression], and the " +
                    "overloads differ by a Nullable<T> selector.")]
public interface IValidationRules<T>
{
    /// <summary>Starts a rule chain for one member of the validated type.</summary>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Name</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    IRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null);

    /// <summary>Starts a rule chain for every item of a collection member.</summary>
    /// <param name="selector">Returns one collection member of its parameter.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null);

    /// <summary>
    /// Starts a rule chain for a nullable value-type member of the validated type, typed on the underlying type.
    /// </summary>
    /// <typeparam name="TProperty">The underlying type of the member.</typeparam>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Rating</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    /// <remarks>
    /// When the member is <see langword="null"/>, the rules are skipped, except <c>NotEmpty</c> and
    /// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail.
    /// </remarks>
    INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TProperty : struct;

    /// <summary>
    /// Starts a rule chain for every item of a collection member whose items are of a nullable value type, typed on the
    /// underlying type.
    /// </summary>
    /// <typeparam name="TItem">The underlying type of the collection items.</typeparam>
    /// <param name="selector">Returns one collection member of its parameter.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    /// <remarks>
    /// For a <see langword="null"/> item, the rules are skipped, except <c>NotEmpty</c> and
    /// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail.
    /// </remarks>
    INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TItem : struct;

    /// <summary>Runs the rules of another validator of the same type at the same path.</summary>
    void Include(IValidator<T> validator);

    /// <summary>
    /// Runs the rules of another validator of the same type at the same path, as one shared instance.
    /// </summary>
    void Include<TValidator>() where TValidator : IValidator<T>, new();
}
