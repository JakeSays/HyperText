using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Blocks;

// Where the next child of a block starts, after all children so far.
internal readonly struct InflowPosition
{
    // The end of the last child, from the start of the block
    public LayoutUnit BlockOffset { get; }

    // The margins after the last child. They can still collapse with those of the next one.
    public MarginStrut MarginStrut { get; }

    // Whether the last child is empty, and the property "clear" moved the child or an empty one before it.
    public bool HadSelfCollapsingClearance { get; }

    public InflowPosition(LayoutUnit blockOffset, MarginStrut marginStrut, bool hadSelfCollapsingClearance)
    {
        BlockOffset = blockOffset;
        MarginStrut = marginStrut;
        HadSelfCollapsingClearance = hadSelfCollapsingClearance;
    }
}
