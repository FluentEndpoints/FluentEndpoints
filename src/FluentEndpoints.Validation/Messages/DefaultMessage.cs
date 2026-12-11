namespace FluentEndpoints.Validation;

internal sealed class DefaultMessage(Func<RuleMessageContext, RuleMessage> create)
{
    public RuleMessage? Message => field ??= create(default);

    public bool TryGetArgument(ReadOnlySpan<char> key, out object? value)
    {
        if (Message is { } message)
        {
            foreach (var segment in message.Segments)
            {
                if (segment.Key is not null && key.SequenceEqual(segment.Key))
                {
                    value = segment.Value;
                    return true;
                }
            }
        }

        value = null;
        return false;
    }
}
