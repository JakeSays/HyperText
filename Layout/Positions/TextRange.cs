namespace HyperText.Layout.Positions;

// Some characters in the text of a block
internal readonly struct TextRange
{
    public int Start { get; }

    public int End { get; }

    public int Length => End - Start;

    public bool IsEmpty => End <= Start;

    public TextRange(int start, int end)
    {
        Start = start;
        End = end;
    }
}
