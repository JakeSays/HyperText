using System;
using HyperText.Css;
using HyperText.Css.Math;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// A computed size. A percentage stays as it is, because only the layout knows what it relates to.
internal readonly struct StyleLength : IEquatable<StyleLength>
{
    private const float FullPercentage = 100;

    // The layout counts 64 parts of a pixel with 32 bits, so larger sizes are not possible.
    private const double MaximumPixels = (int.MaxValue / 64) - 2;

    public static readonly StyleLength Auto = new(CssValueKeyword.Auto);
    public static readonly StyleLength Zero = CreatePixels(0);

    // The calculation, which also defines the limits of the result. For a sum, the other two
    // numbers are a shortcut.
    private readonly CssMathValue? _calculation;

    public StyleLengthKind Kind { get; }

    // The word, if this is one.
    public CssValueKeyword Keyword { get; }

    // The pixels, or the number that lacks a unit.
    public float Number { get; }

    public float Percentage { get; }

    public bool IsAuto => Kind is StyleLengthKind.Keyword && Keyword is CssValueKeyword.Auto;

    public bool IsNone => Kind is StyleLengthKind.Keyword && Keyword is CssValueKeyword.None;

    public bool IsNormal => Kind is StyleLengthKind.Keyword && Keyword is CssValueKeyword.Normal;

    public bool IsKeyword => Kind is StyleLengthKind.Keyword;

    // Whether the result depends on the size that the percentage relates to.
    public bool HasPercentage => Kind is StyleLengthKind.Percentage or StyleLengthKind.Sum
        || (Kind is StyleLengthKind.Calculation && ContainsPercentage(_calculation!.Node));

    public CssMathValue? Calculation => _calculation;

    public StyleLength(CssValueKeyword keyword)
        : this(StyleLengthKind.Keyword, keyword, 0, 0, null)
    {
    }

    private StyleLength(StyleLengthKind kind, CssValueKeyword keyword, float number, float percentage, CssMathValue? calculation)
    {
        Kind = kind;
        Keyword = keyword;
        Number = number;
        Percentage = percentage;
        _calculation = calculation;
    }

    // Creates the size from a computed value of a property that can contain more than one size.
    public static StyleLength Create(CssValue value)
    {
        return value switch
        {
            CssKeywordValue keyword => new StyleLength(keyword.Keyword),
            CssNumericValue { IsPercentage: true } percentage => CreatePercentage(percentage.Number),
            CssNumericValue pixels => CreatePixels(pixels.Number),
            CssMathValue calculation => CreateCalculation(calculation),
            _ => throw new ArgumentException($"The value '{value}' is not a length.", nameof(value)),
        };
    }

    public static StyleLength CreatePixels(double pixels)
    {
        return new StyleLength(StyleLengthKind.Pixels, default, (float)double.Clamp(pixels, -MaximumPixels, MaximumPixels), 0, null);
    }

    public static StyleLength CreatePercentage(double percentage)
    {
        return new StyleLength(StyleLengthKind.Percentage, default, 0, (float)double.Clamp(percentage, float.MinValue, float.MaxValue), null);
    }

    public static StyleLength CreateNumber(float number)
    {
        return new StyleLength(StyleLengthKind.Number, default, number, 0, null);
    }

    public static StyleLength CreateCalculation(CssMathValue calculation)
    {
        if (CssMathSum.Create(calculation.Node) is not { } sum)
        {
            return new StyleLength(StyleLengthKind.Calculation, default, 0, 0, calculation);
        }

        return sum.Pixels != 0
            ? new StyleLength(StyleLengthKind.Sum, default, (float)sum.Pixels, (float)sum.Percentage, calculation)
            : CreatePercentage(calculation.Limit(sum.Percentage));
    }

    // The size in pixels. The argument is the size that a percentage of 100 stands for.
    public float Resolve(float percentageBase)
    {
        switch (Kind)
        {
            case StyleLengthKind.Pixels:
            case StyleLengthKind.Number:
                return Number;
            case StyleLengthKind.Percentage:
                return Percentage / FullPercentage * percentageBase;
            case StyleLengthKind.Sum:
                return (float)_calculation!.Limit(Number + (Percentage / FullPercentage * percentageBase));
            case StyleLengthKind.Calculation:
                return (float)_calculation!.Limit(_calculation.Node.Evaluate(new CssMathInputs(percentageBase)));
            case StyleLengthKind.Keyword:
                return 0;
            default:
                throw new InvalidOperationException("The kind is not defined.");
        }
    }

    public bool Equals(StyleLength other)
    {
        return Kind == other.Kind
            && Keyword == other.Keyword
            && Number == other.Number
            && Percentage == other.Percentage
            && AreEqual(_calculation, other._calculation);
    }

    public override bool Equals(object? obj)
    {
        return obj is StyleLength other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Keyword, Number, Percentage);
    }

    public override string ToString()
    {
        return StyleValueWriter.WriteLength(this).ToString();
    }

    public static bool operator ==(StyleLength left, StyleLength right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StyleLength left, StyleLength right)
    {
        return !left.Equals(right);
    }

    // Each element has its own object, even if the calculation is the same.
    private static bool AreEqual(CssMathValue? first, CssMathValue? second)
    {
        return first is null || second is null
            ? first == second
            : CssValue.AreEqual(first, second);
    }

    // In "calc-size()", only the first argument matters. It is often a word such as "auto".
    private static bool ContainsPercentage(CssMathNode node)
    {
        return node switch
        {
            CssMathOperation { Operator: CssMathOperator.CalculatedSize } operation => ContainsPercentage(operation.Operands[0]),
            CssMathKeyword => false,
            _ => node.InvolvesLayout,
        };
    }
}
