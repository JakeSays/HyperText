using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Selectors;

namespace HyperText.Style.Anchors;

// Reads the properties that connect boxes with their anchors.
internal static class AnchorNames
{
    // Whether other boxes can relate to the element by a name.
    public static bool IsAnchor(ComputedStyle style)
    {
        return style.Rare.AnchorName is not CssKeywordValue;
    }

    public static bool HasName(ComputedStyle style, string name, ShadowRoot? tree)
    {
        return style.AnchorTrees.Names == tree && Contains(style.Rare.AnchorName, name);
    }

    // Whether the property "anchor-scope" makes a name invisible outside of the element.
    public static bool IsScope(ComputedStyle style, string name, ShadowRoot? tree)
    {
        var scope = style.Rare.AnchorScope;
        return style.AnchorTrees.Scope == tree && (scope is CssKeywordValue { Keyword: CssValueKeyword.All } || Contains(scope, name));
    }

    // Whether the place of an absolute box can depend on other boxes than its container.
    public static bool NeedsAnchors(ComputedStyle style, CssPseudoElement? part)
    {
        return style.UsesAnchors
            || style.Rare.PositionTryFallbacks is not CssKeywordValue
            || FindDefaultAnchor(style.Rare, part) is not DefaultAnchorKind.None
            || Contains(style.Rare.PositionVisibility, CssValueKeyword.NoOverflow)
            || Contains(style.Rare.PositionVisibility, CssValueKeyword.AnchorValid);
    }

    // How the default anchor of a box is found. Only parts such as "::before" have an anchor that
    // does not need a name.
    public static DefaultAnchorKind FindDefaultAnchor(RareStyleGroup style, CssPseudoElement? part)
    {
        switch (style.PositionAnchor)
        {
            case CssIdentifierValue:
                return DefaultAnchorKind.Named;
            case CssKeywordValue { Keyword: CssValueKeyword.Auto }:
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.None }:
                return DefaultAnchorKind.None;
            default:
                if (!PositionArea.IsArea(style.PositionArea))
                {
                    return DefaultAnchorKind.None;
                }

                break;
        }

        var isPart = part is CssPseudoElement.Before or CssPseudoElement.After || (part is { } control && ScrollControl.IsControl(control));
        return isPart
            ? DefaultAnchorKind.Element
            : DefaultAnchorKind.None;
    }

    // Whether the value is a word, or a list with this word.
    public static bool Contains(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue word && word.Keyword == keyword;
        }

        foreach (var item in list.Values)
        {
            if (Contains(item, keyword))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Contains(CssValue value, string name)
    {
        if (value is not CssListValue list)
        {
            return value is CssIdentifierValue identifier && identifier.Name == name;
        }

        foreach (var item in list.Values)
        {
            if (Contains(item, name))
            {
                return true;
            }
        }

        return false;
    }
}
