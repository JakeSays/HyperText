using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Absolute;

// A part of a container on a page after its end, for absolute boxes that hang over this end. It
// does not have any height, but its clips and transforms still count.
internal static class EmptyPart
{
    public static BoxFragment Create(LayoutBox box, BoxFragment lastPart)
    {
        var direction = box.Style.Direction;
        var space = new ConstraintSpaceBuilder(direction, true).Build();
        var token = BlockBreakToken.CreateEnd(box, box.GetTotalBlockSize(direction), true);
        var builder = new BoxFragmentBuilder(box, space, BoxSizes.ComputeInitialGeometry(space, box), new BreakInput(token))
        {
            Size = new LogicalSize(lastPart.GetSize(direction).Inline, LayoutUnit.Zero),
        };
        builder.Breaks!.HasStartEdge = false;
        builder.Breaks.HasEndEdge = false;
        return builder.Build().Box;
    }
}
