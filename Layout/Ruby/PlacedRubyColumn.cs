using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Text;

namespace HyperText.Layout.Ruby;

// A ruby column while its line is under construction. The base text is a part of the line, and the
// annotation is a list of its own.
internal sealed class PlacedRubyColumn
{
    // The parts of the line that belong to the base text
    public int Start { get; set; }

    public int Count { get; set; }

    public int End => Start + Count;

    public bool IsBelow { get; }

    // The element with the annotation
    public LayoutNode Node { get; }

    // The free space beside the base text
    public RubyInsets Insets { get; set; }

    public List<LineChild> Children { get; } = [];

    // The elements in the annotation
    public LineBoxStack Boxes { get; }

    // The ruby columns in the annotation
    public List<PlacedRubyColumn> InnerColumns => Boxes.RubyColumns;

    // The annotations of the line at the same height
    public RubyLine? Line { get; set; }

    // The height of this annotation and those of the inner columns above and below the baseline of
    // the base text
    public LineMetrics Extent { get; set; }

    // Whether an element around the column already contains the absolute boxes from the annotation.
    public bool IsCollected { get; set; }

    public PlacedRubyColumn(int start, bool isBelow, LayoutNode node, LineBoxStack boxes)
    {
        Start = start;
        IsBelow = isBelow;
        Node = node;
        Boxes = boxes;
    }

    // Moves the annotation together with the boxes of its elements.
    public void Move(LogicalOffset distance)
    {
        MoveParts(distance);
        Boxes.MoveBoxes(distance);
    }

    // The same after the elements have become parts themselves
    public void MoveParts(LogicalOffset distance)
    {
        foreach (var child in Children)
        {
            child.Move(distance);
        }
    }
}
