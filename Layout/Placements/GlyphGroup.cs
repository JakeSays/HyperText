using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Text;

namespace HyperText.Layout.Placements;

/// <summary>Glyphs beside each other with the same font and the same size.</summary>
public sealed class GlyphGroup
{
    /// <summary>The font.</summary>
    public GlyphFont Font { get; }

    /// <summary>The size of the font, in the same unit as the positions of the glyphs.</summary>
    public float Size { get; }

    /// <summary>
    /// The width of the glyphs relative to their usual one. It is only different from 1 if several
    /// digits share the place of one character in a vertical line.
    /// </summary>
    public float WidthScale { get; }

    /// <summary>
    /// The matrix from the coordinates of the glyphs to those of the line, or null if both are the
    /// same. In a vertical line, it turns Chinese and Japanese characters, which stand upright.
    /// </summary>
    public Matrix3x2? Transform { get; }

    /// <summary>The glyphs from left to right.</summary>
    public ImmutableArray<GlyphPlacement> Glyphs { get; }

    internal GlyphGroup(GlyphFont font, float size, float widthScale, Matrix3x2? transform, ImmutableArray<GlyphPlacement> glyphs)
    {
        Font = font;
        Size = size;
        WidthScale = widthScale;
        Transform = transform;
        Glyphs = glyphs;
    }
}
