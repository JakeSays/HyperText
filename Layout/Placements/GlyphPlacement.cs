using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>A glyph with its place.</summary>
public readonly struct GlyphPlacement
{
    /// <summary>The number of the glyph in its font.</summary>
    public int Index { get; }

    /// <summary>
    /// The place of the glyph on the baseline, in the coordinates of its <see cref="GlyphGroup" />.
    /// </summary>
    public PointF Position { get; }

    /// <summary>
    /// The distance to the next glyph, which contains <c>letter-spacing</c> and
    /// <c>word-spacing</c>.
    /// </summary>
    public float Advance { get; }

    /// <summary>
    /// The first character in <see cref="TextPlacement.Text" /> that the glyph stands for. Several
    /// characters can share a glyph, and a character can have several glyphs. The number is -1 for
    /// an emphasis mark.
    /// </summary>
    public int TextIndex { get; }

    internal GlyphPlacement(int index, PointF position, float advance, int textIndex)
    {
        Index = index;
        Position = position;
        Advance = advance;
        TextIndex = textIndex;
    }
}
