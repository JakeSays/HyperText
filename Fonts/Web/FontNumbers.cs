using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Fonts.Web;

// Finds the numbers in the values of a font rule. They can be calculations, but do not depend on
// any element.
internal static class FontNumbers
{
    // The result is null if the value is not a number. Angles are in degrees, and percentages stay
    // as they are.
    public static float? Find(CssValue? value)
    {
        var number = value switch
        {
            CssNumericValue { Unit: CssUnit.Percentage } percentage => percentage.Number,
            CssNumericValue simple => simple.Number * CssUnits.GetCanonicalFactor(simple.Unit),
            CssMathValue calculation => calculation.FindKnownNumber(),
            _ => null,
        };
        return number is { } known && double.IsFinite(known)
            ? (float)known
            : null;
    }
}
