namespace FluentEndpoints.Validation;

internal readonly struct PathPrefix
{
    private const int DepthBits = 26;
    private const int MaxDepth = (1 << DepthBits) - 1;
    private const int MaxNesting = 32;

    private readonly uint _depthAndNesting;

    public PathPrefix(int depth, string member, int index)
        : this(
            member,
            index,
            depth <= MaxDepth
                ? (uint)depth
                : throw new InvalidOperationException("The value is nested too deeply to track its path."))
    {
    }

    private PathPrefix(string member, int index, uint depthAndNesting)
    {
        Member = member;
        Index = index;
        _depthAndNesting = depthAndNesting;
    }

    public static PathPrefix Root { get; } = new(0, string.Empty, -1);

    public int Depth => (int)(_depthAndNesting & MaxDepth);

    public string Member { get; }

    public int Index { get; }

    public bool HasSegment => Member.Length > 0 || Index >= 0;

    public PathPrefix Nest(object validator) =>
        (_depthAndNesting >> DepthBits) < MaxNesting
            ? new PathPrefix(Member, Index, _depthAndNesting + (1u << DepthBits))
            : throw new InvalidOperationException(
                $"'{validator.GetType()}' would run more than {MaxNesting} validators deep on the same object. " +
                "A validator must not include itself or be nested in itself at 'x => x', directly or through " +
                "other validators.");
}
