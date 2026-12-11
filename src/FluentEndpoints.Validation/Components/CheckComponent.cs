using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

namespace FluentEndpoints.Validation;

internal abstract class CheckComponent<T, TValue> : RuleComponent<T, TValue>
{
    private string[]? _parts;

    public string? Message { get; set; }

    public Func<T, TValue, string>? MessageFactory { get; set; }

    public string? DefaultText { get; set; }

    public DefaultMessage? DefaultMessage { get; set; }

    public string? ErrorCode { get; set; }

    public List<IRuleMetadata> Metadata { get; } = [];

    public void FailMissing(RuleContext<T> context) => Report(null, context);

    protected void Fail(TValue value, RuleContext<T> context) =>
        Report(MessageFactory?.Invoke(context.Instance, value), context);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Report(string? custom, RuleContext<T> context)
    {
        if (custom is not null)
        {
            context.AddFailure(custom, ErrorCode);
        }
        else if (Message is null
            && ErrorCode is not null
            && context.State.Services?.GetService<IValidationMessageProvider>() is { } provider
            && provider.GetMessage(ErrorCode) is { } text)
        {
            context.AddFailure(
                MessageFormat.Format(
                    text,
                    DefaultMessage,
                    text.Contains(MessageFormat.PropertyName, StringComparison.Ordinal) ? context.DisplayName : null),
                ErrorCode);
        }
        else
        {
            var parts = _parts ??= MessageFormat.Split(Message ?? DefaultText, DefaultMessage);
            context.AddFailure(parts.Length == 1 ? parts[0] : string.Join(context.DisplayName, parts), ErrorCode);
        }
    }
}
