using System;
using HarfBuzzSharp;
using Buffer = HarfBuzzSharp.Buffer;

namespace HyperText.Painting.Fonts;

// Owns a font of HarfBuzz, which calls our code for the widths of glyphs. The library keeps the font and the object with these functions until
// somebody disposes the font, so that object must not refer to this one: the garbage collector could never find it then.
internal sealed class ShapingFont
{
    private static readonly FontFunctions PlainFunctions = CreatePlainFunctions();
    private static readonly FontFunctions FinderFunctions = CreateFinderFunctions();

    // The font for everything that our functions do not do
    private readonly Font _parent;
    private readonly Font _font;

    public ShapingFont(FontFace face, GlyphSizes sizes, float size)
    {
        _parent = face.CreateShapingFont(size);
        _font = new Font(_parent);
        _font.SetFontFunctions(PlainFunctions, sizes);
    }

    // A font that does not use all of its glyphs. It is slower.
    public ShapingFont(FontFace face, GlyphFinder finder, float size)
    {
        _parent = face.CreateShapingFont(size);
        _font = new Font(_parent);
        _font.SetFontFunctions(FinderFunctions, finder);
    }

    ~ShapingFont()
    {
        _font.Dispose();
        _parent.Dispose();
    }

    public void Shape(Buffer buffer, Feature[] features)
    {
        _font.Shape(buffer, features);
        GC.KeepAlive(this);
    }

    // In HarfBuzz, the distance to a glyph below is negative.
    private static FontFunctions CreatePlainFunctions()
    {
        var functions = new FontFunctions();
        functions.SetHorizontalGlyphAdvanceDelegate(static (_, data, glyph) => ((GlyphSizes)data).GetAdvance(glyph), null);
        functions.SetVerticalGlyphAdvanceDelegate(static (_, data, glyph) => -((GlyphSizes)data).Vertical.GetAdvance(glyph), null);
        functions.SetVerticalGlyphOriginDelegate(
            static (_, data, glyph, out x, out y) =>
            {
                var sizes = ((GlyphSizes)data).Vertical;
                x = sizes.GetOriginX(glyph);
                y = sizes.GetOriginY(glyph);
                return true;
            },
            null);
        functions.MakeImmutable();
        return functions;
    }

    private static FontFunctions CreateFinderFunctions()
    {
        const uint NoSelector = 0;
        var functions = new FontFunctions();
        functions.SetHorizontalGlyphAdvanceDelegate(static (_, data, glyph) => ((GlyphFinder)data).GetAdvance(glyph), null);
        functions.SetVerticalGlyphAdvanceDelegate(static (_, data, glyph) => -((GlyphFinder)data).GetVerticalAdvance(glyph), null);
        functions.SetVerticalGlyphOriginDelegate(
            static (_, data, glyph, out x, out y) =>
            {
                var finder = (GlyphFinder)data;
                x = finder.GetVerticalOriginX(glyph);
                y = finder.GetVerticalOriginY(glyph);
                return true;
            },
            null);
        functions.SetNominalGlyphDelegate(
            static (font, data, character, out glyph) =>
                ((GlyphFinder)data).FindGlyph(font.Parent, character, NoSelector, out glyph),
            null);
        functions.SetVariationGlyphDelegate(
            static (font, data, character, selector, out glyph) =>
                ((GlyphFinder)data).FindGlyph(font.Parent, character, selector, out glyph),
            null);
        functions.MakeImmutable();
        return functions;
    }
}
