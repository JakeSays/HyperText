using System;
using Std.Html.Css.Syntax;
using Std.Html.Layout.Text;
using Std.Html.Style;
using Std.Html.Style.Environment;

namespace Std.Html.Painting.Fonts;

// Tells the style engine the sizes of characters, for units such as "ex" and "ch". It has to know them before the layout.
internal sealed class SkiaFontMeasurer : FontMeasurer
{
    private readonly FontLibrary _library;
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;

    public SkiaFontMeasurer(FontSettings? settings = null, FontRendering? rendering = null, FontLibrary? library = null)
    {
        _settings = settings ?? new FontSettings();
        _rendering = rendering ?? FontRendering.Default;
        _library = library ?? FontLibrary.Shared;
    }

    public override float GetUnitSize(FontStyleGroup font, CssUnit unit)
    {
        const char WideCharacter = '\u6C34';
        var sizedFont = CreateFont(font);
        return unit switch
        {
            CssUnit.Ex => sizedFont.Metrics.XHeight,
            CssUnit.Cap => sizedFont.SkiaFont.Metrics.CapHeight,
            CssUnit.Ch => GetCharacterWidth(sizedFont, '0', sizedFont.Size / 2),
            CssUnit.Ic => GetCharacterWidth(sizedFont, WideCharacter, sizedFont.Size),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit does not depend on a character."),
        };
    }

    public override float GetNormalLineHeight(FontStyleGroup font)
    {
        return CreateFont(font).Metrics.LineSpacing.ToSingle();
    }

    private static float GetCharacterWidth(SizedFont font, char character, float defaultWidth)
    {
        var glyph = font.SkiaFont.GetGlyph(character);
        return glyph == 0
            ? defaultWidth
            : font.GetAdvance(glyph) / (float)ShapedText.AdvancePartsPerPixel;
    }

    // The style engine can still change the group after this, so the font is not kept.
    private SizedFont CreateFont(FontStyleGroup font)
    {
        return new StyledFont(_library, _settings, _rendering, font).Primary;
    }
}
