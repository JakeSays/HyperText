using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;

namespace Std.Html.Painting.Layers;

// A box or a part of an inline element that is drawn separately from the usual order.
internal sealed class PaintLayer
{
    // The box. For an inline element, this is the block with the lines.
    public BoxFragment Box { get; }

    public PhysicalOffset Offset { get; }

    // The place of an inline element in the lines of the block, or null for a box
    public int? ItemIndex { get; }

    public LayoutNode Node { get; }

    public ClipChain? Clips { get; }

    public int Index { get; }

    public bool IsStackingContext { get; }

    public PaintLayer(BoxFragment box, PhysicalOffset offset, int? itemIndex, ClipChain? clips)
    {
        Box = box;
        Offset = offset;
        ItemIndex = itemIndex;
        Node = itemIndex is { } index
            ? box.Lines[index].Node
            : box.Node;
        Clips = clips;
        Index = StackingRules.GetIndex(Node);
        IsStackingContext = StackingRules.IsStackingContext(Node);
    }
}
