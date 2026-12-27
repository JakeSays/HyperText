using System.Collections.Generic;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Layout.Fragments;

// Collects the result of the layout of a line.
internal sealed class LineFragmentBuilder : FragmentBuilder
{
    // The parts of the line. Their positions start at the top left corner of the line.
    public List<LineChild> Children { get; } = [];

    public LineMetrics Metrics { get; set; } = LineMetrics.Empty;

    public LayoutUnit LineHeight => Metrics.IsEmpty
        ? LayoutUnit.Zero
        : Metrics.Height.ClampNegativeToZero();

    // Whether nothing is in the line, so it does not need any room.
    public bool IsEmpty { get; set; }

    public bool HasNextLine { get; set; }

    // Whether the line has the full width of the block and only contains text and boxes that are a part of the text.
    public bool IsIndependent { get; set; }

    public LayoutResult? BlockInInline { get; set; }

    public LineFragmentBuilder(LayoutBlock block, ComputedStyle style, ConstraintSpace space)
        : base(block, style, space, space.Direction.LineDirection)
    {
    }

    public LayoutResult Build()
    {
        var index = 0;
        while (index < Children.Count)
        {
            var child = Children[index];
            AddLineChild(child, default, LineHeight);
            index += child.Count > 1
                ? child.Count
                : 1;
        }

        return new LayoutResult(this, LayoutStatus.Success, new LineFragment(this));
    }
}
