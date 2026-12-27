namespace Std.Html.Layout.Inline;

// What the lines of a block share while the block is laid out.
internal sealed class LineLayoutContext
{
    private LineBoxStack? _boxes;
    private int _boxesItem;

    // Where the current line starts, or null for the first one.
    public LineContinuation? Start { get; private set; }

    // Where the line after the current one starts. The layout of a line can happen several times until its position is final.
    public LineContinuation? Next { get; set; }

    // Goes on to the next line. Returns false if the current line is the last one.
    public bool MoveToNextLine()
    {
        Start = Next;
        Next = null;
        return Start is not null;
    }

    // The elements that are still open at the start of the current line, or null if the line before did not end there.
    public LineBoxStack? TakeBoxes()
    {
        var boxes = Start is not null && _boxesItem == Start.Position.Item
            ? _boxes
            : null;
        _boxes = null;
        return boxes;
    }

    // Keeps the elements that are open at the end of a line.
    public void KeepBoxes(LineBoxStack boxes, int nextItem)
    {
        _boxes = boxes;
        _boxesItem = nextItem;
    }
}
