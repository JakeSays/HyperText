using Std.Html.Css;
using Std.Html.Css.Values;

namespace Std.Html.Style.Cascade;

// Old properties that have the same effect as another one, but sometimes other words.
internal static class PropertyAliases
{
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

    // Translates the value of an old property.
    public static CssValue Convert(CssPropertyId property, CssValue value)
    {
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
