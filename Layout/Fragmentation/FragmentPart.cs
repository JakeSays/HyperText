using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// Which part of a box a fragment is. Boxes that cannot break are always complete and do not have
// this information.
internal sealed class FragmentPart
{
    // Where the part before this one ended, or null if this is the first part
    public BlockBreakToken? PreviousToken { get; }

    // Where the box continues, or null if this is the last part
    public BlockBreakToken? Token { get; }

    // The height of all parts before this one
    public LayoutUnit PreviousBlockSize { get; }

    public bool IsFirst { get; }

    // Whether the box ended on an earlier page, and only its content continues here.
    public bool IsPastEnd { get; }

    // Whether the box turned out to be unbreakable, because it hides everything below its end.
    public bool IsMonolithic { get; }

    // Whether the part has the border and padding at the start and at the end of the box.
    public bool HasStartEdge { get; }

    public bool HasEndEdge { get; }

    public FragmentPart(BreakBuilder builder, BlockBreakToken? token)
    {
        PreviousToken = builder.PreviousToken;
        Token = token;
        PreviousBlockSize = builder.PreviousToken is { IsBreakInside: true } previousToken
            ? previousToken.ConsumedBlockSize
            : LayoutUnit.Zero;
        IsFirst = builder.IsFirstForBox;
        IsPastEnd = builder.PreviousToken is { IsAtBlockEnd: true };
        IsMonolithic = builder.IsMonolithic;
        HasStartEdge = builder.HasStartEdge;
        HasEndEdge = builder.HasEndEdge;
    }
}
