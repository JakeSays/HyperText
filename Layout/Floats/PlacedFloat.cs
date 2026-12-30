using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// A floating box with its place.
internal readonly struct PlacedFloat
{
    public LayoutResult Result { get; }

    // The position of the box in the formatting context. Its margins do not count.
    public FlowOffset Offset { get; }

    // Where the box starts or continues on the next page, or null if it is complete
    public BlockBreakToken? Token { get; }

    // How much higher the column had to be so that the box fits, or null if it does
    public LayoutUnit? SpaceShortage { get; }

    // The height of the box if it must not break, but only in the first layout of columns
    public LayoutUnit UnbreakableSize { get; }

    // Whether the whole box is on the next page, so the result and the position do not count.
    public bool IsOnNextPage => Token is { IsBreakBefore: true };

    public PlacedFloat(
        LayoutResult result,
        FlowOffset offset,
        BlockBreakToken? token,
        LayoutUnit? spaceShortage = null,
        LayoutUnit unbreakableSize = default)
    {
        Result = result;
        Offset = offset;
        Token = token;
        SpaceShortage = spaceShortage;
        UnbreakableSize = unbreakableSize;
    }
}
