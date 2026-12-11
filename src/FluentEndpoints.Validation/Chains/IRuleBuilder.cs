using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// A chain of rules for one value. Rules run in declaration order and every failure is reported, unless the chain
/// calls <c>StopOnFirstFailure</c>.
/// </summary>
/// <remarks>
/// When the value is <see langword="null"/>, only <c>NotNull</c> and <c>NotEmpty</c> run; every other rule is skipped
/// and counts as passed.
/// </remarks>
[SuppressMessage(
    "ApiDesign",
    "RS0026",
    Justification = "The only optional parameter is the compiler-filled [CallerArgumentExpression], and the " +
                    "overloads differ by a Nullable<T> selector.")]
public interface IRuleBuilder<T, out TProperty>
{
    /// <summary>Fails when <paramref name="predicate"/> returns <see langword="false"/>.</summary>
    /// <param name="predicate">Never receives <see langword="null"/>.</param>
    /// <remarks>The default message is <c>'{PropertyName}' is invalid.</c> and there is no error code.</remarks>
    IRuleOptions<T, TProperty> Must(Func<TProperty, bool> predicate);

    /// <summary>
    /// Fails when <paramref name="predicate"/>, which also receives the context, returns <see langword="false"/>.
    /// </summary>
    /// <param name="predicate">Never receives <see langword="null"/>.</param>
    IRuleOptions<T, TProperty> Must(Func<TProperty, RuleContext<T>, bool> predicate);

    /// <summary>Fails when the asynchronous <paramref name="predicate"/> returns <see langword="false"/>.</summary>
    /// <param name="predicate">Never receives <see langword="null"/>.</param>
    IRuleOptions<T, TProperty> MustAsync(Func<TProperty, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>
    /// Fails when the asynchronous <paramref name="predicate"/>, which also receives the context, returns
    /// <see langword="false"/>.
    /// </summary>
    /// <param name="predicate">Never receives <see langword="null"/>.</param>
    IRuleOptions<T, TProperty> MustAsync(Func<TProperty, RuleContext<T>, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>Runs custom code that reports failures with <see cref="RuleContext{T}.AddFailure"/>.</summary>
    /// <param name="rule">Never receives <see langword="null"/>.</param>
    IRuleBuilder<T, TProperty> Custom(Action<TProperty, RuleContext<T>> rule);

    /// <summary>
    /// Runs asynchronous custom code that reports failures with <see cref="RuleContext{T}.AddFailure"/>.
    /// </summary>
    /// <param name="rule">Never receives <see langword="null"/>.</param>
    IRuleBuilder<T, TProperty> CustomAsync(Func<TProperty, RuleContext<T>, CancellationToken, ValueTask> rule);

    /// <summary>Validates a non-null value with another validator, at this member's path.</summary>
    IRuleBuilder<T, TProperty> SetValidator(IValidator<TProperty> validator);

    /// <summary>
    /// Validates the value at this member's path with one shared instance of <typeparamref name="TValidator"/>,
    /// created on first use, so recursive data works.
    /// </summary>
    IRuleBuilder<T, TProperty> SetValidator<TValidator>() where TValidator : IValidator<TProperty>, new();

    /// <summary>
    /// Validates the value at this member's path with one shared instance of <typeparamref name="TValidator"/>,
    /// created on first use, when the value is a <typeparamref name="TDerived"/>; any other value passes.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// <typeparamref name="TDerived"/> is not the member's type or a type derived from it.
    /// </exception>
    IRuleBuilder<T, TProperty> SetDerivedValidator<TDerived, TValidator>()
        where TValidator : IValidator<TDerived>, new();

    /// <summary>Starts the next chain, in the same scope as this one, for another member.</summary>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Name</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    IRuleBuilder<T, TNext> RuleFor<TNext>(
        Func<T, TNext?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null);

    /// <summary>Starts the next chain, in the same scope as this one, for every item of a collection member.</summary>
    /// <param name="selector">Returns one collection member of its parameter.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null);

    /// <summary>
    /// Starts the next chain, in the same scope as this one, for a nullable value-type member, typed on the underlying
    /// type.
    /// </summary>
    /// <typeparam name="TNext">The underlying type of the member.</typeparam>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Rating</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    /// <remarks>
    /// When the member is <see langword="null"/>, the rules are skipped, except <c>NotEmpty</c> and
    /// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail.
    /// </remarks>
    INullableRuleBuilder<T, TNext> RuleFor<TNext>(
        Func<T, TNext?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TNext : struct;

    /// <summary>
    /// Starts the next chain, in the same scope as this one, for every item of a collection member whose items are of a
    /// nullable value type, typed on the underlying type.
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
}

/// <summary>A rule chain with options for its last rule.</summary>
public interface IRuleOptions<T, out TProperty> : IRuleBuilder<T, TProperty>
{
    /// <summary>Sets the rule's message, which replaces its default.</summary>
    /// <remarks>
    /// <c>{PropertyName}</c> becomes the display name, and a key of the rule's default message, as <c>{limit}</c> or
    /// <c>{limit:N1}</c>, becomes its value. <c>{{PropertyName}}</c> and <c>{{limit}}</c> write the placeholder as
    /// text; anything else, a rejected format included, stays as written.
    /// </remarks>
    IRuleOptions<T, TProperty> WithMessage(string message);

    /// <summary>
    /// Builds the rule's message from the object that the member belongs to and the value; the text is reported as
    /// returned.
    /// </summary>
    /// <remarks>
    /// A presence rule that fails on <see langword="null"/> has no value to pass and reports its text message instead.
    /// </remarks>
    IRuleOptions<T, TProperty> WithMessage(Func<T, TProperty, string> messageFactory);

    /// <summary>
    /// Sets the text of the rule's default message and keeps the values of its previous default, such as the limit
    /// of a built-in rule.
    /// </summary>
    /// <remarks>
    /// <c>WithMessage</c>, before or after it, and an <see cref="IValidationMessageProvider"/> text for the rule's
    /// error code replace it. Placeholders work as in <see cref="WithMessage(string)"/>.
    /// </remarks>
    IRuleOptions<T, TProperty> WithDefaultMessage(string message);

    /// <summary>
    /// Sets the rule's default message as an interpolated string, such as
    /// <c>ctx => $"'{ctx.PropertyName}' must be a multiple of {factor}."</c>.
    /// </summary>
    /// <remarks>
    /// Each placeholder other than <c>ctx.PropertyName</c> is keyed by its expression, so a text from
    /// <see cref="WithMessage(string)"/> or an <see cref="IValidationMessageProvider"/> shows it as <c>{factor}</c>.
    /// Values are written in the invariant culture. The delegate runs when a failure first needs the message; keep it
    /// pure.
    /// </remarks>
    IRuleOptions<T, TProperty> WithDefaultMessage(Func<RuleMessageContext, RuleMessage> message);

    /// <summary>Sets the error code that the rule reports.</summary>
    IRuleOptions<T, TProperty> WithErrorCode(string errorCode);

    /// <summary>Attaches metadata to the rule, which <see cref="Validator{T}.Describe"/> returns.</summary>
    IRuleOptions<T, TProperty> WithMetadata(IRuleMetadata metadata);
}

/// <summary>A rule chain that applies its rules to every item of a collection.</summary>
public interface ICollectionRuleBuilder<T, out TItem> : IRuleBuilder<T, TItem>
{
    /// <summary>
    /// Keeps only the items that <paramref name="predicate"/> accepts; failures keep the original index.
    /// </summary>
    /// <param name="predicate">
    /// Not called for <see langword="null"/> items, which still reach <c>NotNull</c> and <c>NotEmpty</c>.
    /// </param>
    IRuleBuilder<T, TItem> Where(Func<TItem, bool> predicate);
}

/// <summary>A rule chain for a nullable value-type member, typed on the underlying type.</summary>
/// <typeparam name="T">The type of the object that the member belongs to.</typeparam>
/// <typeparam name="TProperty">The underlying type of the member.</typeparam>
/// <remarks>
/// When the member is <see langword="null"/>, the rules are skipped, except <c>NotEmpty</c> and
/// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail. <c>NotNull</c>
/// and <see cref="PresenceRules.Null{T,TProperty}(INullableRuleBuilder{T,TProperty})"/> come before every other step;
/// only <c>StopOnFirstFailure</c>, <c>WithName</c> and, on <c>RuleForEach</c>, <c>Where</c> may precede them.
/// </remarks>
public interface INullableRuleBuilder<T, TProperty> : IRuleBuilder<T, TProperty>
    where TProperty : struct;

/// <summary>
/// A rule chain that applies its rules to every item of a collection whose items are of a nullable value type, typed
/// on the underlying type.
/// </summary>
/// <typeparam name="T">The type of the object that the member belongs to.</typeparam>
/// <typeparam name="TItem">The underlying type of the collection items.</typeparam>
public interface INullableCollectionRuleBuilder<T, TItem> : INullableRuleBuilder<T, TItem>
    where TItem : struct
{
    /// <summary>
    /// Keeps only the items that <paramref name="predicate"/> accepts; failures keep the original index.
    /// </summary>
    /// <param name="predicate">
    /// Not called for <see langword="null"/> items, which still reach <c>NotNull</c> and <c>NotEmpty</c>.
    /// </param>
    INullableRuleBuilder<T, TItem> Where(Func<TItem, bool> predicate);
}
