using System;
using Std.Html.Css;
using Std.Html.Css.Conditions;
using Std.Html.Css.Math;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;

namespace Std.Html.Style.Environment;

// Decides whether media queries apply. A condition with something unknown is neither true nor false, so its opposite does not
// apply either.
internal sealed class MediaEvaluator
{
    private const string AllMedia = "all";
    private const string Screen = "screen";
    private const string Print = "print";

    // The number of levels for each of the colors red, green and blue
    private const int BitsPerColor = 8;

    // Printers have at least 300 points per inch.
    private const double PrinterResolution = 300 / 96.0;

    // Layouts use this fraction of a pixel, so smaller differences do not count.
    private const double Precision = 1 / 64.0;

    private readonly MediaEnvironment _environment;
    private readonly MediaValueContext _context;

    public MediaEvaluator(StyleEnvironment environment)
    {
        _environment = environment.Media;
        _context = new MediaValueContext(environment);
    }

    // An empty list applies everywhere.
    public bool Matches(CssMediaQueryList queries)
    {
        if (queries.Queries.IsEmpty)
        {
            return true;
        }

        foreach (var query in queries.Queries)
        {
            if (Evaluate(query) is true)
            {
                return true;
            }
        }

        return false;
    }

    // Whether a condition without a media type applies, such as "(min-width: 600px)".
    public bool Matches(CssCondition condition)
    {
        return EvaluateOptional(condition) is true;
    }

    // Decides about a single test. The result is null for one that does not belong to a media query.
    public bool? EvaluateTest(CssCondition condition)
    {
        return condition is CssFeatureTest test
            ? Evaluate(test)
            : null;
    }

    private bool? Evaluate(CssMediaQuery query)
    {
        var currentType = _environment.IsPrint
            ? Print
            : Screen;
        var result = query.MediaType is AllMedia || query.MediaType == currentType
            ? EvaluateOptional(query.Condition)
            : false;
        return query.Kind is CssMediaQueryKind.Not
            ? !result
            : result;
    }

    private bool? EvaluateOptional(CssCondition? condition)
    {
        return condition is null
            ? true
            : ConditionEvaluator.Evaluate(condition, EvaluateTest);
    }

    private bool Evaluate(CssFeatureTest test)
    {
        var feature = test.Definition.Feature;
        if (test.LeftValue is not null && !Compare(feature, test.LeftValue, Reverse(test.LeftOperator)))
        {
            return false;
        }

        if (test.RightValue is null)
        {
            return test.LeftValue is not null || IsPresent(feature);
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

    // A test that consists of the feature alone, such as "(color)".
    private bool IsPresent(CssMediaFeature feature)
    {
        switch (feature)
        {
            case CssMediaFeature.Width:
                return _environment.Width > 0;
            case CssMediaFeature.Height:
                return _environment.Height > 0;
            case CssMediaFeature.PrefersReducedMotion:
                return _environment.HasReducedMotion;
            case CssMediaFeature.OverflowInline:
            case CssMediaFeature.Update:
                return !_environment.IsPrint;
            case CssMediaFeature.AnyHover:
            case CssMediaFeature.AnyPointer:
            case CssMediaFeature.AspectRatio:
            case CssMediaFeature.Color:
            case CssMediaFeature.ColorGamut:
            case CssMediaFeature.DeviceAspectRatio:
            case CssMediaFeature.DeviceHeight:
            case CssMediaFeature.DevicePixelRatio:
            case CssMediaFeature.DevicePosture:
            case CssMediaFeature.DeviceWidth:
            case CssMediaFeature.DisplayMode:
            case CssMediaFeature.DynamicRange:
            case CssMediaFeature.HorizontalViewportSegments:
            case CssMediaFeature.Hover:
            case CssMediaFeature.Orientation:
            case CssMediaFeature.OverflowBlock:
            case CssMediaFeature.Pointer:
            case CssMediaFeature.PrefersColorScheme:
            case CssMediaFeature.Resolution:
            case CssMediaFeature.VerticalViewportSegments:
                return true;
            default:
                // The value of all others is zero or "none", for example that of "monochrome" and "scripting".
                return false;
        }
    }

    private bool Compare(CssMediaFeature feature, CssValue value, CssFeatureOperator comparison)
    {
        switch (feature)
        {
            case CssMediaFeature.Width:
                return CompareLength(_environment.Width, value, comparison);
            case CssMediaFeature.Height:
                return CompareLength(_environment.Height, value, comparison);
            case CssMediaFeature.DeviceWidth:
                return CompareLength(_environment.DeviceWidth, value, comparison);
            case CssMediaFeature.DeviceHeight:
                return CompareLength(_environment.DeviceHeight, value, comparison);
            case CssMediaFeature.AspectRatio:
                return CompareRatio(_environment.Width, _environment.Height, value, comparison);
            case CssMediaFeature.DeviceAspectRatio:
                return CompareRatio(_environment.DeviceWidth, _environment.DeviceHeight, value, comparison);
            case CssMediaFeature.Resolution:
            case CssMediaFeature.DevicePixelRatio:
                return CompareResolution(value, comparison);
            case CssMediaFeature.Color:
                return CompareNumber(BitsPerColor, value, comparison);
            case CssMediaFeature.ColorIndex:
            case CssMediaFeature.Monochrome:
            case CssMediaFeature.Grid:
                return CompareNumber(0, value, comparison);
            case CssMediaFeature.HorizontalViewportSegments:
            case CssMediaFeature.VerticalViewportSegments:
                return CompareNumber(1, value, comparison);
            case CssMediaFeature.Transform3d:
                return CompareNumber(0, value, comparison);
            default:
                return value is CssKeywordValue { Keyword: var keyword } && keyword == FindKeyword(feature);
        }
    }

    // The current value of a feature that is a word. The result is null for a feature that never applies.
    private CssValueKeyword? FindKeyword(CssMediaFeature feature)
    {
        switch (feature)
        {
            case CssMediaFeature.Orientation:
                return _environment.Width > _environment.Height
                    ? CssValueKeyword.Landscape
                    : CssValueKeyword.Portrait;
            case CssMediaFeature.PrefersColorScheme:
                return _environment.IsDark
                    ? CssValueKeyword.Dark
                    : CssValueKeyword.Light;
            case CssMediaFeature.PrefersReducedMotion:
                return _environment.HasReducedMotion
                    ? CssValueKeyword.Reduce
                    : CssValueKeyword.NoPreference;
            case CssMediaFeature.PrefersContrast:
            case CssMediaFeature.PrefersReducedTransparency:
                return CssValueKeyword.NoPreference;
            case CssMediaFeature.Hover:
            case CssMediaFeature.AnyHover:
                return CssValueKeyword.Hover;
            case CssMediaFeature.Pointer:
            case CssMediaFeature.AnyPointer:
                return CssValueKeyword.Fine;
            case CssMediaFeature.ColorGamut:
                return CssValueKeyword.Srgb;
            case CssMediaFeature.DynamicRange:
                return CssValueKeyword.Standard;
            case CssMediaFeature.DisplayMode:
                return CssValueKeyword.Browser;
            case CssMediaFeature.DevicePosture:
                return CssValueKeyword.Continuous;
            case CssMediaFeature.Scripting:
            case CssMediaFeature.ForcedColors:
                return CssValueKeyword.None;
            case CssMediaFeature.Update:
                return _environment.IsPrint
                    ? CssValueKeyword.None
                    : CssValueKeyword.Fast;
            case CssMediaFeature.OverflowInline:
                return _environment.IsPrint
                    ? CssValueKeyword.None
                    : CssValueKeyword.Scroll;
            case CssMediaFeature.OverflowBlock:
                return _environment.IsPrint
                    ? CssValueKeyword.Paged
                    : CssValueKeyword.Scroll;
            default:
                return null;
        }
    }

    private bool CompareLength(double actual, CssValue value, CssFeatureOperator comparison)
    {
        return FindNumber(value) is { } expected && Compare(actual, expected, comparison, Precision);
    }

    private bool CompareNumber(double actual, CssValue value, CssFeatureOperator comparison)
    {
        return FindNumber(value) is { } expected && Compare(actual, double.Truncate(expected), comparison, 0);
    }

    private bool CompareRatio(double width, double height, CssValue value, CssFeatureOperator comparison)
    {
        if (value is CssRatioValue ratio)
        {
            return FindNumber(ratio.Width) is { } expectedWidth
                && FindNumber(ratio.Height) is { } expectedHeight
                && Compare(double.Truncate(width) * expectedHeight, double.Truncate(height) * expectedWidth, comparison, Precision);
        }

        // A single number is the width for a height of 1.
        return FindNumber(value) is { } number && Compare(double.Truncate(width), double.Truncate(height) * number, comparison, Precision);
    }

    private bool CompareResolution(CssValue value, CssFeatureOperator comparison)
    {
        const double Hundred = 100;
        const double Half = 0.5;
        if (FindNumber(value) is not { } expected)
        {
            return false;
        }

        var actual = _environment.IsPrint
            ? PrinterResolution
            : _environment.PixelRatio;

        // Points per centimeter are not exact, so only two digits count.
        return value is CssNumericValue { Unit: CssUnit.DotsPerCentimeter }
            ? Compare(double.Floor(Half + (Hundred * actual)) / Hundred, double.Floor(Half + (Hundred * expected)) / Hundred, comparison, 0)
            : Compare((float)actual, (float)expected, comparison, 0);
    }

    // The size of a length in CSS pixels, or the value of a number. The result is null for everything else.
    public double? FindNumber(CssValue value)
    {
        return value.Compute(_context) switch
        {
            CssNumericValue number => number.Number,
            CssMathValue calculation => calculation.Limit(calculation.Node.Evaluate(new CssMathInputs(0))),
            _ => null,
        };
    }

    // No device has a negative size, so every device is larger than a negative number.
    private static bool Compare(double actual, double expected, CssFeatureOperator comparison, double precision)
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
}
