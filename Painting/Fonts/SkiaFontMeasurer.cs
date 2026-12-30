using System;
using HyperText.Css.Syntax;
using HyperText.Layout.Formulas;
using HyperText.Layout.Text;
using HyperText.Painting.Fonts.Formulas;
using HyperText.Painting.Fonts.Web;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Formulas;

namespace HyperText.Painting.Fonts;

// Tells the style engine the sizes of characters, for units such as "ex" and "ch". It has to know them before the layout.
internal sealed class SkiaFontMeasurer : FontMeasurer
{
    private readonly FontLibrary _library;
    private readonly FontSettings _settings;
    private readonly FontRendering _rendering;
    private readonly WebFontCollection? _webFonts;

    public SkiaFontMeasurer(
        FontSettings? settings = null,
        FontRendering? rendering = null,
        FontLibrary? library = null,
        WebFontCollection? webFonts = null)
    {
        _settings = settings ?? new FontSettings();
        _rendering = rendering ?? FontRendering.Default;
        _library = library ?? FontLibrary.Shared;
        _webFonts = webFonts;
    }

    // The same settings together with the fonts of a document
    public SkiaFontMeasurer WithWebFonts(WebFontCollection webFonts)
    {
        return new SkiaFontMeasurer(_settings, _rendering, _library, webFonts);
    }

    // Whether the measurer knows the fonts of a document.
    public bool Uses(WebFontCollection webFonts)
    {
        return _webFonts == webFonts;
    }

    public override float GetUnitSize(FontStyleGroup font, CssUnit unit, bool hasUprightLetters)
    {
        // Some fonts of a style sheet are only for a part of all characters. The first one for this character counts.
        const char WideCharacter = '\u6C34';
        var character = unit switch
        {
            CssUnit.Ex or CssUnit.Cap => ' ',
            CssUnit.Ch => '0',
            CssUnit.Ic => WideCharacter,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit does not depend on a character."),
        };
        var sizedFont = CreateFont(font, character);
        switch (unit)
        {
            case CssUnit.Ex:
                return sizedFont.Metrics.XHeight;
            case CssUnit.Cap:
                return sizedFont.SkiaFont.Metrics.CapHeight;
            default:
                var isNarrow = unit is CssUnit.Ch && !hasUprightLetters;
                var defaultSize = isNarrow
                    ? sizedFont.Size / 2
                    : sizedFont.Size;
                return GetCharacterSize(sizedFont, character, hasUprightLetters, defaultSize);
        }
    }

    public override float GetNormalLineHeight(FontStyleGroup font)
    {
        return CreateFont(font, ' ').Metrics.LineSpacing.ToSingle();
    }

    public override ScriptScale? FindScriptScale(FontStyleGroup font)
    {
        var sizedFont = CreateFont(font, ' ');
        return FormulaTable.Create(sizedFont.Face, sizedFont.Size) is { } table
            ? new ScriptScale(
                table.GetConstant(FormulaConstant.ScriptPercentScaleDown),
                table.GetConstant(FormulaConstant.ScriptScriptPercentScaleDown))
            : null;
    }

    // The width of a character, or its height if it is upright in a vertical line
    private static float GetCharacterSize(SizedFont font, char character, bool isUpright, float defaultSize)
    {
        var glyph = font.SkiaFont.GetGlyph(character);
        if (glyph == 0)
        {
            return defaultSize;
        }

        var advance = isUpright
            ? font.GetVerticalAdvance(glyph)
            : font.GetAdvance(glyph);
        return advance / (float)ShapedText.AdvancePartsPerPixel;
    }

    // The style engine can still change the group after this, so the font is not kept.
    private SizedFont CreateFont(FontStyleGroup font, char character)
    {
        var styledFont = new StyledFont(_library, _webFonts, _settings, _rendering, font);
        styledFont.RequestFamily(character);
        return styledFont.FindFamily(character);
    }
}
