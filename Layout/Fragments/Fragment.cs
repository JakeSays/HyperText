using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Fragments;

// The result of a layout: a box or a line with its size, and with the positions of its content. A
// fragment does not know its own position, so the cache can use it again at another place. After
// the layout, only scrolling changes it.
internal abstract class Fragment
{
    public LayoutNode Node { get; }

    public ComputedStyle Style { get; }

    public PhysicalSize Size { get; }

    // Whether another height for percentages can lead to a different result.
    public bool DependsOnPercentageBlockSize { get; }

    // The same for another height of the container, because of the word "stretch" or because of
    // vertical lines. Chromium overlooks this dependency, so it only matters for the cache here.
    public bool DependsOnAvailableBlockSize { get; }

    // Whether the content contains something whose position depends on the margins before the box.
    public bool HasAdjoiningDescendants { get; }

    // Whether content can be above the box, because of a negative margin for example.
    public bool MayHaveDescendantAboveStart { get; }

    // Whether absolute boxes in the content wait for the end of all pages or columns, or would do
    // so if the height of the columns were known.
    public bool HasPostponedBoxes { get; }

    // Whether this or something in the content can scroll, or gets its final place from a scroll
    // position.
    public bool DependsOnScrolling { get; }

    // The absolute boxes in the content that relate to an ancestor of this box. The ancestor lays
    // them out.
    public ImmutableArray<OutOfFlowBox> OutOfFlowBoxes { get; }

    // The anchors in the content, with their places in this fragment. On paper, those in absolute
    // boxes follow after the layout of the last page.
    public ImmutableArray<AnchorPlace> Anchors { get; protected set; }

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
        HasPostponedBoxes = builder.HasPostponedBoxes;
        DependsOnScrolling = builder.DependsOnScrolling;
        OutOfFlowBoxes = builder.CreateOutOfFlowBoxes(Size);
        Anchors = builder.FindAnchors();
    }

    // The size in the direction of the container, which can differ from that of the box.
    public LogicalSize GetSize(CssWritingDirection direction)
    {
        return direction.ToLogical(Size);
    }
}
