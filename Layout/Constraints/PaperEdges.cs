using HyperText.Layout.Geometry;

namespace HyperText.Layout.Constraints;

// Which sides of a box are at the edge of the paper. Only a page and the boxes in its margins have
// this information.
internal sealed class PaperEdges
{
    public LogicalSides Sides { get; }

    // The width of the edge that the printer cannot print on
    public LayoutUnit UnprintableMargin { get; }

    public PaperEdges(LogicalSides sides, LayoutUnit unprintableMargin)
    {
        Sides = sides;
        UnprintableMargin = unprintableMargin;
    }
}
