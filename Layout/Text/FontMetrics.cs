using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Text;

// The sizes of the first font of a style. The font provider rounds the ascent and the descent to whole pixels.
internal sealed class FontMetrics
{
    public LayoutUnit Ascent { get; }

    public LayoutUnit Descent { get; }

    // The usual distance between two baselines
    public LayoutUnit LineSpacing { get; }

    // The height of the letter "x"
    public float XHeight { get; }

    public float SpaceWidth { get; }

    // The width of the digit "0"
    public float ZeroWidth { get; }

    // These two only serve to compute the size of a text field.
    public float AverageCharacterWidth { get; }

    public float MaximumCharacterWidth { get; }

    private LayoutUnit Height => Ascent + Descent;

    public FontMetrics(
        LayoutUnit ascent,
        LayoutUnit descent,
        LayoutUnit lineSpacing,
        float xHeight,
        float spaceWidth,
        float zeroWidth,
        float averageCharacterWidth,
        float maximumCharacterWidth)
    {
        ZeroWidth = zeroWidth;
        AverageCharacterWidth = averageCharacterWidth;
        MaximumCharacterWidth = maximumCharacterWidth;
        Ascent = ascent;
        Descent = descent;
        LineSpacing = lineSpacing;
        XHeight = xHeight;
        SpaceWidth = spaceWidth;
    }

    // The space above and below the baseline. A baseline in the middle, for vertical lines, is also on a whole pixel.
    public LineMetrics GetLineMetrics(bool hasCentralBaseline)
    {
        if (!hasCentralBaseline)
        {
            return new LineMetrics(Ascent, Descent);
        }

        var descent = LayoutUnit.FromPixels(Height.ToInteger() / 2);
        return new LineMetrics(Height - descent, descent);
    }
}
