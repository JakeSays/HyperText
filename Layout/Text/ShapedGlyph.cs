namespace HyperText.Layout.Text;

internal readonly struct ShapedGlyph
{
    // The number of the glyph in its font
    public ushort Index { get; }

    // Whether the glyphs beside a cut stay the same if the text is cut before this one.
    public bool IsSafeToBreakBefore { get; }

    // The distance to the next glyph, in 65,536ths of a pixel
    public int Advance { get; }

    // The first character that the glyph stands for, in the text of the whole block
    public int Character { get; }

    public ShapedGlyph(ushort index, int advance, int character, bool isSafeToBreakBefore)
    {
        Index = index;
        Advance = advance;
        Character = character;
        IsSafeToBreakBefore = isSafeToBreakBefore;
    }

    // The same glyph for another character
    public ShapedGlyph MoveTo(int character)
    {
        return new ShapedGlyph(Index, Advance, character, IsSafeToBreakBefore);
    }

    public ShapedGlyph Widen(int distance)
    {
        return new ShapedGlyph(Index, Advance + distance, Character, IsSafeToBreakBefore);
    }
}
