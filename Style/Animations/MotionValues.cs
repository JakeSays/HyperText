using System;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Animations;

// Reads the lists of properties such as "animation-duration". Shorter lists start again for the
// other animations.
internal static class MotionValues
{
    // The value for an animation, or null if the property has its initial value.
    public static CssValue? FindItem(CssValue value, int index)
    {
        return value is CssListValue list
            ? list.Values[index % list.Values.Length]
            : null;
    }

    // The number of seconds, or zero for a word such as "auto"
    public static double GetSeconds(CssValue value, int index)
    {
        return FindItem(value, index) switch
        {
            CssNumericValue time => ToFinite(time.Number * CssUnits.GetCanonicalFactor(time.Unit)),
            CssMathValue calculation => ToFinite(calculation.FindKnownNumber() ?? 0),
            _ => 0,
        };
    }

    public static CssValueKeyword GetKeyword(CssValue value, int index, CssValueKeyword usualKeyword)
    {
        return FindItem(value, index) is CssKeywordValue { Keyword: var keyword }
            ? keyword
            : usualKeyword;
    }

    // How often an animation runs. The number can be infinite.
    public static double GetCount(CssValue value, int index)
    {
        return FindItem(value, index) switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Infinite } => double.PositiveInfinity,
            CssNumericValue count => double.Max(count.Number, 0),
            CssMathValue calculation => double.Max(calculation.FindKnownNumber() ?? 1, 0),
            _ => 1,
        };
    }

    public static EasingFunction GetEasing(CssValue value, int index)
    {
        return FindItem(value, index) is { } easing
            ? EasingFunction.Create(easing)
            : EasingFunction.Ease;
    }

    // The animations or transitions of the style. The result is zero if the property has its
    // initial value.
    public static int GetCount(CssValue value)
    {
        return (value as CssListValue)?.Values.Length ?? 0;
    }

    private static double ToFinite(double number)
    {
        // About 30 million years, so that sums stay precise
        const double Maximum = 1e15;
        return double.IsNaN(number)
            ? 0
            : Math.Clamp(number, -Maximum, Maximum);
    }
}
