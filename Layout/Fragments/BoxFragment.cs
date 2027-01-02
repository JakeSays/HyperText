using System.Collections.Immutable;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Inline;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;

namespace HyperText.Layout.Fragments;

// A box with its content. Lines are in a list of their own.
internal sealed class BoxFragment : Fragment
{
    private readonly bool _isFormattingContextRoot;

    // The boxes in this one, except those in lines. If the user has scrolled the box, or if
    // something in it is sticky, these are the places on the screen. On paper, absolute boxes
    // follow after the layout of the last page.
    public ImmutableArray<FragmentLink> Children { get; private set; }

    // The same boxes at the places from the layout
    public ImmutableArray<FragmentLink> OriginalChildren { get; private set; }

    // The absolute boxes that wait for this
    public ImmutableArray<OutOfFlowBox> PostponedBoxes { get; }

    // The areas for these boxes in a grid, or null for all other boxes
    public AbsoluteAreas? AbsoluteAreas { get; }

    // The lines with everything in them, in the order of the text. The list is empty if the box
    // does not contain lines. These are also the places on the screen.
    public ImmutableArray<LineItem> Lines { get; private set; }

    // The same lines at the places from the layout
    public ImmutableArray<LineItem> OriginalLines { get; }

    // How far the user can scroll and has scrolled, or null if the box cannot do that
    public ScrollState? Scroll { get; private set; }

    public PhysicalStrut Borders { get; }

    public PhysicalStrut Padding { get; }

    // The room for scroll bars between the border and the padding
    public PhysicalStrut ScrollbarRoom { get; }

    // The scroll bars that are visible in this room or on top of the content
    public Scrollbars Scrollbars { get; }

    // The area of the content with its margins, except for absolute boxes, if the user can scroll
    // in the box. The value is null for all other boxes.
    public PhysicalRect? ContentBounds { get; }

    // The baselines of the first and of the last line, from the start of the block. Only a box with
    // text has them.
    public LayoutUnit? FirstBaseline { get; }

    public LayoutUnit? LastBaseline { get; }

    // The places of these lines, even if they are outside the visible part of a box that can
    // scroll
    public LayoutUnit? FirstLineBaseline { get; }

    public LayoutUnit? LastLineBaseline { get; }

    // Whether the last baseline counts in a line around the box, instead of the first one.
    public bool UsesLastBaseline { get; }

    // Whether this is a part of a line, such as "<span>", instead of a box with a layout of its
    // own.
    public bool IsInlineBox { get; }

    // Whether the left and the right edge of an inline element are in this line. All other boxes
    // have both.
    public bool HasLeftEdge { get; }

    public bool HasRightEdge { get; }

    // Whether this is an inline element that only contains a block here. Neither its background nor
    // its border is visible around the block, and the mouse goes through it.
    public bool HasOnlyBlock { get; }

    // The parts of a table that are not boxes, or null for all other boxes.
    public TableParts? Table { get; }

    // Whether this is a hidden row, or a cell that is empty or in hidden columns. Nothing of it is
    // visible then.
    public bool IsHidden { get; }

    // The gaps between the items of a grid or of a flexbox, or null if the style does not contain
    // rules for them.
    public GapGeometry? Gaps { get; }

    // What the painter draws for a part of a formula, or null for all other boxes
    public FormulaParts? Formula { get; }

    // Which part of the box this is, or null if the box cannot break.
    public FragmentPart? Part { get; }

    // What the painter keeps for the next page, or null. A box that changes gets a new fragment, so
    // this stays valid as long as the fragment exists.
    public object? StoredDrawing { get; set; }

    // Whether it is known that the box does not contain anything that is drawn separately from the
    // usual order.
    public bool LacksLayers { get; set; }

    // Whether it is known that the box does not contain SVG images.
    public bool LacksDrawings { get; set; }

    // The area of the content, from the corner of the box, or null if it is not known yet
    public PaintRect? ContentArea { get; set; }

    // Whether anything is in the box. An empty cell is not a part of the alignment in its row.
    public bool HasContent => !Children.IsEmpty || !Lines.IsEmpty || !OutOfFlowBoxes.IsEmpty;

    public override bool IsFormattingContextRoot => _isFormattingContextRoot;

    // A scroll container does not have a baseline for the line around it, so the line uses the end
    // of the box.
    public bool SynthesizesInlineBaseline => UsesLastBaseline
        && Style.IsScrollableBlock
        && !IsInlineBox
        && Node is not LayoutBlock { Traits.KeepsBaseline: true };

    public BoxFragment(BoxFragmentBuilder builder)
        : base(builder)
    {
        _isFormattingContextRoot = builder.IsNewFormattingContext;
        Part = builder.Part;
        Borders = builder.Direction.ToPhysical(LimitEdges(builder.Border));
        Padding = builder.Direction.ToPhysical(LimitEdges(builder.Padding));
        ScrollbarRoom = builder.Direction.ToPhysical(LimitEdges(builder.ScrollbarRoom));
        Scrollbars = builder.Box?.Scrollbars ?? Scrollbars.None;
        FirstLineBaseline = builder.FirstBaseline;
        LastLineBaseline = builder.LastBaseline;
        FirstBaseline = LimitBaseline(builder, builder.FirstBaseline);
        LastBaseline = LimitBaseline(builder, builder.LastBaseline);
        UsesLastBaseline = builder.UsesLastBaseline;
        IsInlineBox = builder.IsInlineBox;
        HasLeftEdge = builder.HasLeftEdge;
        HasRightEdge = builder.HasRightEdge;
        HasOnlyBlock = builder.HasOnlyBlock;
        OriginalChildren = builder.CreateChildren(Size);
        Children = OriginalChildren;
        OriginalLines = builder.CreateLines(Size);
        Lines = OriginalLines;
        Table = builder.Table;
        IsHidden = builder.IsHidden;
        Gaps = builder.Gaps;
        Formula = builder.Formula;
        PostponedBoxes = builder.PostponedBoxes is { } boxes
            ? [.. boxes]
            : [];
        AbsoluteAreas = PostponedBoxes.IsEmpty
            ? null
            : builder.AbsoluteAreas;
        if (builder.ContentArea is { } contentArea)
        {
            ContentBounds = builder.Direction.ToPhysical(contentArea, Size);
        }
    }

    public void AddPostponedBox(FragmentLink child)
    {
        OriginalChildren = OriginalChildren.Add(child);
        Children = OriginalChildren;
    }

    // Moves the content to its place at the current scroll positions, but not the box itself.
    public void Place(ScrollState? scroll, ImmutableArray<FragmentLink> children, ImmutableArray<LineItem> lines)
    {
        Scroll = scroll;
        Children = children;
        Lines = lines;
    }

    // Other absolute boxes can relate to anchors in one that got its place late.
    public void AddAnchors(ImmutableArray<AnchorPlace> anchors)
    {
        Anchors = Anchors.AddRange(anchors);
    }

    // The edges at a break are on other pages.
    private BoxStrut LimitEdges(BoxStrut edges)
    {
        if (Part is { HasStartEdge: false })
        {
            edges.BlockStart = LayoutUnit.Zero;
        }

        if (Part is { HasEndEdge: false })
        {
            edges.BlockEnd = LayoutUnit.Zero;
        }

        return edges;
    }

    // The baseline of a scroll container is never outside the box, because the text there is not
    // visible.
    private static LayoutUnit? LimitBaseline(BoxFragmentBuilder builder, LayoutUnit? baseline)
    {
        if (builder.Box is { Kind: not LayoutBoxKind.TableCell } box && box.Containment.HasFlag(Containment.Layout))
        {
            return null;
        }

        return baseline is { } value && builder.Box is { IsScrollContainer: true }
            ? LayoutUnit.Max(LayoutUnit.Zero, LayoutUnit.Min(value, builder.Size.Block))
            : baseline;
    }
}
