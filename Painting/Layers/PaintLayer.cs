using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Layers;

// A box or an inline element that is drawn separately from the usual order.
internal sealed class PaintLayer
{
    public PaintLayerKind Kind { get; }

    // The box. For an inline element, this is the block with the lines, or the box of the stacking context around it if the element is not in any line.
    public BoxFragment Box { get; }

    public PhysicalOffset Offset { get; }

    // The places of an inline element in the items of the block, one for each line. For a box, this is null.
    public List<int>? LineParts { get; }

    public LayoutNode Node { get; }

    // The clips for everything that belongs to the layer
    public ClipChain? Clips { get; private set; }

    // The clips for the content of the box itself. The boxes in it have clips of their own then.
    public ClipChain? ContentClips { get; private set; }

    // The number of clips around the stacking context in which the layer was found
    public int OuterClipCount { get; set; }

    public int ClipCount => OuterClipCount + (Clips?.Count ?? 0);

    public int Index { get; }

    public bool IsStackingContext { get; }

    // Whether the same element has another part above this one, for example on the next page. Absolute boxes that belong to the element are with
    // the last part, so that they are above everything else in it.
    public bool IsBelowOtherPart { get; set; }

    // The place in the document, after the caller has numbered all nodes. Scroll bars come after the content of their box.
    public int Order => Kind is PaintLayerKind.Scrollbars
        ? FindLastDescendant(Node).Order
        : Node.Order;

    private PaintLayer(PaintLayerKind kind, BoxFragment box, PhysicalOffset offset, LayoutNode node, ClipChain? clips, int index)
    {
        Kind = kind;
        Box = box;
        Offset = offset;
        Node = node;
        Clips = clips;
        Index = index;
        IsStackingContext = kind is PaintLayerKind.EmptyElement;
    }

    public PaintLayer(BoxFragment box, PhysicalOffset offset, int? itemIndex, ClipChain? clips)
    {
        Kind = itemIndex is null
            ? PaintLayerKind.Box
            : PaintLayerKind.InlineElement;
        Box = box;
        Offset = offset;
        Node = box.Node;
        if (itemIndex is { } index)
        {
            LineParts = [index];
            Node = box.Lines[index].Node;
        }

        Clips = clips;
        Index = StackingRules.GetIndex(Node);
        IsStackingContext = StackingRules.IsStackingContext(Node);
    }

    // The scroll bars on top of the content. The index is that of the highest layer in the box.
    public static PaintLayer CreateForScrollbars(BoxFragment box, PhysicalOffset offset, ClipChain? clips, int index)
    {
        return new PaintLayer(PaintLayerKind.Scrollbars, box, offset, box.Node, clips, index);
    }

    // The group of absolute boxes in an inline element that is not in any line. The box is that of the stacking context around it.
    public static PaintLayer CreateForEmptyElement(LayoutInline element, BoxFragment box, PhysicalOffset offset)
    {
        return new PaintLayer(PaintLayerKind.EmptyElement, box, offset, element, null, StackingRules.GetIndex(element));
    }

    public void AddClip(RoundedRect shape)
    {
        Clips = new ClipChain(Clips, shape);
    }

    public void MoveClipsToContent()
    {
        ContentClips = Clips;
        Clips = null;
    }

    private static LayoutNode FindLastDescendant(LayoutNode node)
    {
        while (node is LayoutContainer { Children: [.., var last] })
        {
            node = last;
        }

        return node;
    }
}
