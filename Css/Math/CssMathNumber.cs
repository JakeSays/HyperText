using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// A number in a calculation, which can have a unit. Units with a fixed size are converted to the
// canonical one.
internal sealed class CssMathNumber : CssMathNode
{
    public double Number { get; }

    public override CssUnit Unit { get; }

    // An integer and a number can be added, but the result is a number.
    public CssUnit CommonUnit => Unit is CssUnit.Integer
        ? CssUnit.Number
        : Unit;

    public override bool IsIndependent => CssUnits.IsIndependent(Unit);

    private CssMathNumber(double number, CssUnit unit, CssMathCategory category)
        : base(category)
    {
        Number = number;
        Unit = unit;
    }

    public static CssMathNumber Create(double number, CssUnit unit)
    {
        var category = CssUnits.GetCategory(unit);
        var canonicalUnit = category is CssMathCategory.Number
            ? CssUnit.Unknown
            : CssUnits.GetCanonicalUnit(unit);
        return canonicalUnit is CssUnit.Unknown
            ? new CssMathNumber(number, unit, category)
            : new CssMathNumber(number * CssUnits.GetCanonicalFactor(unit), canonicalUnit, category);
    }

    public override double? FindKnownNumber()
    {
        return Category is CssMathCategory.Length && CssUnits.IsRelative(Unit)
            ? null
            : Number;
    }

    public override CssMathNode Compute(CssValueContext context)
    {
        if (Category is not CssMathCategory.Length)
        {
            return this;
        }

        var size = context.GetLengthSize(Unit);
        return Unit is CssUnit.Pixel && size == 1
            ? this
            : Create(Number * size, CssUnit.Pixel);
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        const double FullPercentage = 100;
        return Unit is CssUnit.Percentage
            ? Number / FullPercentage * inputs.PercentageBase
            : Number;
    }

    public override void AppendTo(StringBuilder output)
    {
        CssNumericValue.AppendNumber(output, Number, Unit);
    }
}
