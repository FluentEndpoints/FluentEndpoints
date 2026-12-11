using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace FluentEndpoints.Validation;

/// <summary>
/// The base class of validators, whose rules are declared in the constructor. A constructed validator does not change
/// and is thread-safe.
/// </summary>
/// <remarks>
/// The first <c>ValidateAsync</c> or <see cref="Describe"/> call freezes the validator: after it, declaring a rule or
/// changing one throws <see cref="InvalidOperationException"/>.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// sealed class OrderValidator : Validator<Order>
/// {
///     public OrderValidator()
///     {
///         RuleFor(x => x.Name)
///             .NotEmpty()
///             .MaxLength(100);
///
///         RuleForEach(x => x.Items)
///             .ChildRules(item => item.RuleFor(x => x.Price).GreaterThan(0));
///     }
/// }
/// ]]></code>
/// </example>
[SuppressMessage(
    "ApiDesign",
    "RS0026",
    Justification = "The only optional parameter is the compiler-filled [CallerArgumentExpression], and the " +
                    "overloads differ by a Nullable<T> selector.")]
public abstract class Validator<T> : IValidator<T>, IRuleNode<T>
{
    internal RuleSet<T> Rules { get; } = new();

    /// <summary>
    /// Starts a rule chain for one member of <typeparamref name="T"/>, or for <typeparamref name="T"/> itself with
    /// <c>x => x</c>.
    /// </summary>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Name</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    protected IRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null) =>
        Rules.RuleFor(selector, expression);

    /// <summary>Starts a rule chain for every item of a collection member, at the path <c>Items[i]</c>.</summary>
    /// <param name="selector">Returns one collection member of its parameter.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    protected ICollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null) =>
        Rules.RuleForEach(selector, expression);

    /// <summary>
    /// Starts a rule chain for a nullable value-type member of <typeparamref name="T"/>, typed on the underlying type.
    /// </summary>
    /// <typeparam name="TProperty">The underlying type of the member.</typeparam>
    /// <param name="selector">Returns its parameter or one member of it, such as <c>x => x.Rating</c>.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    /// <remarks>
    /// When the member is <see langword="null"/>, the rules are skipped, except <c>NotEmpty</c> and
    /// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail.
    /// <c><![CDATA[RuleFor<int?>(x => x.Rating)]]></c> keeps the nullable type.
    /// </remarks>
    protected INullableRuleBuilder<T, TProperty> RuleFor<TProperty>(
        Func<T, TProperty?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TProperty : struct =>
        Rules.RuleFor(selector, expression);

    /// <summary>
    /// Starts a rule chain for every item of a collection member whose items are of a nullable value type, at the path
    /// <c>Items[i]</c>, typed on the underlying type.
    /// </summary>
    /// <typeparam name="TItem">The underlying type of the collection items.</typeparam>
    /// <param name="selector">Returns one collection member of its parameter.</param>
    /// <param name="expression">Supplied by the compiler; do not pass it.</param>
    /// <remarks>
    /// For a <see langword="null"/> item, the rules are skipped, except <c>NotEmpty</c> and
    /// <see cref="PresenceRules.NotNull{T,TProperty}(INullableRuleBuilder{T,TProperty})"/>, which fail.
    /// </remarks>
    protected INullableCollectionRuleBuilder<T, TItem> RuleForEach<TItem>(
        Func<T, IEnumerable<TItem?>?> selector,
        [CallerArgumentExpression(nameof(selector))] string? expression = null)
        where TItem : struct =>
        Rules.RuleForEach(selector, expression);

    /// <summary>
    /// Makes the rules added through the result run only when <paramref name="condition"/> returns
    /// <see langword="true"/>.
    /// </summary>
    /// <remarks>The condition runs once per chain.</remarks>
    protected IValidationRules<T> When(Func<T, bool> condition) => Rules.When(condition);

    /// <summary>
    /// Runs the rules declared in <paramref name="rules"/> only when <paramref name="condition"/> returns
    /// <see langword="true"/>.
    /// </summary>
    /// <param name="condition">Receives the object that the validator validates.</param>
    /// <param name="rules">Declares the rules through its parameter, not through the validator.</param>
    /// <returns>A builder for the rules that run when the condition is not met.</returns>
    /// <remarks>The condition runs once per chain.</remarks>
    protected IConditionBuilder<T> When(Func<T, bool> condition, Action<IValidationRules<T>> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        rules(Rules.When(condition));
        return new ConditionBuilder<T>(Rules, condition);
    }

    /// <summary>
    /// Makes the rules added through the result run only when the asynchronous <paramref name="condition"/> returns
    /// <see langword="true"/>.
    /// </summary>
    /// <remarks>The condition runs once per chain; keep it cheap or cache its answer.</remarks>
    protected IValidationRules<T> WhenAsync(Func<T, CancellationToken, ValueTask<bool>> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return Rules.WhenAsync((instance, state) => condition(instance, state.CancellationToken));
    }

    /// <summary>
    /// Makes the rules added through the result conditional on an asynchronous condition that uses a service.
    /// </summary>
    /// <remarks>
    /// The condition runs once per chain; without services it throws <see cref="InvalidOperationException"/>.
    /// </remarks>
    protected IValidationRules<T> WhenAsync<TService>(
        Func<T, TService, CancellationToken, ValueTask<bool>> condition)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return Rules.WhenAsync((instance, state) => condition(
            instance,
            state.GetRequiredService<TService>(),
            state.CancellationToken));
    }

    /// <summary>
    /// Makes the rules added through the result conditional on an asynchronous condition that uses two services.
    /// </summary>
    /// <remarks>
    /// The condition runs once per chain; without services it throws <see cref="InvalidOperationException"/>.
    /// </remarks>
    protected IValidationRules<T> WhenAsync<TService1, TService2>(
        Func<T, TService1, TService2, CancellationToken, ValueTask<bool>> condition)
        where TService1 : class
        where TService2 : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return Rules.WhenAsync((instance, state) => condition(
            instance,
            state.GetRequiredService<TService1>(),
            state.GetRequiredService<TService2>(),
            state.CancellationToken));
    }

    /// <summary>
    /// Makes the rules added through the result conditional on an asynchronous condition that uses three services.
    /// </summary>
    /// <remarks>
    /// The condition runs once per chain; without services it throws <see cref="InvalidOperationException"/>.
    /// </remarks>
    protected IValidationRules<T> WhenAsync<TService1, TService2, TService3>(
        Func<T, TService1, TService2, TService3, CancellationToken, ValueTask<bool>> condition)
        where TService1 : class
        where TService2 : class
        where TService3 : class
    {
        ArgumentNullException.ThrowIfNull(condition);
        return Rules.WhenAsync((instance, state) => condition(
            instance,
            state.GetRequiredService<TService1>(),
            state.GetRequiredService<TService2>(),
            state.GetRequiredService<TService3>(),
            state.CancellationToken));
    }

    /// <summary>
    /// Makes the rules added through the result run only while this validator's run has recorded no failure before
    /// them.
    /// </summary>
    protected IValidationRules<T> WhenValid() => Rules.WhenValid();

    /// <summary>
    /// Makes the rules declared in <paramref name="rules"/> run only while this validator's run has recorded no
    /// failure before them.
    /// </summary>
    /// <param name="rules">Declares the rules through its parameter, not through the validator.</param>
    protected void WhenValid(Action<IValidationRules<T>> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        rules(Rules.WhenValid());
    }

    /// <summary>Runs the rules of another validator of the same type at the same path.</summary>
    protected void Include(IValidator<T> validator) => Rules.Include(validator);

    /// <summary>
    /// Runs the rules of another validator of the same type at the same path, as one shared instance.
    /// </summary>
    protected void Include<TValidator>() where TValidator : IValidator<T>, new() => Rules.Include<TValidator>();

    /// <summary>Validates an object.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="instance"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// Rules that need services fail with <see cref="InvalidOperationException"/> unless the validator was bound with
    /// <see cref="WithServices"/> or resolved as <see cref="IValidator{T}"/>. Validators that include or nest one
    /// another at <c>x => x</c> more than 32 deep on one object fail with <see cref="InvalidOperationException"/>.
    /// </remarks>
    [SuppressMessage("ApiDesign", "RS0027")]
    public ValueTask<ValidationResult> ValidateAsync(T instance, CancellationToken cancellationToken = default) =>
        ValidateAsync(instance, null, cancellationToken);

    /// <summary>
    /// Returns the validator bound to <paramref name="services"/>, which its rules resolve services from; this instance
    /// does not change.
    /// </summary>
    public IValidator<T> WithServices(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new ServiceBoundValidator<T>(this, services);
    }

    internal ValueTask<ValidationResult> ValidateAsync(
        T instance,
        IServiceProvider? services,
        CancellationToken cancellationToken) =>
        ValidateAsync(instance, services, ValidationLimits.None, cancellationToken);

    /// <summary>
    /// Validates an object with the given services and limits, without binding the validator to the services.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="instance"/> or <paramref name="limits"/> is <see langword="null"/>.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public ValueTask<ValidationResult> ValidateAsync(
        T instance,
        IServiceProvider? services,
        ValidationLimits limits,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(limits);

        var state = new ValidationState(
            services,
            limits,
            typeof(T).IsValueType ? null : instance,
            cancellationToken);
        ValueTask pending;
        try
        {
            pending = Rules.ValidateAsync(instance, PathPrefix.Root, state);
        }
        catch (Exception exception)
        {
            return ValueTask.FromException<ValidationResult>(exception);
        }

        if (!pending.IsCompletedSuccessfully)
        {
            return CompleteAsync(pending, state);
        }

        pending.GetAwaiter().GetResult();
        return new ValueTask<ValidationResult>(state.ToResult());
    }

    /// <summary>
    /// Describes the metadata of the rules that hold for every input the validator accepts: the unconditional and
    /// <c>WhenValid</c> rules, nested validators excluded.
    /// </summary>
    public IReadOnlyList<RuleDescription> Describe()
    {
        List<RuleDescription> descriptions = [];
        Rules.Describe(descriptions);
        return descriptions;
    }

    ValueTask IRuleNode<T>.ValidateAsync(T instance, PathPrefix prefix, ValidationState state) =>
        Rules.ValidateAsync(instance, prefix, state);

    void IRuleNode<T>.Describe(List<RuleDescription> descriptions) => Rules.Describe(descriptions);

    private static async ValueTask<ValidationResult> CompleteAsync(ValueTask pending, ValidationState state)
    {
        await pending.ConfigureAwait(false);
        return state.ToResult();
    }
}
