using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Lists;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

// The number or bullet beside a list item. It does not take part in the layout of the content, and the first line of the item
// defines its height.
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
