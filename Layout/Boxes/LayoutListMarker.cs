using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Lists;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

// The number or bullet beside a list item. It does not belong to the layout of the content, and the
// first line of the item defines its height.
internal sealed class LayoutListMarker : LayoutBlock
{
    public ListMarkerKind MarkerKind { get; }

    public override bool IsInlineLevel => true;

    public LayoutListMarker(LayoutTree tree, Node? source, ComputedStyle style, ListMarkerKind markerKind)
        : base(tree, source, style, LayoutBoxKind.ListMarker, CssPseudoElement.Marker)
    {
        MarkerKind = markerKind;
    }
}
