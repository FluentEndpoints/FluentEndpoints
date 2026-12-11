using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Validation;

internal sealed class ValidationState(
    IServiceProvider? services,
    ValidationLimits limits,
    object? root,
    CancellationToken cancellationToken)
{
    private readonly int _maxDepth = limits.MaxDepth;
    private int _objectsLeft = limits.MaxObjects;
    private List<ValidationError>? _errors;
    private PathSegment[]? _segments;

    public IServiceProvider? Services { get; set; } = services;

    public int MaxErrors { get; private set; } = limits.MaxErrors;

    public CancellationToken CancellationToken { get; } = cancellationToken;

    public int RunStart { get; set; }

    public int ErrorCount => _errors?.Count ?? 0;

    public bool IsFull => ErrorCount >= MaxErrors;

    public void AddError(string path, string message, string? errorCode)
    {
        if (!IsFull)
        {
            (_errors ??= []).Add(new ValidationError(path, message, errorCode));
        }
    }

    public void StopAfterNextError() => MaxErrors = ErrorCount + 1;

    public TService GetRequiredService<TService>() where TService : notnull =>
        ServicesFor(typeof(TService)).GetRequiredService<TService>();

    public IServiceProvider ServicesFor(Type serviceType) =>
        Services ?? throw new InvalidOperationException(
            $"'{serviceType}' cannot be resolved because the validator was called without services. " +
            "Resolve IValidator<T> from dependency injection, or bind the services with WithServices.");

    public bool TryDescend(PathPrefix prefix) =>
        prefix.Depth + (prefix.HasSegment ? 2 : 1) <= _maxDepth ? TryCharge() : Reject();

    public bool TryCharge() => --_objectsLeft >= 0 || Reject();

    public bool IsOnPath(PathPrefix prefix, object? parent, object instance)
    {
        if (ReferenceEquals(instance, root) || ReferenceEquals(instance, parent))
        {
            return true;
        }

        for (var i = 0; i < prefix.Depth; i++)
        {
            if (ReferenceEquals(_segments![i].Instance, instance))
            {
                return true;
            }
        }

        return false;
    }

    public void AddErrors(PathPrefix prefix, ValidationResult result)
    {
        if (result.IsValid)
        {
            return;
        }

        var path = PathOf(prefix);
        foreach (var error in result.Errors)
        {
            if (IsFull)
            {
                break;
            }

            AddError(PropertyPaths.Append(path, error.Path), error.Message, error.ErrorCode);
        }
    }

    public PathPrefix Descend(PathPrefix prefix, string member, int index, object? parent)
    {
        if (!prefix.HasSegment)
        {
            return new PathPrefix(prefix.Depth, member, index);
        }

        _segments ??= new PathSegment[4];
        if (prefix.Depth == _segments.Length)
        {
            Array.Resize(ref _segments, _segments.Length * 2);
        }

        _segments[prefix.Depth] = new PathSegment(prefix.Member, prefix.Index, parent);
        return new PathPrefix(prefix.Depth + 1, member, index);
    }

    public string PathOf(PathPrefix prefix, string member = "", int index = -1)
    {
        if (prefix.Depth == 0)
        {
            if (!prefix.HasSegment)
            {
                return PropertyPaths.Combine(string.Empty, member, index);
            }

            if (member.Length == 0 && index < 0)
            {
                return PropertyPaths.Combine(string.Empty, prefix.Member, prefix.Index);
            }
        }

        var path = new DefaultInterpolatedStringHandler(0, 0, CultureInfo.InvariantCulture);
        var started = false;
        for (var i = 0; i < prefix.Depth; i++)
        {
            var segment = _segments![i];
            Append(ref path, ref started, segment.Member, segment.Index);
        }

        Append(ref path, ref started, prefix.Member, prefix.Index);
        Append(ref path, ref started, member, index);
        return path.ToStringAndClear();
    }

    public ValidationResult ToResult()
    {
        if (_errors is not { } errors)
        {
            return ValidationResult.Success;
        }

        _errors = null;
        return ValidationResult.Wrap(errors);
    }

    private bool Reject()
    {
        StopAfterNextError();
        AddError(string.Empty, "The value is nested too deeply or holds too many objects to validate.", null);
        return false;
    }

    private static void Append(ref DefaultInterpolatedStringHandler path, ref bool started, string member, int index)
    {
        if (member.Length > 0)
        {
            if (started)
            {
                path.AppendLiteral(".");
            }

            path.AppendLiteral(member);
            started = true;
        }

        if (index >= 0)
        {
            path.AppendLiteral("[");
            path.AppendFormatted(index);
            path.AppendLiteral("]");
            started = true;
        }
    }
}
