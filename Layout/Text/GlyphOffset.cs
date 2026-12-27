namespace Std.Html.Layout.Text;

// How far a glyph is away from its usual place, in pixels.
internal readonly struct GlyphOffset
{
    public float X { get; }

    public float Y { get; }

    public GlyphOffset(float x, float y)
    {
        X = x;
        Y = y;
    }
}
