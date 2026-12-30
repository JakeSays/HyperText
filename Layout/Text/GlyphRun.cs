using System;

namespace HyperText.Layout.Text;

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

    // The offsets of all glyphs, or null if all of them are zero. Those of upright glyphs relate to the middle of the line, and "Y" is the
    // direction of the line.
    public GlyphOffset[]? Offsets { get; }

    // The text that contains the characters of the glyphs. It is null on the screen, where nobody needs it for drawing.
    public string? Text { get; }

    public GlyphPose Pose { get; }

    // The width of the glyphs relative to their usual one. It is only different from one if several characters share the place of a single one.
    public float WidthScale { get; }

    // Whether the glyphs are below each other instead of beside each other.
    public bool IsUpright => Pose is GlyphPose.Upright or GlyphPose.UprightSlanted;

    public GlyphRun(
        object? font,
        FontMetrics? metrics,
        bool isCursive,
        ShapedGlyph[] glyphs,
        GlyphOffset[]? offsets,
        bool isIdeographic = false,
        string? text = null,
        GlyphPose pose = GlyphPose.Turned,
        float widthScale = 1)
    {
        Pose = pose;
        WidthScale = widthScale;
        Text = text;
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

    // Other glyphs of the same font
    public GlyphRun Replace(ShapedGlyph[] glyphs, GlyphOffset[]? offsets, string? text)
    {
        return new GlyphRun(Font, Metrics, IsCursive, glyphs, offsets, IsIdeographic, text, Pose, WidthScale);
    }

    // The same characters with narrower glyphs
    public GlyphRun Narrow(ShapedGlyph[] glyphs, GlyphOffset[]? offsets, float scale)
    {
        return new GlyphRun(Font, Metrics, IsCursive, glyphs, offsets, IsIdeographic, Text, Pose, scale);
    }
}
