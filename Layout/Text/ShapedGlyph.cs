namespace Std.Html.Layout.Text;

internal readonly struct ShapedGlyph
{
    // The number of the glyph in its font
    public ushort Index { get; }

    // Whether text can be cut before this glyph without a change of the glyphs beside the cut.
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

    public ShapedGlyph Widen(int distance)
    {
        return new ShapedGlyph(Index, Advance + distance, Character, IsSafeToBreakBefore);
    }
}
