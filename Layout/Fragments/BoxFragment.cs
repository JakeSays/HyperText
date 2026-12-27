using System.Collections.Immutable;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Gaps;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Tables;

namespace Std.Html.Layout.Fragments;

// A box with its content. Lines are in a list of their own.
internal sealed class BoxFragment : Fragment
{
    private readonly bool _isFormattingContextRoot;

    // The boxes in this one, except those in lines.
    public ImmutableArray<FragmentLink> Children { get; }

    // The lines with everything in them, in the order of the text. The list is empty if the box does not contain lines.
    public ImmutableArray<LineItem> Lines { get; }

    public PhysicalStrut Borders { get; }

    public PhysicalStrut Padding { get; }

    // The baselines of the first and of the last line, from the start of the block. Only a box with text has them.
    public LayoutUnit? FirstBaseline { get; }

    public LayoutUnit? LastBaseline { get; }

    // The places of these lines, even if they are outside of the visible part of a box that can scroll
    public LayoutUnit? FirstLineBaseline { get; }

    public LayoutUnit? LastLineBaseline { get; }

    // Whether the last baseline counts in a line around the box, instead of the first one.
    public bool UsesLastBaseline { get; }

    // Whether this is a part of a line, such as "<span>", instead of a box with a layout of its own.
    public bool IsInlineBox { get; }

    // Whether the left and the right edge of an inline element are in this line. All other boxes have both.
    public bool HasLeftEdge { get; }

    public bool HasRightEdge { get; }

    // Whether this is an inline element that only contains a block here. Neither its background nor its border is visible around
    // the block, and the mouse goes through it.
    public bool HasOnlyBlock { get; }

    // The parts of a table that are not boxes, or null for all other boxes.
    public TableParts? Table { get; }

    // The gaps between the items of a grid or of a flexbox, or null if the style does not contain rules for them.
    public GapGeometry? Gaps { get; }

    // Whether anything is in the box. An empty cell is not a part of the alignment in its row.
    public bool HasContent => !Children.IsEmpty || !Lines.IsEmpty || !OutOfFlowBoxes.IsEmpty;

    public override bool IsFormattingContextRoot => _isFormattingContextRoot;

    // A scroll container does not have a baseline for the line around it, so the line uses the end of the box.
    public bool SynthesizesInlineBaseline => UsesLastBaseline
        && Style.IsScrollableBlock
        && !IsInlineBox
        && Node is not LayoutBlock { Traits.KeepsBaseline: true };

    public BoxFragment(BoxFragmentBuilder builder)
        : base(builder)
    {
        _isFormattingContextRoot = builder.IsNewFormattingContext;
        Borders = builder.Direction.ToPhysical(builder.Border);
        Padding = builder.Direction.ToPhysical(builder.Padding);
        FirstLineBaseline = builder.FirstBaseline;
        LastLineBaseline = builder.LastBaseline;
        FirstBaseline = LimitBaseline(builder, builder.FirstBaseline);
        LastBaseline = LimitBaseline(builder, builder.LastBaseline);
        UsesLastBaseline = builder.UsesLastBaseline;
        IsInlineBox = builder.IsInlineBox;
        HasLeftEdge = builder.HasLeftEdge;
        HasRightEdge = builder.HasRightEdge;
        HasOnlyBlock = builder.HasOnlyBlock;
        Children = builder.CreateChildren(Size);
        Lines = builder.CreateLines(Size);
        Table = builder.Table;
        Gaps = builder.Gaps;
    }

    // The baseline of a scroll container is never outside of the box, because the text there is not visible.
    private static LayoutUnit? LimitBaseline(BoxFragmentBuilder builder, LayoutUnit? baseline)
    {
        return baseline is { } value && builder.Box is { IsScrollContainer: true }
            ? LayoutUnit.Max(LayoutUnit.Zero, LayoutUnit.Min(value, builder.Size.Block))
            : baseline;
    }
}
