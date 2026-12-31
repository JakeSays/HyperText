using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// The property "font-size-adjust": a certain part of the letters gets the same size in all fonts,
// for example the height of "x".
internal sealed class SizeAdjustment
{
    private readonly CssValueKeyword _measure;

    // The size of the part, relative to the size of the text
    private readonly float _share;
    private readonly float _textSize;

    // The size that the first font of the style needs. Chrome measures every other font at this
    // size, because the result depends on it a little.
    public float FirstSize { get; private set; }

    private SizeAdjustment(CssValueKeyword measure, float share, float textSize)
    {
        _measure = measure;
        _share = share;
        _textSize = textSize;
        FirstSize = textSize;
    }

    // The result is null if all fonts keep their size. The function creates the first font of the
    // style with a certain size. Its letters can be the example for all others.
    public static SizeAdjustment? Create(CssValue value, float textSize, Func<float, SizedFont> createFirstFont)
    {
        var measure = value is CssPairValue { First: CssKeywordValue keyword }
            ? keyword.Keyword
            : CssValueKeyword.ExHeight;
        var share = value is CssPairValue pair
            ? pair.Second
            : value;
        switch (share)
        {
            case CssNumericValue number:
                var adjustment = new SizeAdjustment(measure, (float)number.Number, textSize);
                var size = adjustment.FindSize(createFirstFont(textSize));
                adjustment.FirstSize = adjustment.FindSize(createFirstFont(size));
                return adjustment;
            case CssKeywordValue { Keyword: CssValueKeyword.FromFont }:
                return new SizeAdjustment(measure, Measure(createFirstFont(textSize), measure), textSize);
            default:
                return null;
        }
    }

    // The size at which the letters of a font have the right height
    public float FindSize(SizedFont font)
    {
        var share = Measure(font, _measure);
        return share > 0
            ? _share / share * _textSize
            : font.Size;
    }

    // If the font does not have the letter, the result is that of a letter with the size of the
    // text.
    private static float Measure(SizedFont font, CssValueKeyword measure)
    {
        const char WideCharacter = '\u6C34';
        if (font.Size == 0)
        {
            return 0;
        }

        var size = measure switch
        {
            CssValueKeyword.ExHeight => font.Metrics.XHeight,
            CssValueKeyword.CapHeight => font.SkiaFont.Metrics.CapHeight,
            CssValueKeyword.ChWidth => FindAdvance(font, '0', true),
            CssValueKeyword.IcWidth => FindAdvance(font, WideCharacter, true),
            CssValueKeyword.IcHeight => FindAdvance(font, WideCharacter, false),
            _ => throw new InvalidOperationException($"The measure {measure} is not defined."),
        };
        return size > 0 || measure is CssValueKeyword.ExHeight
            ? size / font.Size
            : 1;
    }

    // The distance to the next character in horizontal or in vertical text
    private static float FindAdvance(SizedFont font, char character, bool isHorizontal)
    {
        var glyph = font.SkiaFont.GetGlyph(character);
        if (glyph == 0)
        {
            return 0;
        }

        var advance = isHorizontal
            ? font.GetAdvance(glyph)
            : font.GetVerticalAdvance(glyph);
        return advance / (float)ShapedText.AdvancePartsPerPixel;
    }
}
