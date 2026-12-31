using System;
using System.Collections.Immutable;
using HyperText.Css.Math;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// Turns words such as "right" into percentages. Afterward a position consists only of lengths and
// percentages.
internal static class PositionValues
{
    private const double HalfPercentage = 50;
    private const double FullPercentage = 100;

    // The place in one direction: a word, a length, or a length from the other side such as "right
    // 10px". The parts of the value are computed already.
    public static CssValue ConvertAxis(CssValue value)
    {
        return value switch
        {
            CssKeywordValue { Keyword: var keyword } => ConvertWord(keyword),
            CssPairValue { First: CssKeywordValue { Keyword: CssValueKeyword.Right or CssValueKeyword.Bottom } } pair => ReverseOffset(pair.Second),
            CssPairValue pair => pair.Second,
            _ => value,
        };
    }

    // The places in both directions, optionally with a third one for the depth.
    public static CssValue ConvertPoint(CssValue value)
    {
        switch (value)
        {
            case CssPairValue pair:
                return new CssPairValue(ConvertAxis(pair.First), ConvertAxis(pair.Second), true);
            case CssListValue { Values: [var x, var y, ..] } list:
                var values = ImmutableArray.CreateBuilder<CssValue>(list.Values.Length);
                values.Add(ConvertAxis(x));
                values.Add(ConvertAxis(y));
                var hasDepth = list.Values is [_, _, not CssNumericValue { Number: 0 }, ..];
                if (hasDepth)
                {
                    values.Add(list.Values[2]);
                }

                return new CssListValue(list.Separator, values.DrainToImmutable());
            default:
                return value;
        }
    }

    private static CssValue ConvertWord(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Left or CssValueKeyword.Top => CssNumericValue.Create(0, CssUnit.Percentage),
            CssValueKeyword.Center => CssNumericValue.Create(HalfPercentage, CssUnit.Percentage),
            CssValueKeyword.Right or CssValueKeyword.Bottom => CssNumericValue.Create(FullPercentage, CssUnit.Percentage),
            _ => CssKeywordValue.Create(keyword),
        };
    }

    // The same place, but seen from the opposite side. The value is computed already.
    public static CssValue ReverseOffset(CssValue offset)
    {
        if (offset is CssNumericValue { IsPercentage: true } percentage)
        {
            return CssNumericValue.Create(FullPercentage - percentage.Number, CssUnit.Percentage);
        }

        return Calculate(CssNumericValue.Create(FullPercentage, CssUnit.Percentage), offset, CssMathOperator.Subtract);
    }

    // The sum of two computed lengths
    public static CssValue Add(CssValue first, CssValue second)
    {
        return first is CssNumericValue firstNumber && second is CssNumericValue secondNumber && firstNumber.IsPercentage == secondNumber.IsPercentage
            ? CssNumericValue.Create(firstNumber.Number + secondNumber.Number, firstNumber.Unit)
            : Calculate(first, second, CssMathOperator.Add);
    }

    private static CssValue Calculate(CssValue first, CssValue second, CssMathOperator operation)
    {
        return CssMathBuilder.CreateArithmetic(CreateNode(first), CreateNode(second), operation) is { } result
            ? new CssMathValue(result, CssNumberRange.All, true)
            : first;
    }

    private static CssMathNode CreateNode(CssValue value)
    {
        return value switch
        {
            CssMathValue calculation => calculation.Node,
            CssNumericValue { IsPercentage: true } percentage => CssMathNumber.Create(percentage.Number, CssUnit.Percentage),
            CssNumericValue number => CssMathNumber.Create(number.Number, CssUnit.Pixel),
            _ => throw new ArgumentException("The value is not a length.", nameof(value)),
        };
    }
}
