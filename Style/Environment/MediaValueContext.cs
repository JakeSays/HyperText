using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Environment;

// The values in media queries. They do not belong to an element, so units such as "em" relate to the settings of the user.
internal sealed class MediaValueContext : CssValueContext
{
    private const float HalfSize = 0.5f;
    private const float NormalLineHeight = 1.15f;
    private const float PercentagesPerSize = 100;

    private readonly StyleEnvironment _environment;

    public override bool IsDark => _environment.Media.IsDark;

    // The functions "sibling-index()" and "sibling-count()" are not possible in a query.
    public override int SiblingIndex => 0;

    public override int SiblingCount => 0;

    public MediaValueContext(StyleEnvironment environment)
    {
        _environment = environment;
    }

    public override CssColor GetSystemColor(CssValueKeyword keyword)
    {
        return _environment.Colors.GetColor(keyword, IsDark);
    }

    public override double GetRandomNumber(CssRandomKey key)
    {
        return 0;
    }

    public override string? FindAddress(CssUrlValue url)
    {
        return null;
    }

    public override double GetLengthSize(CssUnit unit)
    {
        var width = _environment.Media.Width / PercentagesPerSize;
        var height = _environment.Media.Height / PercentagesPerSize;
        switch (unit)
        {
            case CssUnit.Em:
            case CssUnit.QuirkyEm:
            case CssUnit.Rem:
            case CssUnit.Cap:
            case CssUnit.Rcap:
            case CssUnit.Ic:
            case CssUnit.Ric:
                return _environment.FontSize;
            case CssUnit.Ex:
            case CssUnit.Rex:
            case CssUnit.Ch:
            case CssUnit.Rch:
                return _environment.FontSize * HalfSize;
            case CssUnit.Lh:
            case CssUnit.Rlh:
                return _environment.FontSize * NormalLineHeight;
            case CssUnit.ViewportWidth:
            case CssUnit.ViewportInline:
            case CssUnit.SmallViewportWidth:
            case CssUnit.SmallViewportInline:
            case CssUnit.LargeViewportWidth:
            case CssUnit.LargeViewportInline:
            case CssUnit.DynamicViewportWidth:
            case CssUnit.DynamicViewportInline:
            case CssUnit.ContainerWidth:
            case CssUnit.ContainerInline:
                return width;
            case CssUnit.ViewportHeight:
            case CssUnit.ViewportBlock:
            case CssUnit.SmallViewportHeight:
            case CssUnit.SmallViewportBlock:
            case CssUnit.LargeViewportHeight:
            case CssUnit.LargeViewportBlock:
            case CssUnit.DynamicViewportHeight:
            case CssUnit.DynamicViewportBlock:
            case CssUnit.ContainerHeight:
            case CssUnit.ContainerBlock:
                return height;
            case CssUnit.ViewportMinimum:
            case CssUnit.SmallViewportMinimum:
            case CssUnit.LargeViewportMinimum:
            case CssUnit.DynamicViewportMinimum:
            case CssUnit.ContainerMinimum:
                return float.Min(width, height);
            case CssUnit.ViewportMaximum:
            case CssUnit.SmallViewportMaximum:
            case CssUnit.LargeViewportMaximum:
            case CssUnit.DynamicViewportMaximum:
            case CssUnit.ContainerMaximum:
                return float.Max(width, height);
            default:
                return CssUnits.GetCanonicalFactor(unit);
        }
    }
}
