using HyperText.Dom;

namespace HyperText.Layout.Positions;

// Two positions in a document, in the order of the document
internal readonly struct PositionRange
{
    public DomPosition Start { get; }

    public DomPosition End { get; }

    public PositionRange(DomPosition start, DomPosition end)
    {
        Start = start;
        End = end;
    }
}
