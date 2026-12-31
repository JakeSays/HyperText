namespace HyperText.Css.Values;

// A color of a gradient and its place. If the color is missing, the place is the middle between the
// colors next to it.
internal readonly struct CssColorStop
{
    public CssValue? Color { get; }

    // The place is in the middle between those next to it if this is null.
    public CssValue? Position { get; }

    public CssColorStop(CssValue? color, CssValue? position)
    {
        Color = color;
        Position = position;
    }
}
