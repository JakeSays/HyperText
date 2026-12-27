using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Style;

namespace Std.Html.Layout.Fragments;

// The result of a layout: a box or a line with its size, and with the positions of its content. A fragment never changes and
// does not know its own position, so the cache can use it again at another place.
internal abstract class Fragment
{
    public LayoutNode Node { get; }

    public ComputedStyle Style { get; }

    public PhysicalSize Size { get; }

    // Whether another height for percentages can lead to a different result.
    public bool DependsOnPercentageBlockSize { get; }

    // The same for another height of the container, because of the word "stretch" or because of vertical lines. Chromium overlooks this
    // dependency, so it only matters for the cache here.
    public bool DependsOnAvailableBlockSize { get; }

    // Whether the content contains something whose position depends on the margins before the box.
    public bool HasAdjoiningDescendants { get; }

    // Whether content can be above the box, because of a negative margin for example.
    public bool MayHaveDescendantAboveStart { get; }

    // The absolute boxes in the content that relate to an ancestor of this box. The ancestor lays them out.
    public ImmutableArray<OutOfFlowBox> OutOfFlowBoxes { get; }

    public virtual bool IsFormattingContextRoot => false;

    protected Fragment(FragmentBuilder builder)
    {
        Node = builder.Node;
        Style = builder.Style;
        Size = builder.Direction.ToPhysical(builder.Size);
        DependsOnPercentageBlockSize = builder.DependsOnPercentageBlockSize;
        DependsOnAvailableBlockSize = builder.DependsOnAvailableBlockSize;
        HasAdjoiningDescendants = builder.HasAdjoiningDescendants;
        MayHaveDescendantAboveStart = builder.MayHaveDescendantAboveStart;
        OutOfFlowBoxes = builder.CreateOutOfFlowBoxes(Size);
    }

    // The size in the direction of the container, which can differ from that of the box.
    public LogicalSize GetSize(CssWritingDirection direction)
    {
        return direction.ToLogical(Size);
    }
}
