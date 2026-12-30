// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class FontStyleGroup
{
    public CssValueKeyword WebkitFontSmoothing { get; set; }

    public CssValue WebkitLocale { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue FontFamily { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue FontFeatureSettings { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontKerning { get; set; }

    public CssValue FontLanguageOverride { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontOpticalSizing { get; set; }

    public CssValue FontPalette { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public float FontSize { get; set; }

    public CssValue FontSizeAdjust { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public float FontStretch { get; set; }

    public CssValue FontStyle { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontSynthesisSmallCaps { get; set; }

    public CssValueKeyword FontSynthesisStyle { get; set; }

    public CssValueKeyword FontSynthesisWeight { get; set; }

    public CssValue FontVariantAlternates { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontVariantCaps { get; set; }

    public CssValue FontVariantEastAsian { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontVariantEmoji { get; set; }

    public CssValue FontVariantLigatures { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue FontVariantNumeric { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FontVariantPosition { get; set; }

    public CssValue FontVariationSettings { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public float FontWeight { get; set; }

    public StyleLength LetterSpacing { get; set; }

    public CssValueKeyword TextRendering { get; set; }

    public StyleLength TextSizeAdjust { get; set; }

    public CssValueKeyword TextSpacingTrim { get; set; }

    public StyleLength WordSpacing { get; set; }

    public FontStyleGroup Clone()
    {
        return (FontStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(FontStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(WebkitLocale, other.WebkitLocale)
            || !CssValue.AreEqual(FontFamily, other.FontFamily)
            || !CssValue.AreEqual(FontFeatureSettings, other.FontFeatureSettings)
            || FontKerning != other.FontKerning
            || !CssValue.AreEqual(FontLanguageOverride, other.FontLanguageOverride)
            || FontOpticalSizing != other.FontOpticalSizing
            || !CssValue.AreEqual(FontPalette, other.FontPalette)
            || FontSize != other.FontSize
            || !CssValue.AreEqual(FontSizeAdjust, other.FontSizeAdjust)
            || FontStretch != other.FontStretch
            || !CssValue.AreEqual(FontStyle, other.FontStyle)
            || FontSynthesisSmallCaps != other.FontSynthesisSmallCaps
            || FontSynthesisStyle != other.FontSynthesisStyle
            || FontSynthesisWeight != other.FontSynthesisWeight
            || !CssValue.AreEqual(FontVariantAlternates, other.FontVariantAlternates)
            || FontVariantCaps != other.FontVariantCaps
            || !CssValue.AreEqual(FontVariantEastAsian, other.FontVariantEastAsian)
            || FontVariantEmoji != other.FontVariantEmoji
            || !CssValue.AreEqual(FontVariantLigatures, other.FontVariantLigatures)
            || !CssValue.AreEqual(FontVariantNumeric, other.FontVariantNumeric)
            || FontVariantPosition != other.FontVariantPosition
            || !CssValue.AreEqual(FontVariationSettings, other.FontVariationSettings)
            || FontWeight != other.FontWeight
            || LetterSpacing != other.LetterSpacing
            || TextRendering != other.TextRendering
            || TextSizeAdjust != other.TextSizeAdjust
            || TextSpacingTrim != other.TextSpacingTrim
            || WordSpacing != other.WordSpacing)
        {
            return StyleChange.Layout;
        }

        if (WebkitFontSmoothing != other.WebkitFontSmoothing)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
