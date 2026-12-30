namespace HyperText.Layout.Text;

// The part of a text that belongs to a line.
internal readonly struct TextBreakResult
{
    // The glyphs, or null if nothing fits on the line and the caller has another idea.
    public ShapedText? Shape { get; }

    public int BreakPosition { get; }

    // Whether a hyphen has to follow, because the line ends within a word.
    public bool IsHyphenated { get; }

    // Whether the text is wider than the available space.
    public bool IsOverflowing { get; }

    // Whether the part consists only of spaces that hang over the end of the line.
    public bool HasOnlySpaces { get; }

    public TextBreakResult(ShapedText? shape, int breakPosition, bool isHyphenated, bool isOverflowing, bool hasOnlySpaces)
    {
        Shape = shape;
        BreakPosition = breakPosition;
        IsHyphenated = isHyphenated;
        IsOverflowing = isOverflowing;
        HasOnlySpaces = hasOnlySpaces;
    }
}
