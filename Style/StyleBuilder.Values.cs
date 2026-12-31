using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

// Conversions for a few properties whose computed value differs from the specified one.
internal sealed partial class StyleBuilder
{
    // The width of a line around letters relates to the size of the font: one unit is this part of
    // it.
    private const float StrokePartsPerSize = 48;

    private const double HalfPercentage = 50;

    // In degrees
    private const double HalfTurn = 180;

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

    // The words with "flow" replace those with "flex" and have the same meaning, so the layout only
    // has to know one of them.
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

    // Copies the value of an old property for a single direction, such as
    // "-webkit-transform-origin-x", into the new one.
    public void ReplaceOriginPart(CssPropertyId part)
    {
        switch (part)
        {
            case CssPropertyId.WebkitPerspectiveOriginX:
                ChangeEffect().PerspectiveOrigin = ReplaceCoordinate(Effect.PerspectiveOrigin, 0, Rare.WebkitPerspectiveOriginX);
                break;
            case CssPropertyId.WebkitPerspectiveOriginY:
                ChangeEffect().PerspectiveOrigin = ReplaceCoordinate(Effect.PerspectiveOrigin, 1, Rare.WebkitPerspectiveOriginY);
                break;
            case CssPropertyId.WebkitTransformOriginX:
                ChangeEffect().TransformOrigin = ReplaceCoordinate(Effect.TransformOrigin, 0, Rare.WebkitTransformOriginX);
                break;
            case CssPropertyId.WebkitTransformOriginY:
                ChangeEffect().TransformOrigin = ReplaceCoordinate(Effect.TransformOrigin, 1, Rare.WebkitTransformOriginY);
                break;
            case CssPropertyId.WebkitTransformOriginZ:
                ChangeEffect().TransformOrigin = ReplaceCoordinate(Effect.TransformOrigin, 2, Rare.WebkitTransformOriginZ);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(part), part, "The property is not a part of an origin.");
        }
    }

    private static CssListValue ReplaceCoordinate(CssValue origin, int index, CssValue coordinate)
    {
        var center = CssNumericValue.Create(HalfPercentage, CssUnit.Percentage);
        List<CssValue> coordinates = origin switch
        {
            CssPairValue pair => [pair.First, pair.Second],
            CssListValue list => [.. list.Values],
            _ => [center, center],
        };
        while (coordinates.Count <= index)
        {
            coordinates.Add(CssNumericValue.Create(0, CssUnit.Pixel));
        }

        coordinates[index] = coordinate;
        return new CssListValue(CssListSeparator.Space, [.. coordinates]);
    }

    // The widths of the lines between columns. Each of them is rounded like that of a border.
    private CssValue ToLineWidths(CssValue value)
    {
        return value switch
        {
            CssListValue list => new CssListValue(list.Separator, [.. list.Values.Select(ToLineWidths)]),
            CssFunctionValue { Arguments: [var count, var widths] } repeat =>
                new CssFunctionValue(repeat.Name, [count.Compute(_context), ToLineWidths(widths)]),
            _ => CssNumericValue.Create(ToLineWidth(value), CssUnit.Pixel),
        };
    }

    // Each word for the shape of a corner stands for a number.
    private CssValue ToCornerShape(CssValue value)
    {
        var curvature = value switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Bevel } => 0,
            CssKeywordValue { Keyword: CssValueKeyword.Notch } => double.NegativeInfinity,
            CssKeywordValue { Keyword: CssValueKeyword.Round } => 1,
            CssKeywordValue { Keyword: CssValueKeyword.Scoop } => -1,
            CssKeywordValue { Keyword: CssValueKeyword.Square } => double.PositiveInfinity,
            CssKeywordValue { Keyword: CssValueKeyword.Squircle } => 2,
            CssFunctionValue { Arguments: [CssNumericValue number] } => number.Number,
            CssFunctionValue { Arguments: [var calculation] } => ToUnlimited(ToNumber(calculation)),
            _ => throw new InvalidOperationException($"The value '{value}' is not the shape of a corner."),
        };
        return new CssFunctionValue(CssValueKeyword.Superellipse, [CssNumericValue.Create(curvature, CssUnit.Number)]);

        // The result of a calculation has a limit, but the shape has a meaning for infinity.
        static double ToUnlimited(float number)
        {
            return number switch
            {
                float.MaxValue => double.PositiveInfinity,
                float.MinValue => double.NegativeInfinity,
                _ => number,
            };
        }
    }

    // The word "reverse" is the same as "auto" with half a turn.
    private CssValue ToPathRotation(CssValue value)
    {
        var isAutomatic = false;
        var angle = 0d;
        var computed = value.Compute(_context);
        var items = computed is CssListValue list
            ? list.Values
            : [computed];
        foreach (var item in items)
        {
            switch (item)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Auto }:
                    isAutomatic = true;
                    break;
                case CssKeywordValue { Keyword: CssValueKeyword.Reverse }:
                    isAutomatic = true;
                    angle += HalfTurn;
                    break;
                case CssNumericValue number:
                    angle += number.Number;
                    break;
                default:
                    throw new InvalidOperationException($"The value '{value}' is not a rotation.");
            }
        }

        var rotation = CssNumericValue.Create(angle, CssUnit.Degree);
        return isAutomatic
            ? new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.Auto), rotation])
            : rotation;
    }

    // The factors for both directions and for the depth. Those that follow from the others are left
    // out.
    private CssValue ToScale(CssValue value)
    {
        if (value is not CssListValue { Values: [var first, .. var others] })
        {
            return value;
        }

        var x = ToNumber(first);
        var y = others.Length > 0
            ? ToNumber(others[0])
            : x;
        var z = others.Length > 1
            ? ToNumber(others[1])
            : 1;
        var values = ImmutableArray.CreateBuilder<CssValue>();
        values.Add(CssNumericValue.Create(x, CssUnit.Number));
        if (!z.Equals(1) || !y.Equals(x))
        {
            values.Add(CssNumericValue.Create(y, CssUnit.Number));
        }

        if (!z.Equals(1))
        {
            values.Add(CssNumericValue.Create(z, CssUnit.Number));
        }

        return new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
    }

    // How deep a formula is inside of others. The value can relate to that of the parent.
    private int ToMathDepth(CssValue value)
    {
        long parentDepth = _parent.User.MathDepth;
        var depth = value switch
        {
            CssFunctionValue { Arguments: [var increase] } => parentDepth + ToInteger(increase),
            CssKeywordValue => _parent.User.MathStyle is CssValueKeyword.Compact
                ? parentDepth + 1
                : parentDepth,
            _ => ToInteger(value),
        };
        return (int)long.Clamp(depth, short.MinValue, short.MaxValue);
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
