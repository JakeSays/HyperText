namespace HyperText.Layout.Positions;

// A marked text in a block
internal readonly struct PageMark
{
    public TextRange Range { get; }

    public MarkKind Kind { get; }

    public PageMark(TextRange range, MarkKind kind)
    {
        Range = range;
        Kind = kind;
    }
}
