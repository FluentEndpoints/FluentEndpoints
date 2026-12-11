using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Validation;

/// <summary>
/// What a rule knows while it runs: the object that the member belongs to, the path and name of the member, and the
/// services.
/// </summary>
public readonly struct RuleContext<T>
{
    private readonly PathPrefix _prefix;
    private readonly string _member;
    private readonly int _index;
    private readonly Func<T, string> _displayName;

    internal RuleContext(
        T instance,
        PathPrefix prefix,
        string member,
        int index,
        Func<T, string> displayName,
        ValidationState state)
    {
        Instance = instance;
        _prefix = prefix;
        _member = member;
        _index = index;
        _displayName = displayName;
        State = state;
    }

    /// <summary>The object that the rule's member belongs to.</summary>
    public T Instance { get; }

    /// <summary>The path of the member being validated, such as <c>Items[0].Price</c>.</summary>
    public string PropertyPath => State.PathOf(_prefix, _member, _index);

    /// <summary>The display name of the member, which <c>{PropertyName}</c> in a rule's message shows.</summary>
    public string DisplayName => _displayName(Instance);

    internal ValidationState State { get; }

    private object? Parent => typeof(T).IsValueType ? null : Instance;

    private bool IsInstance => _member.Length == 0 && _index < 0;

    internal PathPrefix Descend() => State.Descend(_prefix, _member, _index, Parent);

    internal PathPrefix Enter(object validator) => IsInstance ? _prefix.Nest(validator) : Descend();

    internal bool CanDescendInto(object? instance) =>
        IsInstance
        || ((instance is null || !State.IsOnPath(_prefix, Parent, instance)) && State.TryDescend(_prefix));

    /// <summary>Gets a service of the scope the validator was called with.</summary>
    /// <exception cref="InvalidOperationException">
    /// The validator was called without services, or Microsoft's container has no such service.
    /// </exception>
    public TService GetRequiredService<TService>() where TService : notnull =>
        State.GetRequiredService<TService>();

    /// <summary>Gets a keyed service of the scope the validator was called with.</summary>
    /// <exception cref="InvalidOperationException">
    /// The validator was called without services, or Microsoft's container has no such service.
    /// </exception>
    public TService GetRequiredKeyedService<TService>(object? serviceKey) where TService : notnull =>
        State.ServicesFor(typeof(TService)).GetRequiredKeyedService<TService>(serviceKey);

    /// <summary>Adds a failure for the member being validated.</summary>
    /// <param name="message">
    /// Reported as given, so <c>{PropertyName}</c> stays as written; take the member's name from
    /// <see cref="DisplayName"/>.
    /// </param>
    /// <param name="errorCode">The error code, or <see langword="null"/> for none.</param>
    /// <param name="path">
    /// A path of member names relative to the member, such as <c>ProductId</c> or <c>[2].ProductId</c>, which an
    /// endpoint translates like the paths of rules.
    /// </param>
    public void AddFailure(string message, string? errorCode = null, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        var propertyPath = PropertyPath;
        State.AddError(
            path is null ? propertyPath : PropertyPaths.Append(propertyPath, path),
            message,
            errorCode);
    }
}
