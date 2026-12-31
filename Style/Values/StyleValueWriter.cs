using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// Turns the stored values back into values of the parser, whose text is that of a computed style in
// a browser.
internal static class StyleValueWriter
{
    private const float FullPercentage = 100;

    public static CssValue WriteValue(CssValue value)
    {
        return value;
    }

    public static CssValue WriteKeyword(CssValueKeyword keyword)
    {
        return CssKeywordValue.Create(keyword);
    }

    public static CssValue WriteLength(StyleLength length)
    {
        return length.Kind switch
        {
            StyleLengthKind.Keyword => CssKeywordValue.Create(length.Keyword),
            StyleLengthKind.Pixels => CssNumericValue.Create(length.Number, CssUnit.Pixel),
            StyleLengthKind.Percentage => CssNumericValue.Create(length.Percentage, CssUnit.Percentage),
            StyleLengthKind.Number => CssNumericValue.Create(length.Number, CssUnit.Number),
            StyleLengthKind.Sum => new CssMathValue(CssMathSum.Create(length.Calculation!.Node)!.Value.ToNode(), length.Calculation.Range),
            StyleLengthKind.Calculation => length.Calculation!,
            _ => throw new ArgumentOutOfRangeException(nameof(length), length.Kind, "The kind is not defined."),
        };
    }

    public static CssValue WriteColor(StyleColor color)
    {
        return color.Expression ?? new CssColorValue(color.Resolve(default));
    }

    public static CssValue WriteDisplay(StyleDisplay display)
    {
        return display.ToValue();
    }

    public static CssValue WriteLines(StyleTextLines lines)
    {
        if (lines is StyleTextLines.None)
        {
            return CssKeywordValue.Create(CssValueKeyword.None);
        }

        // Browsers do not report the lines for mistakes together with other ones.
        if (lines is StyleTextLines.SpellingError)
        {
            return CssKeywordValue.Create(CssValueKeyword.SpellingError);
        }

        if (lines is StyleTextLines.GrammarError)
        {
            return CssKeywordValue.Create(CssValueKeyword.GrammarError);
        }

        var values = ImmutableArray.CreateBuilder<CssValue>();
        Add(StyleTextLines.Underline, CssValueKeyword.Underline);
        Add(StyleTextLines.Overline, CssValueKeyword.Overline);
        Add(StyleTextLines.LineThrough, CssValueKeyword.LineThrough);
        Add(StyleTextLines.Blink, CssValueKeyword.Blink);
        return new CssListValue(CssListSeparator.Space, values.DrainToImmutable());

        void Add(StyleTextLines line, CssValueKeyword keyword)
        {
            if ((lines & line) != 0)
            {
                values.Add(CssKeywordValue.Create(keyword));
            }
        }
    }

    public static CssValue WriteInteger(int number)
    {
        return CssNumericValue.Create(number, CssUnit.Integer);
    }

    public static CssValue WriteNumber(float number)
    {
        return CssNumericValue.Create(number, CssUnit.Number);
    }

    public static CssValue WriteFontStretch(float stretch)
    {
        return CssNumericValue.Create(stretch * FullPercentage, CssUnit.Percentage);
    }

    public static CssValue WritePixels(float pixels)
    {
        return CssNumericValue.Create(pixels, CssUnit.Pixel);
    }
}
