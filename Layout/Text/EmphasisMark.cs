using System.Numerics;

namespace HyperText.Layout.Text;

// The small mark above or below each character of a text, for the property "text-emphasis".
internal sealed class EmphasisMark
{
    public string Text { get; }

    // The room that the mark needs above and below its own baseline
    public LineMetrics Metrics { get; }

    // The font, or null if all fonts lack the mark
    public RunFont? Font { get; }

    // The sizes of that font
    public FontMetrics? FontMetrics { get; }

    public ushort Glyph { get; }

    // The middle of the visible part of the glyph, relative to its place on the baseline
    public Vector2 Center { get; }

    // Whether the mark stays upright in a vertical line.
    public GlyphPose Pose { get; }

    // A mark that none of the fonts contains
    public EmphasisMark(string text, LineMetrics metrics)
    {
        Text = text;
        Metrics = metrics;
    }

    public EmphasisMark(string text, LineMetrics metrics, RunFont font, FontMetrics fontMetrics, ushort glyph, Vector2 center, GlyphPose pose)
        : this(text, metrics)
    {
        Font = font;
        FontMetrics = fontMetrics;
        Glyph = glyph;
        Center = center;
        Pose = pose;
    }
}
