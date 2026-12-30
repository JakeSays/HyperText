namespace HyperText.Css.Syntax;

// A place in the text of a style sheet. The end is the position after the last character.
internal readonly struct CssSourceRange
{
    public int Start { get; }

    public int End { get; }

    public CssSourceRange(int start, int end)
    {
        Start = start;
        End = end;
    }

    // Ranges that only touch each other do not overlap.
    public bool Overlaps(CssSourceRange other)
    {
        return int.Max(Start, other.Start) < int.Min(End, other.End);
    }
}
