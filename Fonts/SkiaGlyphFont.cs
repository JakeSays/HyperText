using HyperText.Layout.Text;

namespace HyperText.Fonts;

// A font file for an application that draws the glyphs itself
internal sealed class SkiaGlyphFont : GlyphFont
{
    private readonly FontFace _face;

    public override string FamilyName => _face.Typeface.FamilyName;

    public override int Weight => _face.Typeface.FontWeight;

    public override bool IsItalic => _face.Typeface.IsItalic;

    public override int FaceIndex => _face.FaceIndex;

    public SkiaGlyphFont(FontFace face, bool isBoldSynthetic, bool isItalicSynthetic)
        : base(isBoldSynthetic, isItalicSynthetic)
    {
        _face = face;
    }

    public override byte[] ReadFile()
    {
        return _face.ReadFile();
    }
}
