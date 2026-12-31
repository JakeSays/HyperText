using HyperText.Style;

namespace HyperText.Layout.Inline;

// Where a line of a finished block starts, and whether a later layout can use the line again.
internal readonly struct LineStart
{
    // The style at the end of the line before, or null for the first line
    private readonly ComputedStyle? _style;
    private readonly bool _isAfterForcedBreak;
    private readonly bool _isPastFirstLine;

    public InlinePosition Position { get; }

    // Whether the line only depends on its content and on the width of the block, and not on a
    // floating box for example.
    public bool IsIndependent { get; }

    public LineStart(LineContinuation? start, bool isIndependent)
    {
        IsIndependent = isIndependent;
        if (start is not null)
        {
            Position = start.Position;
            _style = start.Style;
            _isAfterForcedBreak = start.IsAfterForcedBreak;
            _isPastFirstLine = start.IsPastFirstLine;
        }
    }

    private LineStart(LineStart other, InlinePosition position)
    {
        this = other;
        Position = position;
    }

    // The same line after a change of the text before it
    public LineStart Move(int itemDistance, int textDistance)
    {
        return new LineStart(this, new InlinePosition(Position.Item + itemDistance, Position.Text + textDistance));
    }

    public LineContinuation CreateContinuation()
    {
        return new LineContinuation(Position, _style!, _isAfterForcedBreak, _isPastFirstLine);
    }

    public bool IsEqual(LineContinuation start)
    {
        return Position == start.Position
            && _style == start.Style
            && _isAfterForcedBreak == start.IsAfterForcedBreak
            && _isPastFirstLine == start.IsPastFirstLine;
    }
}
