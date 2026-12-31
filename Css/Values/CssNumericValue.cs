using System.Globalization;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A number, a percentage or a dimension, such as "12px".
internal sealed class CssNumericValue : CssValue
{
    // Chromium shares the objects for small whole numbers. A side effect is that "1.0" counts as an
    // integer.
    private const int MaximumSharedNumber = 255;

    private static readonly CssNumericValue?[] SharedPixels = new CssNumericValue?[MaximumSharedNumber + 1];
    private static readonly CssNumericValue?[] SharedPercentages = new CssNumericValue?[MaximumSharedNumber + 1];
    private static readonly CssNumericValue?[] SharedIntegers = new CssNumericValue?[MaximumSharedNumber + 1];

    // The number can be infinite or not a number, but only as the result of a calculation.
    public double Number { get; }

    public CssUnit Unit { get; }

    public bool IsPercentage => Unit is CssUnit.Percentage;

    public override bool IsIndependent => CssUnits.IsIndependent(Unit);

    private CssNumericValue(double number, CssUnit unit)
    {
        Number = number;
        Unit = unit;
    }

    public static CssNumericValue Create(double number, CssUnit unit)
    {
        if (number is not (>= 0 and <= MaximumSharedNumber) || number != (int)number || double.IsNegative(number))
        {
            return new CssNumericValue(number, unit);
        }

        return unit switch
        {
            CssUnit.Pixel => Share(SharedPixels, (int)number, unit),
            CssUnit.Percentage => Share(SharedPercentages, (int)number, unit),
            CssUnit.Number or CssUnit.Integer => Share(SharedIntegers, (int)number, CssUnit.Integer),
            _ => new CssNumericValue(number, unit),
        };
    }

    public override CssValue Compute(CssValueContext context)
    {
        if (CssUnits.IsLength(Unit))
        {
            var size = context.GetLengthSize(Unit);
            return Unit is CssUnit.Pixel && size == 1
                ? this
                : Create(Number * size, CssUnit.Pixel);
        }

        var canonicalUnit = CssUnits.GetCanonicalUnit(Unit);
        return canonicalUnit is CssUnit.Unknown or CssUnit.Number || canonicalUnit == Unit
            ? this
            : Create(Number * CssUnits.GetCanonicalFactor(Unit), canonicalUnit);
    }

    public override void AppendTo(StringBuilder output)
    {
        AppendNumber(output, Number, Unit);
    }

    // Appends a number with its unit. Only a calculation can contain the text for infinity.
    public static void AppendNumber(StringBuilder output, double number, CssUnit unit)
    {
        var unitText = CssUnits.GetText(unit);
        if (!double.IsFinite(number))
        {
            AppendUnusualNumber(output, number, unitText);
        }
        else if (unit is CssUnit.Integer)
        {
            output.Append(CultureInfo.InvariantCulture, $"{(int)double.Clamp(number, int.MinValue, int.MaxValue)}");
        }
        else
        {
            CssNumberFormat.AppendGeneral(output, number, CssNumberFormat.UsualDigitCount);
            output.Append(unitText);
        }
    }

    private static void AppendUnusualNumber(StringBuilder output, double number, string unitText)
    {
        if (double.IsNaN(number))
        {
            output.Append("NaN");
        }
        else
        {
            var text = number > 0
                ? "infinity"
                : "-infinity";
            output.Append(text);
        }

        if (unitText.Length > 0)
        {
            output.Append(" * 1").Append(unitText);
        }
    }

    // Two threads can create the same value at the same time. Then one of them is not shared, which
    // does not matter.
    private static CssNumericValue Share(CssNumericValue?[] values, int number, CssUnit unit)
    {
        return values[number] ??= new CssNumericValue(number, unit);
    }
}
