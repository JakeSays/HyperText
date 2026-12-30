using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Cascade;

// Old properties that have the same effect as another one, but sometimes other words.
internal static class PropertyAliases
{
    // The properties that contain the parts of "-webkit-border-image"
    public static readonly ImmutableArray<CssPropertyId> OldBorderImageTargets = CssProperties.GetLonghands(CssPropertyId.BorderImage);

    public static readonly ImmutableArray<CssPropertyId> BorderWidths = CssProperties.GetLonghands(CssPropertyId.BorderWidth);

    // The result is the property itself if it is not one of the old ones.
    public static CssPropertyId GetTarget(CssPropertyId property)
    {
        return property switch
        {
            CssPropertyId.WebkitBoxDecorationBreak => CssPropertyId.BoxDecorationBreak,
            CssPropertyId.WebkitLineBreak => CssPropertyId.LineBreak,
            CssPropertyId.WebkitRubyPosition => CssPropertyId.RubyPosition,
            CssPropertyId.WebkitTextCombine => CssPropertyId.TextCombineUpright,
            CssPropertyId.WebkitTextOrientation => CssPropertyId.TextOrientation,
            CssPropertyId.WebkitWritingMode => CssPropertyId.WritingMode,
            CssPropertyId.AppRegion => CssPropertyId.WindowDrag,
            _ => property,
        };
    }

    // Whether the declaration of the first property has an effect on the other one.
    public static bool HasTarget(CssPropertyId property, CssPropertyId target)
    {
        return property is CssPropertyId.WebkitBorderImage
            ? OldBorderImageTargets.Contains(target)
            : GetTarget(property) == target;
    }

    // The width of an old border image is also that of the border.
    public static CssValue? FindOldBorderWidth(CssPropertyId target, CssValue value)
    {
        var width = (value as CssBorderImageValue)?.Width;
        var side = target switch
        {
            CssPropertyId.BorderTopWidth => width?.Top,
            CssPropertyId.BorderRightWidth => width?.Right,
            CssPropertyId.BorderBottomWidth => width?.Bottom,
            CssPropertyId.BorderLeftWidth => width?.Left,
            _ => null,
        };
        return side is CssNumericValue { Unit: var unit } && CssUnits.IsLength(unit)
            ? side
            : null;
    }

    // Translates the value of an old property.
    public static CssValue Convert(CssPropertyId property, CssPropertyId target, CssValue value)
    {
        if (value is CssBorderImageValue image && property is CssPropertyId.WebkitBorderImage)
        {
            return FindPart(target, image) ?? CssKeywordValue.Create(CssValueKeyword.Initial);
        }

        if (GetTarget(property) == property || value is not CssKeywordValue { Keyword: var keyword })
        {
            return value;
        }

        var converted = property switch
        {
            CssPropertyId.WebkitRubyPosition => ConvertRubyPosition(keyword),
            CssPropertyId.WebkitTextCombine when keyword is CssValueKeyword.Horizontal => CssValueKeyword.All,
            CssPropertyId.WebkitTextOrientation => ConvertTextOrientation(keyword),
            CssPropertyId.AppRegion => ConvertRegion(keyword),
            _ => keyword,
        };
        return CssKeywordValue.Create(converted);
    }

    private static CssValue? FindPart(CssPropertyId target, CssBorderImageValue image)
    {
        return target switch
        {
            CssPropertyId.BorderImageSource => image.Source,
            CssPropertyId.BorderImageSlice => image.Slice,
            CssPropertyId.BorderImageWidth => image.Width,
            CssPropertyId.BorderImageOutset => image.Outset,
            CssPropertyId.BorderImageRepeat => image.Repeat,
            _ => FindOldBorderWidth(target, image),
        };
    }

    private static CssValueKeyword ConvertRubyPosition(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Before => CssValueKeyword.Over,
            CssValueKeyword.After => CssValueKeyword.Under,
            _ => keyword,
        };
    }

    private static CssValueKeyword ConvertTextOrientation(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.VerticalRight => CssValueKeyword.Mixed,
            CssValueKeyword.SidewaysRight => CssValueKeyword.Sideways,
            _ => keyword,
        };
    }

    private static CssValueKeyword ConvertRegion(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Drag => CssValueKeyword.Move,
            CssValueKeyword.NoDrag => CssValueKeyword.None,
            _ => keyword,
        };
    }
}
