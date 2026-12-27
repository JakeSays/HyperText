using System;

namespace Std.Html.Layout.Text;

// Neighboring glyphs of the same font. Their order is from left to right.
internal sealed class GlyphRun
{
    // The font as an object of the font provider, for the painter. The layout does not look at it.
    public object? Font { get; }

    // The sizes of that font, or null for an empty area.
    public FontMetrics? Metrics { get; }

    // Whether the letters are connected, so that spaces between them would look wrong.
    public bool IsCursive { get; }

    // Whether these are Chinese, Japanese or Korean characters, which nearly fill their whole area.
    public bool IsIdeographic { get; }

    public ShapedGlyph[] Glyphs { get; }

    // The offsets of all glyphs, or null if all of them are zero.
    public GlyphOffset[]? Offsets { get; }

    public GlyphRun(
        object? font,
        FontMetrics? metrics,
        bool isCursive,
        ShapedGlyph[] glyphs,
        GlyphOffset[]? offsets,
        bool isIdeographic = false)
    {
        if (offsets is not null && offsets.Length != glyphs.Length)
        {
            throw new ArgumentException("Each glyph needs an offset.", nameof(offsets));
        }

        Font = font;
        Metrics = metrics;
        IsCursive = isCursive;
        IsIdeographic = isIdeographic;
        Glyphs = glyphs;
        Offsets = offsets;
    }

    // An empty area
    public static GlyphRun CreateSpace(ShapedGlyph[] glyphs)
    {
        return new GlyphRun(null, null, false, glyphs, null);
    }
}
