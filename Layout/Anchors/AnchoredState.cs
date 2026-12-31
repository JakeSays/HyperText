using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Style.Anchors;

namespace HyperText.Layout.Anchors;

// The result of the last search for the position of a box
internal sealed class AnchoredState
{
    // The default anchor, or null if the visibility of the box does not depend on one.
    private readonly AnchorPlace? _anchor;

    // Whether the box does not fit anywhere or lacks its anchor, and must be invisible then.
    private readonly bool _isRejected;

    // The position in use, or null for the first one
    public PositionFallback? Fallback { get; }

    // The direction of the box that the position relates to
    public CssWritingDirection ContainerDirection { get; }

    // Whether neither the box nor its content is visible. This is also the case if the anchor
    // itself is hidden or cut off.
    public bool IsHidden => _isRejected
        || (_anchor is not null
            && (_anchor.VisibleArea is null || _anchor.Node.Style.Text.Visibility is not CssValueKeyword.Visible || IsInHiddenBox(_anchor.Node)));

    public AnchoredState(AnchorPlace? anchor, bool isRejected, PositionFallback? fallback, CssWritingDirection containerDirection)
    {
        ContainerDirection = containerDirection;
        _anchor = anchor;
        _isRejected = isRejected;
        Fallback = fallback;
    }

    // Whether a box that is invisible because of its anchor contains the node, or is the node
    // itself.
    public static bool IsInHiddenBox(LayoutNode node)
    {
        for (var ancestor = node; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor is LayoutBox { Anchored.IsHidden: true })
            {
                return true;
            }
        }

        return false;
    }
}
