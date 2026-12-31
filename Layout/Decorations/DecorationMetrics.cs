using HyperText.Layout.Text;

namespace HyperText.Layout.Decorations;

// The sizes of a font that the lines below, above and through a text depend on
internal sealed class DecorationMetrics
{
    public FontMetrics Metrics { get; }

    // The size of the font itself
    public float Size { get; }

    // The place and the thickness of a line below the text, or null if the font does not contain
    // them.
    public float? UnderlinePosition { get; }

    public float? UnderlineThickness { get; }

    // The height of the letters in whole pixels
    public float Ascent => Metrics.Ascent.ToSingle();

    public DecorationMetrics(FontMetrics metrics, float size, float? underlinePosition, float? underlineThickness)
    {
        Metrics = metrics;
        Size = size;
        UnderlinePosition = underlinePosition;
        UnderlineThickness = underlineThickness;
    }
}
