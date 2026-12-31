using HyperText.Layout.Text;

namespace HyperText.Layout.Tests;

// The tests do not draw anything, so the font does not need a file.
internal sealed class AhemGlyphFont : GlyphFont
{
    public override string FamilyName => "Ahem";

    public override int Weight => 400;

    public override bool IsItalic => false;

    public override int FaceIndex => 0;

    public AhemGlyphFont()
        : base(false, false)
    {
    }

    public override byte[] ReadFile()
    {
        return [];
    }
}
