using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// The margins of an item along and across the line of a flexbox.
internal struct FlexEdges
{
    private readonly bool _isColumn;

    public LayoutUnit MainStart { get; set; }

    public LayoutUnit MainEnd { get; set; }

    public LayoutUnit CrossStart { get; set; }

    public LayoutUnit CrossEnd { get; set; }

    public readonly LayoutUnit MainSum => MainStart + MainEnd;

    public readonly LayoutUnit CrossSum => CrossStart + CrossEnd;

    // The margins have the direction of the flexbox.
    public FlexEdges(BoxStrut margins, bool isColumn)
    {
        _isColumn = isColumn;
        MainStart = isColumn
            ? margins.BlockStart
            : margins.InlineStart;
        MainEnd = isColumn
            ? margins.BlockEnd
            : margins.InlineEnd;
        CrossStart = isColumn
            ? margins.InlineStart
            : margins.BlockStart;
        CrossEnd = isColumn
            ? margins.InlineEnd
            : margins.BlockEnd;
    }

    public override readonly string ToString()
    {
        var name = _isColumn
            ? "column"
            : "row";
        return $"{name} {MainStart} {MainEnd} {CrossStart} {CrossEnd}";
    }
}
