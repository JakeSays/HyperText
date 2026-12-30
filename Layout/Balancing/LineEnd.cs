using HyperText.Layout.Inline;

namespace HyperText.Layout.Balancing;

// A place where a line can end, or where it has to end.
internal readonly struct LineEnd
{
    // Where the next line starts, after the spaces at the end of this one
    public InlinePosition Next { get; }

    // The end of the text before these spaces
    public InlinePosition VisibleEnd { get; }

    // Whether the line has a hyphen at the end.
    public bool IsHyphenated { get; }

    public LineEnd(InlinePosition next, InlinePosition visibleEnd, bool isHyphenated)
    {
        Next = next;
        VisibleEnd = visibleEnd;
        IsHyphenated = isHyphenated;
    }
}
