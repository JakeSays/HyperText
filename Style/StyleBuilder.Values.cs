using System.Collections.Immutable;
using System.Linq;
using Std.Html.Css;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Style.Values;

namespace Std.Html.Style;

// Conversions for a few properties whose computed value differs from the specified one.
internal sealed partial class StyleBuilder
{
    // The width of a line around letters relates to the size of the font: one unit is this part of it.
    private const float StrokePartsPerSize = 48;

    // Numbers that lack a unit are pixels in SVG.
    private StyleLength ToSvgLength(CssValue value)
    {
        var length = ToLength(value);
        return length.Kind is StyleLengthKind.Number
            ? StyleLength.CreatePixels(length.Number * EffectiveZoom)
            : length;
    }

    private CssValue ToDashes(CssValue value)
    {
        if (value.Compute(_context) is not CssListValue list)
        {
            return value;
        }

        return new CssListValue(list.Separator, [.. list.Values.Select(ConvertDash)]);

        CssValue ConvertDash(CssValue dash)
        {
            return dash is CssNumericValue { Unit: CssUnit.Number or CssUnit.Integer } number
                ? CssNumericValue.Create(number.Number * EffectiveZoom, CssUnit.Pixel)
                : dash;
        }
    }

    // The space between words is a length, even for the word "normal".
    private StyleLength ToSpacing(CssValue value)
    {
        var spacing = ToLength(value);
        return spacing.IsNormal
            ? StyleLength.Zero
            : spacing;
    }

    private StyleLength ToLetterSpacing(CssValue value)
    {
        var spacing = ToLength(value);
        return spacing == StyleLength.Zero
            ? new StyleLength(CssValueKeyword.Normal)
            : spacing;
    }

    // A word or an integer
    private StyleLength ToWholeNumber(CssValue value)
    {
        return value is CssKeywordValue { Keyword: var keyword }
            ? new StyleLength(keyword)
            : StyleLength.CreateNumber(ToInteger(value));
    }

    // The words with "flow" replace those with "flex" and have the same meaning, so the layout only has to know one of them.
    private static CssValue ToAlignment(CssValue value)
    {
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.FlexStart }:
                return CssKeywordValue.Create(CssValueKeyword.FlowStart);
            case CssKeywordValue { Keyword: CssValueKeyword.FlexEnd }:
                return CssKeywordValue.Create(CssValueKeyword.FlowEnd);
            case CssPairValue pair:
                return new CssPairValue(ToAlignment(pair.First), ToAlignment(pair.Second), pair.KeepsIdentical);
            case CssListValue list:
                return new CssListValue(list.Separator, [.. list.Values.Select(ToAlignment)]);
            default:
                return value;
        }
    }

    private CssValue ToContent(CssValue value)
    {
        return JoinTexts(value.Compute(_context));
    }

    // Texts that follow each other become one, so that the letters at the border can connect.
    private static CssValue JoinTexts(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return value;
        }

        var values = ImmutableArray.CreateBuilder<CssValue>(list.Values.Length);
        foreach (var item in list.Values)
        {
            if (item is CssStringValue text && values is [.., CssStringValue previous])
            {
                values[^1] = new CssStringValue(previous.Text + text.Text);
            }
            else
            {
                values.Add(JoinTexts(item));
            }
        }

        return new CssListValue(list.Separator, values.DrainToImmutable());
    }

    private float ToStrokeWidth(CssValue value)
    {
        return value is CssKeywordValue { Keyword: var keyword }
            ? GetLineWidth(keyword) * Font.FontSize / StrokePartsPerSize
            : ToPixels(value);
    }

    // The places of several images in one direction.
    private CssValue ToAxes(CssValue value)
    {
        return value.Compute(_context) is CssListValue list
            ? new CssListValue(list.Separator, [.. list.Values.Select(PositionValues.ConvertAxis)])
            : PositionValues.ConvertAxis(value.Compute(_context));
    }

    // A single length is the width. The height follows from the shape of the image.
    private CssValue ToImageSizes(CssValue value)
    {
        var computed = value.Compute(_context);
        return computed is CssListValue list
            ? new CssListValue(list.Separator, [.. list.Values.Select(AddHeight)])
            : AddHeight(computed);

        static CssValue AddHeight(CssValue size)
        {
            return size is CssNumericValue or CssMathValue
                ? new CssPairValue(size, CssKeywordValue.Create(CssValueKeyword.Auto))
                : size;
        }
    }

    private CssValue ToPosition(CssValue value)
    {
        return PositionValues.ConvertPoint(value.Compute(_context));
    }

    private static CssValue ToBoxes(CssValue value)
    {
        return value is CssListValue list
            ? new CssListValue(list.Separator, [.. list.Values.Select(ConvertBox)])
            : ConvertBox(value);

        static CssValue ConvertBox(CssValue box)
        {
            return box is CssKeywordValue { Keyword: var keyword }
                ? CssKeywordValue.Create(KeywordAliases.NormalizeBox(keyword))
                : box;
        }
    }

    private CssValue ToCursor(CssValue value)
    {
        return value is CssKeywordValue { Keyword: var keyword }
            ? CssKeywordValue.Create(KeywordAliases.Normalize(keyword))
            : value.Compute(_context);
    }

    private CssValue ToFontSettings(CssValue value)
    {
        return FontValues.SortSettings(value.Compute(_context));
    }

    private static CssValue ToFontVariants(CssValue value)
    {
        return FontValues.SortVariants(value);
    }

    // The size of text on narrow screens. The word "none" means that it does not change.
    private StyleLength ToTextAdjustment(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.None }
            ? StyleLength.CreatePercentage(FullPercentage)
            : ToLength(value);
    }

    // The side for vertical text is "right", except if the value contains another one.
    private static CssValue ToEmphasisPosition(CssValue value)
    {
        return value is CssListValue { Values: [var line, CssKeywordValue { Keyword: CssValueKeyword.Right }] }
            ? line
            : value;
    }

    // The word "filled" is the default, so that only the shape stays.
    private CssValue ToEmphasis(CssValue value)
    {
        if (value.Compute(_context) is not CssListValue list)
        {
            return value;
        }

        var words = ImmutableArray.CreateBuilder<CssValue>(list.Values.Length);
        foreach (var word in list.Values)
        {
            if (word is not CssKeywordValue { Keyword: CssValueKeyword.Filled })
            {
                words.Add(word);
            }
        }

        return words is [var shape]
            ? shape
            : list;
    }
}
