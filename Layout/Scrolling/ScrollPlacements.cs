using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Scrolling;

// Where an element should be after a movement that makes it visible
internal static class ScrollPlacements
{
    // The target of a link starts at the edge in the direction of the blocks.
    public static ScrollPlacement FindForLink(ComputedStyle target, bool isHorizontal)
    {
        if (target.Direction.IsHorizontal == isHorizontal)
        {
            return ScrollPlacement.Nearest;
        }

        return target.Direction.IsReversed(isHorizontal)
            ? ScrollPlacement.End
            : ScrollPlacement.Start;
    }

    // For a scroll mark, the property "scroll-snap-align" of the target decides, and the target
    // starts at both edges if the property is missing.
    public static ScrollPlacement FindForMark(ComputedStyle target, bool isHorizontal)
    {
        var align = target.Scroll.ScrollSnapAlign as CssPairValue;
        var value = target.Direction.IsHorizontal == isHorizontal
            ? align?.Second
            : align?.First;
        var isReversed = target.Direction.IsReversed(isHorizontal);
        var keyword = (value as CssKeywordValue)?.Keyword ?? CssValueKeyword.None;
        return keyword switch
        {
            CssValueKeyword.Center => ScrollPlacement.Center,
            CssValueKeyword.Start or CssValueKeyword.None when isReversed => ScrollPlacement.End,
            CssValueKeyword.Start or CssValueKeyword.None => ScrollPlacement.Start,
            CssValueKeyword.End when isReversed => ScrollPlacement.Start,
            CssValueKeyword.End => ScrollPlacement.End,
            _ => throw new InvalidOperationException($"The alignment {keyword} is not defined."),
        };
    }

    // Whether the second word of the property "scroll-snap-align" defines a place. As in Chrome,
    // only this decides whether a box stops at one of its scroll marks.
    public static bool HasInlineAlignment(ComputedStyle style)
    {
        return style.Scroll.ScrollSnapAlign is CssPairValue { Second: CssKeywordValue { Keyword: not CssValueKeyword.None } };
    }

    // The property "scroll-margin", which also has to be visible around the element.
    public static PhysicalStrut FindMargins(ComputedStyle target)
    {
        return new PhysicalStrut(
            LayoutUnit.FromPixels(target.Scroll.ScrollMarginTop),
            LayoutUnit.FromPixels(target.Scroll.ScrollMarginRight),
            LayoutUnit.FromPixels(target.Scroll.ScrollMarginBottom),
            LayoutUnit.FromPixels(target.Scroll.ScrollMarginLeft));
    }
}
