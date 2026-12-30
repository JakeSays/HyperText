namespace HyperText.Layout.Text;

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

    // Moves the glyph along its line.
    public GlyphOffset Move(float distance, bool isUpright)
    {
        return isUpright
            ? new GlyphOffset(X, Y + distance)
            : new GlyphOffset(X + distance, Y);
    }
}
