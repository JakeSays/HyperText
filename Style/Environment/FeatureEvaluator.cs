using System;
using HyperText.Css.Conditions;
using HyperText.Css.Math;
using HyperText.Css.Values;

namespace HyperText.Style.Environment;

// Compares a feature such as "width" with the values of a condition. The result is null if the
// feature is unknown.
internal abstract class FeatureEvaluator
{
    // Layouts use this fraction of a pixel, so smaller differences do not count.
    private const double Precision = 1 / 64.0;

    private readonly CssValueContext _context;

    // The context has the sizes of the units.
    protected FeatureEvaluator(CssValueContext context)
    {
        _context = context;
    }

    public bool? Evaluate(CssFeatureTest test)
    {
        var feature = test.Definition.Feature;
        if (test.LeftValue is not null)
        {
            var result = Compare(feature, test.LeftValue, Reverse(test.LeftOperator));
            if (result is not true)
            {
                return result;
            }
        }

        if (test.RightValue is null)
        {
            return test.LeftValue is not null
                ? true
                : IsPresent(feature);
        }

        var comparison = test.Prefix switch
        {
            CssFeaturePrefix.None => test.RightOperator,
            CssFeaturePrefix.Minimum => CssFeatureOperator.GreaterOrEqual,
            CssFeaturePrefix.Maximum => CssFeatureOperator.LessOrEqual,
            _ => throw new InvalidOperationException("The prefix is not defined."),
        };
        return Compare(feature, test.RightValue, comparison);
    }

    // The size of a length in CSS pixels, or the value of a number. The result is null for
    // everything else.
    public double? FindNumber(CssValue value)
    {
        return value.Compute(_context) switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.Limit(calculation.Node.Evaluate(new CssMathInputs(0))),
            _ => null,
        };
    }

    // A test that consists of the feature alone, such as "(color)".
    protected abstract bool? IsPresent(CssMediaFeature feature);

    protected abstract bool? Compare(CssMediaFeature feature, CssValue value, CssFeatureOperator comparison);

    protected bool CompareLength(double actual, CssValue value, CssFeatureOperator comparison)
    {
        return FindNumber(value) is { } expected && Compare(actual, expected, comparison, Precision);
    }

    protected bool CompareNumber(double actual, CssValue value, CssFeatureOperator comparison)
    {
        return FindNumber(value) is { } expected && Compare(actual, double.Truncate(expected), comparison, 0);
    }

    protected bool CompareRatio(double width, double height, CssValue value, CssFeatureOperator comparison)
    {
        if (value is CssRatioValue ratio)
        {
            return FindNumber(ratio.Width) is { } expectedWidth
                && FindNumber(ratio.Height) is { } expectedHeight
                && Compare(width * expectedHeight, height * expectedWidth, comparison, Precision);
        }

        // A single number is the width for a height of 1.
        return FindNumber(value) is { } number && Compare(width, height * number, comparison, Precision);
    }

    // No size is negative, so every size is larger than a negative number.
    protected static bool Compare(double actual, double expected, CssFeatureOperator comparison, double precision)
    {
        if (expected < 0)
        {
            return comparison is CssFeatureOperator.Greater or CssFeatureOperator.GreaterOrEqual;
        }

        return comparison switch
        {
            CssFeatureOperator.None or CssFeatureOperator.Equal => double.Abs(actual - expected) <= precision,
            CssFeatureOperator.Less => actual < expected,
            CssFeatureOperator.LessOrEqual => actual <= expected + precision,
            CssFeatureOperator.Greater => actual > expected,
            CssFeatureOperator.GreaterOrEqual => actual >= expected - precision,
            _ => throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "The operator is not defined."),
        };
    }

    // In "100px < width", the value is on the other side.
    private static CssFeatureOperator Reverse(CssFeatureOperator comparison)
    {
        return comparison switch
        {
            CssFeatureOperator.None => CssFeatureOperator.None,
            CssFeatureOperator.Equal => CssFeatureOperator.Equal,
            CssFeatureOperator.Less => CssFeatureOperator.Greater,
            CssFeatureOperator.LessOrEqual => CssFeatureOperator.GreaterOrEqual,
            CssFeatureOperator.Greater => CssFeatureOperator.Less,
            CssFeatureOperator.GreaterOrEqual => CssFeatureOperator.LessOrEqual,
            _ => throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "The operator is not defined."),
        };
    }
}
