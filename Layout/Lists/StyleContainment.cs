using Std.Html.Css;
using Std.Html.Css.Values;

namespace Std.Html.Layout.Lists;

// The part of the property "contain" that keeps counters and quotes within an element.
internal static class StyleContainment
{
    public static bool Contains(CssValue contain)
    {
        switch (contain)
        {
            case CssKeywordValue keyword:
                return keyword.Keyword is CssValueKeyword.Style or CssValueKeyword.Strict or CssValueKeyword.Content;
            case CssListValue list:
                foreach (var item in list.Values)
                {
                    if (Contains(item))
                    {
                        return true;
                    }
                }

                return false;
            default:
                return false;
        }
    }
}
