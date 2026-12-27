using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Style;

namespace Std.Html.Painting.Layers;

// Decides which boxes are drawn separately from the usual order, as the standard "CSS Positioned Layout" describes it.
internal static class StackingRules
{
    // Whether the box is drawn after its neighbors, or below them if its index is negative.
    public static bool IsLayer(LayoutNode node)
    {
        var isPositioned = node.Style.Box.Position is not CssValueKeyword.Static && !node.IsAnonymous && node is not LayoutText;
        return isPositioned || IsStackingContext(node);
    }

    // Whether everything in the box stays together, so that nothing from outside can come between.
    public static bool IsStackingContext(LayoutNode node)
    {
        if (node.IsAnonymous || node is LayoutText)
        {
            return false;
        }

        var style = node.Style;
        var hasIndex = !style.Box.ZIndex.IsAuto && (style.Box.Position is not CssValueKeyword.Static || node is LayoutBox { IsFlexOrGridItem: true });
        return hasIndex
            || style.Box.Position is CssValueKeyword.Fixed or CssValueKeyword.Sticky
            || style.Effect.Opacity < 1
            || style.Effect.MixBlendMode is not CssValueKeyword.Normal
            || style.Effect.Isolation is CssValueKeyword.Isolate
            || HasValue(style.Effect.ClipPath)
            || HasValue(style.Effect.MaskImage)
            || HasValue(style.Effect.Filter)
            || (node is LayoutBox && HasTransform(style));
    }

    // Whether the box is a unit in its line, or an item of a flexbox or grid. Nothing of it is drawn before the rest.
    public static bool IsAtomic(BoxFragment box)
    {
        return box.Node is LayoutBox { IsFlexOrGridItem: true } or LayoutListMarker || (box.Node.IsInlineLevel && !box.IsInlineBox);
    }

    public static bool HasTransform(ComputedStyle style)
    {
        var effect = style.Effect;
        return HasValue(effect.Transform) || HasValue(effect.Translate) || HasValue(effect.Rotate) || HasValue(effect.Scale) || HasValue(effect.Perspective);
    }

    // Boxes without an index are at the height of zero.
    public static int GetIndex(LayoutNode node)
    {
        var isIndexUsed = node.Style.Box.Position is not CssValueKeyword.Static || node is LayoutBox { IsFlexOrGridItem: true };
        return isIndexUsed && !node.Style.Box.ZIndex.IsAuto
            ? (int)node.Style.Box.ZIndex.Number
            : 0;
    }

    // A list of images is empty if all of them are "none". The style engine does not compute some of the properties yet, and
    // they keep the word "initial".
    private static bool HasValue(CssValue value)
    {
        if (value is not CssListValue list)
        {
            return value is not CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial };
        }

        foreach (var item in list.Values)
        {
            if (HasValue(item))
            {
                return true;
            }
        }

        return false;
    }
}
