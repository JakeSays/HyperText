using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style;

// The meaning of the property "scroll-marker-group"
internal static class ScrollMarkGroup
{
    // Whether the marks for the content of an element have a box beside the element.
    public static bool Exists(ComputedStyle style)
    {
        return FindPosition(style) is CssValueKeyword.Before or CssValueKeyword.After;
    }

    public static bool IsBefore(ComputedStyle style)
    {
        return FindPosition(style) is CssValueKeyword.Before;
    }

    // Whether the marks work like the tabs of a dialog. Otherwise, they are links.
    public static bool HasTabs(ComputedStyle style)
    {
        return style.Scroll.ScrollMarkerGroup is CssPairValue { Second: CssKeywordValue { Keyword: CssValueKeyword.Tabs } };
    }

    private static CssValueKeyword FindPosition(ComputedStyle style)
    {
        var value = style.Scroll.ScrollMarkerGroup;
        var position = value is CssPairValue pair
            ? pair.First
            : value;
        return (position as CssKeywordValue)?.Keyword ?? CssValueKeyword.None;
    }
}
