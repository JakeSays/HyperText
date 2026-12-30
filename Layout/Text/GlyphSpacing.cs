namespace HyperText.Layout.Text;

// Additional distances before and after a character, in 65,536ths of a pixel.
internal readonly struct GlyphSpacing
{
    public int Before { get; }

    public int After { get; }

    public GlyphSpacing(int before, int after)
    {
        Before = before;
        After = after;
    }
}
