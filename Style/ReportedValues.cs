using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Animations;

namespace HyperText.Style;

// The values that browsers report to scripts for an element that is not displayed. For a few
// properties, they differ from the computed ones because old pages depend on them.
internal sealed class ReportedValues : CssShorthandSource
{
    private readonly ComputedStyle _style;

    // The font of text if the document does not define one. The style itself does not know its
    // name.
    private readonly string _defaultFontFamily;

    public override bool OmitsInitialValues => false;

    public ReportedValues(ComputedStyle style, string defaultFontFamily)
    {
        _style = style;
        _defaultFontFamily = defaultFontFamily;
    }

    // The result is null for a shorthand that cannot express the values of its parts, for example
    // "border" for different sides.
    public CssValue? FindShorthand(CssPropertyId shorthand)
    {
        return new CssShorthandBuilder(this).Build(shorthand);
    }

    public override CssValue GetValue(CssPropertyId property)
    {
        var usedProperty = StyleProperties.HasField(property)
            ? property
            : AnimationProperties.GetPhysicalProperty(property, _style.Direction);
        var value = _style.GetResolvedValue(usedProperty);
        switch (property)
        {
            case CssPropertyId.WebkitBorderImage:
                return FindShorthand(CssPropertyId.BorderImage) ?? value;
            case CssPropertyId.WebkitRubyPosition:
            case CssPropertyId.WebkitTextCombine:
            case CssPropertyId.WebkitTextOrientation:
            case CssPropertyId.AppRegion:
                return ReplaceKeyword(value);
            default:
                break;
        }

        switch (usedProperty)
        {
            case CssPropertyId.BorderTopWidth:
                return HideWidth(value, CssPropertyId.BorderTopStyle);
            case CssPropertyId.BorderRightWidth:
                return HideWidth(value, CssPropertyId.BorderRightStyle);
            case CssPropertyId.BorderBottomWidth:
                return HideWidth(value, CssPropertyId.BorderBottomStyle);
            case CssPropertyId.BorderLeftWidth:
                return HideWidth(value, CssPropertyId.BorderLeftStyle);
            case CssPropertyId.AnimationDuration:
                return ReplaceAutomaticDurations(value);
            case CssPropertyId.CaretColor when value is CssKeywordValue { Keyword: CssValueKeyword.Auto }:
                return _style.GetResolvedValue(CssPropertyId.Color);
            case CssPropertyId.FontFamily when value is CssKeywordValue { Keyword: CssValueKeyword.Initial }:
                return new CssFontFamilyValue(_defaultFontFamily);
            case CssPropertyId.LineHeight when value is CssNumericValue { Unit: CssUnit.Number or CssUnit.Integer } factor:
                return MultiplyWithFontSize(factor);
            default:
                return value;
        }
    }

    public override CssValue GetOriginalValue(CssPropertyId property)
    {
        return _style.GetValue(property);
    }

    public override CssValue GetInitialValue(CssPropertyId property)
    {
        return ComputedStyle.Initial.GetResolvedValue(property);
    }

    // A border only needs space if it has a style.
    private CssValue HideWidth(CssValue width, CssPropertyId style)
    {
        return _style.GetResolvedValue(style) is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Hidden }
            ? CssNumericValue.Create(0, CssUnit.Pixel)
            : width;
    }

    private CssNumericValue MultiplyWithFontSize(CssNumericValue factor)
    {
        var size = (CssNumericValue)_style.GetResolvedValue(CssPropertyId.FontSize);
        return CssNumericValue.Create(factor.Number * size.Number, CssUnit.Pixel);
    }

    // Only the first version of CSS animations did not have the word "auto". It means zero, unless
    // the animation has a timeline of its own.
    private CssValue ReplaceAutomaticDurations(CssValue value)
    {
        if (value is not CssListValue durations
            || _style.GetResolvedValue(CssPropertyId.AnimationTimeline) is not CssListValue { Values: [CssKeywordValue { Keyword: CssValueKeyword.Auto }] })
        {
            return value;
        }

        var results = ImmutableArray.CreateBuilder<CssValue>(durations.Values.Length);
        foreach (var duration in durations.Values)
        {
            var isAutomatic = duration is CssKeywordValue { Keyword: CssValueKeyword.Auto };
            var reportedDuration = isAutomatic
                ? CssNumericValue.Create(0, CssUnit.Second)
                : duration;
            results.Add(reportedDuration);
        }

        return new CssListValue(durations.Separator, results.MoveToImmutable());
    }

    // These old properties have other words for the values of the new ones.
    private static CssValue ReplaceKeyword(CssValue value)
    {
        var keyword = (value as CssKeywordValue)?.Keyword switch
        {
            CssValueKeyword.Over => CssValueKeyword.Before,
            CssValueKeyword.Under => CssValueKeyword.After,
            CssValueKeyword.Mixed => CssValueKeyword.VerticalRight,
            CssValueKeyword.All => CssValueKeyword.Horizontal,
            CssValueKeyword.Move => CssValueKeyword.Drag,
            _ => (CssValueKeyword?)null,
        };
        return keyword is { } oldKeyword
            ? CssKeywordValue.Create(oldKeyword)
            : value;
    }
}
