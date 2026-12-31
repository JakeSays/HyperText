using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// Questions about the properties "fill" and "stroke".
internal static class SvgPaints
{
    private static readonly ImmutableArray<CssValueKeyword> UsualOrder = [CssValueKeyword.Fill, CssValueKeyword.Stroke, CssValueKeyword.Markers];

    public static bool HasFill(ComputedStyle style)
    {
        return !IsNone(style.Shape.Fill);
    }

    public static bool HasStroke(ComputedStyle style)
    {
        return !IsNone(style.Shape.Stroke);
    }

    // The three parts of a shape in the order of drawing. The property only contains the words that
    // do not follow from others.
    public static ImmutableArray<CssValueKeyword> FindOrder(ComputedStyle style)
    {
        const int PartCount = 3;
        var order = ImmutableArray.CreateBuilder<CssValueKeyword>(PartCount);
        switch (style.Shape.PaintOrder)
        {
            case CssListValue list:
                foreach (var value in list.Values)
                {
                    order.Add(((CssKeywordValue)value).Keyword);
                }

                break;
            case CssKeywordValue { Keyword: CssValueKeyword.Fill or CssValueKeyword.Stroke or CssValueKeyword.Markers } keyword:
                order.Add(keyword.Keyword);
                break;
            default:
                return UsualOrder;
        }

        foreach (var part in UsualOrder)
        {
            if (!order.Contains(part))
            {
                order.Add(part);
            }
        }

        return order.DrainToImmutable();
    }

    // Whether the inside of a shape or of a letter covers a part of its line.
    public static bool HasStrokeBelowFill(ComputedStyle style)
    {
        var order = FindOrder(style);
        return order.IndexOf(CssValueKeyword.Stroke) < order.IndexOf(CssValueKeyword.Fill);
    }

    // Whether the value is the word "none".
    public static bool IsNone(CssValue paint)
    {
        return paint is CssKeywordValue { Keyword: CssValueKeyword.None };
    }
}
