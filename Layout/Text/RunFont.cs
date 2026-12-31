namespace HyperText.Layout.Text;

// A font at a certain size. The layout only passes it on: the painter uses the class of the font
// provider, and an application gets the public part.
internal abstract class RunFont
{
    // In pixels of the screen
    public abstract float Size { get; }

    public abstract GlyphFont GlyphFont { get; }
}
