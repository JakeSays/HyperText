namespace HyperText.Layout.Text;

// The small mark above or below each character of a text, for the property "text-emphasis".
internal sealed class EmphasisMark
{
    public string Text { get; }

    // The room that the mark needs above and below its own baseline
    public LineMetrics Metrics { get; }

    // The font as an object of the font provider, for the painter. It is null if all fonts lack the mark.
    public object? Font { get; }

    public ushort Glyph { get; }

    // Whether the mark stays upright in a vertical line.
    public GlyphPose Pose { get; }

    public EmphasisMark(string text, LineMetrics metrics, object? font, ushort glyph, GlyphPose pose)
    {
        Text = text;
        Metrics = metrics;
        Font = font;
        Glyph = glyph;
        Pose = pose;
    }
}
