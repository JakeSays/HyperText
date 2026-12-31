using HyperText.Layout.Text;

namespace HyperText.Layout.Tests;

// The font of the class "AhemFontProvider" with a certain size
internal sealed class AhemFont : RunFont
{
    private static readonly AhemGlyphFont Glyphs = new();

    public override float Size { get; }

    public override GlyphFont GlyphFont => Glyphs;

    public AhemFont(float size)
    {
        Size = size;
    }
}
