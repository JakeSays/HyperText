using HyperText.Layout.Geometry;

namespace HyperText.Layout.Gaps;

// A gap between two rows of columns, or an edge of an element with "column-span: all" between them.
internal readonly struct ColumnRowGap
{
    // The middle of the gap, or the edge of the element
    public LayoutUnit Offset { get; }

    public RowGapKind Kind { get; }

    // If one of the rows does not have as many columns as the other one, the gap is beside an empty
    // place from the first to the second number.
    private readonly int _emptyStart;
    private readonly int _emptyEnd;
    private readonly GapState _emptyState;

    public ColumnRowGap(LayoutUnit offset, RowGapKind kind)
    {
        Offset = offset;
        Kind = kind;
    }

    // The gap between two rows with these numbers of columns
    public ColumnRowGap(LayoutUnit offset, int countBefore, int countAfter)
        : this(offset, RowGapKind.Row)
    {
        _emptyStart = int.Min(countBefore, countAfter);
        _emptyEnd = int.Max(countBefore, countAfter);
        _emptyState = countBefore > countAfter
            ? GapState.EmptyAfter
            : GapState.EmptyBefore;
    }

    public GapState GetState(int column)
    {
        return column >= _emptyStart && column < _emptyEnd
            ? _emptyState
            : GapState.None;
    }
}
