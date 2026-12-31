using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Ruby;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Fragments;

// Collects the result of the layout of a line.
internal sealed class LineFragmentBuilder : FragmentBuilder
{
    private LayoutUnit? _spaceShortage;
    private LayoutUnit _unbreakableSize;

    // The parts of the line. Their positions start at the top left corner of the line.
    public List<LineChild> Children { get; } = [];

    // All ruby columns of the line, including those in annotations, or null
    public List<PlacedRubyColumn>? Annotations { get; set; }

    public LineMetrics Metrics { get; set; } = LineMetrics.Empty;

    public LayoutUnit LineHeight => Metrics.IsEmpty
        ? LayoutUnit.Zero
        : Metrics.Height.ClampNegativeToZero();

    // Whether nothing is in the line, so it does not need any room.
    public bool IsEmpty { get; set; }

    // Whether spaces at the end of the text are outside of the line.
    public bool HasHangingSpaces { get; set; }

    // Where the next line starts, or null if this is the last one.
    public LineContinuation? Next { get; set; }

    // Whether the line only contains a box that continues from the page before.
    public bool IsInParallelFlow { get; set; }

    // Whether the line has the full width of the block and only contains text and boxes that are a
    // part of the text.
    public bool IsIndependent { get; set; }

    public LayoutResult? BlockInInline { get; set; }

    public override LayoutUnit? SpaceShortage => _spaceShortage;

    public override LayoutUnit UnbreakableSize => _unbreakableSize;

    public LineFragmentBuilder(LayoutBlock block, ComputedStyle style, ConstraintSpace space)
        : base(block, style, space, space.Direction.LineDirection)
    {
    }

    // Columns have to be high enough for the floating box, or have to become higher for it.
    public void ReportFloat(PlacedFloat box)
    {
        _unbreakableSize = LayoutUnit.Max(_unbreakableSize, box.UnbreakableSize);
        if (box.SpaceShortage is { } shortage)
        {
            _spaceShortage = LayoutUnit.Min(_spaceShortage ?? shortage, shortage);
        }
    }

    public LayoutResult Build()
    {
        AddLineChildren(Children, 0, Children.Count, default, LineHeight);
        if (Annotations is not null)
        {
            AddAnnotations(Annotations, default, LineHeight);
        }

        return new LayoutResult(this, LayoutStatus.Success, new LineFragment(this));
    }
}
