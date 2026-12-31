using System;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Environment;

// Decides whether media queries apply. A condition with something unknown is neither true nor
// false, so its opposite does not apply either.
internal sealed class MediaEvaluator : FeatureEvaluator
{
    private const string AllMedia = "all";
    private const string Screen = "screen";
    private const string Print = "print";

    // The number of levels for each of the colors red, green and blue
    private const int BitsPerColor = 8;

    // Printers have at least 300 points per inch.
    private const double PrinterResolution = 300 / 96.0;

    private readonly MediaEnvironment _environment;

    public MediaEvaluator(StyleEnvironment environment)
        : base(new MediaValueContext(environment))
    {
        _environment = environment.Media;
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

    // Whether a condition that does not contain a media type applies, such as "(min-width: 600px)".
    public bool Matches(CssCondition condition)
    {
        return EvaluateOptional(condition) is true;
    }

    // Decides about a single test. The result is null for one that does not belong to a media
    // query.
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

    protected override bool? IsPresent(CssMediaFeature feature)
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
            case CssMediaFeature.BlockSize:
            case CssMediaFeature.ColorIndex:
            case CssMediaFeature.Fallback:
            case CssMediaFeature.ForcedColors:
            case CssMediaFeature.Grid:
            case CssMediaFeature.InlineSize:
            case CssMediaFeature.Monochrome:
            case CssMediaFeature.PrefersContrast:
            case CssMediaFeature.PrefersReducedTransparency:
            case CssMediaFeature.Scan:
            case CssMediaFeature.Scripting:
            case CssMediaFeature.Scrollable:
            case CssMediaFeature.Scrolled:
            case CssMediaFeature.Snapped:
            case CssMediaFeature.Stuck:
            case CssMediaFeature.Transform3d:
                // Their value is zero or "none", or only containers have one.
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not defined.");
        }
    }

    protected override bool? Compare(CssMediaFeature feature, CssValue value, CssFeatureOperator comparison)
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
                return CompareRatio(double.Truncate(_environment.Width), double.Truncate(_environment.Height), value, comparison);
            case CssMediaFeature.DeviceAspectRatio:
                return CompareRatio(double.Truncate(_environment.DeviceWidth), double.Truncate(_environment.DeviceHeight), value, comparison);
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
            case CssMediaFeature.AnyHover:
            case CssMediaFeature.AnyPointer:
            case CssMediaFeature.BlockSize:
            case CssMediaFeature.ColorGamut:
            case CssMediaFeature.DevicePosture:
            case CssMediaFeature.DisplayMode:
            case CssMediaFeature.DynamicRange:
            case CssMediaFeature.Fallback:
            case CssMediaFeature.ForcedColors:
            case CssMediaFeature.Hover:
            case CssMediaFeature.InlineSize:
            case CssMediaFeature.Orientation:
            case CssMediaFeature.OverflowBlock:
            case CssMediaFeature.OverflowInline:
            case CssMediaFeature.Pointer:
            case CssMediaFeature.PrefersColorScheme:
            case CssMediaFeature.PrefersContrast:
            case CssMediaFeature.PrefersReducedMotion:
            case CssMediaFeature.PrefersReducedTransparency:
            case CssMediaFeature.Scan:
            case CssMediaFeature.Scripting:
            case CssMediaFeature.Scrollable:
            case CssMediaFeature.Scrolled:
            case CssMediaFeature.Snapped:
            case CssMediaFeature.Stuck:
            case CssMediaFeature.Update:
                return value is CssKeywordValue { Keyword: var keyword } && keyword == FindKeyword(feature);
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not defined.");
        }
    }

    // The current value of a feature that is a word. The result is null for a feature that never
    // applies.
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
            case CssMediaFeature.AspectRatio:
            case CssMediaFeature.BlockSize:
            case CssMediaFeature.Color:
            case CssMediaFeature.ColorIndex:
            case CssMediaFeature.DeviceAspectRatio:
            case CssMediaFeature.DeviceHeight:
            case CssMediaFeature.DevicePixelRatio:
            case CssMediaFeature.DeviceWidth:
            case CssMediaFeature.Fallback:
            case CssMediaFeature.Grid:
            case CssMediaFeature.Height:
            case CssMediaFeature.HorizontalViewportSegments:
            case CssMediaFeature.InlineSize:
            case CssMediaFeature.Monochrome:
            case CssMediaFeature.Resolution:
            case CssMediaFeature.Scan:
            case CssMediaFeature.Scrollable:
            case CssMediaFeature.Scrolled:
            case CssMediaFeature.Snapped:
            case CssMediaFeature.Stuck:
            case CssMediaFeature.Transform3d:
            case CssMediaFeature.VerticalViewportSegments:
            case CssMediaFeature.Width:
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not defined.");
        }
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
}
