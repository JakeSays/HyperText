using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Layers;

// Decides which boxes are drawn separately from the usual order, as the standard "CSS Positioned
// Layout" describes it.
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
        if (node is LayoutInline && !CanBeStackingContext(style))
        {
            return false;
        }

        var allowsIndex = style.Box.Position is not CssValueKeyword.Static || node is LayoutBox { IsFlexOrGridItem: true };
        return (allowsIndex && !style.Box.ZIndex.IsAuto)
            || style.Box.Position is CssValueKeyword.Fixed or CssValueKeyword.Sticky
            || style.Effect.Isolation is CssValueKeyword.Isolate
            || style.Effect.TransformStyle is CssValueKeyword.Preserve3d
            || node is LayoutBox { IsIsolated: true } or LayoutBox { IsDocumentElement: true }
            || HasEffect(node)
            || WillChange.CreatesStackingContext(style, allowsIndex);
    }

    // As in Chromium, most properties in "will-change" are not enough for an inline element,
    // because transforms do not have an effect on it.
    private static bool CanBeStackingContext(ComputedStyle inlineStyle)
    {
        return inlineStyle.Box.Position is not CssValueKeyword.Static
            || (!ReferenceEquals(inlineStyle.Effect, ComputedStyle.Initial.Effect)
                && (HasGroupEffect(inlineStyle)
                    || WillChange.CreatesGroup(inlineStyle)
                    || inlineStyle.Effect.Isolation is CssValueKeyword.Isolate
                    || HasValue(inlineStyle.Effect.BackdropFilter)));
    }

    // Whether something happens to the whole picture of the box after its content is drawn.
    public static bool HasEffect(LayoutNode node)
    {
        var style = node.Style;
        if (ReferenceEquals(style.Effect, ComputedStyle.Initial.Effect) && ReferenceEquals(style.Rare, ComputedStyle.Initial.Rare))
        {
            // Most boxes share these two objects, and this method runs several times for every box.
            return false;
        }

        return HasPictureEffect(node) || (node is LayoutBox && (HasTransform(style) || HasPerspective(style) || HasHiddenBack(style)));
    }

    // The same, but transformations do not count
    public static bool HasPictureEffect(LayoutNode node)
    {
        var style = node.Style;
        return HasGroupEffect(style)
            || HasBackdrop(style)
            || (node is LayoutBox && HasValue(style.Rare.WebkitBoxReflect));
    }

    // Whether the box changes what is behind it.
    public static bool HasBackdrop(ComputedStyle style)
    {
        return HasValue(style.Effect.BackdropFilter);
    }

    // Whether something can be visible even if the element does not have any content. A filter can
    // create an image itself.
    public static bool IsVisibleIfEmpty(ComputedStyle style)
    {
        return HasBackdrop(style) || HasValue(style.Effect.Filter);
    }

    // Whether the box changes the colors or the visible part of this picture.
    public static bool HasGroupEffect(ComputedStyle style)
    {
        return style.Effect.Opacity < 1
            || style.Effect.MixBlendMode is not CssValueKeyword.Normal
            || HasValue(style.Effect.ClipPath)
            || HasValue(style.Effect.MaskImage)
            || HasValue(style.Effect.WebkitMaskBoxImageSource)
            || HasValue(style.Effect.Filter);
    }

    public static bool HasClipPath(ComputedStyle style)
    {
        return HasValue(style.Effect.ClipPath);
    }

    // Whether the box is a unit in its line, or an item of a flexbox or grid. Nothing of it is
    // drawn before the rest.
    public static bool IsAtomic(BoxFragment box)
    {
        return box.Node is LayoutBox { IsFlexOrGridItem: true } or LayoutListMarker || (box.Node.IsInlineLevel && !box.IsInlineBox);
    }

    public static bool HasTransform(ComputedStyle style)
    {
        var effect = style.Effect;
        return HasValue(effect.Transform) || HasValue(effect.Translate) || HasValue(effect.Rotate) || HasValue(effect.Scale) || HasMotion(style);
    }

    // Whether the box is somewhere on a path.
    public static bool HasMotion(ComputedStyle style)
    {
        return HasValue(style.Rare.OffsetPath);
    }

    // Whether the user sees the transformed children of the box from a certain distance.
    public static bool HasPerspective(ComputedStyle style)
    {
        return HasValue(style.Effect.Perspective);
    }

    // Whether the box disappears if it turns its back to the user.
    public static bool HasHiddenBack(ComputedStyle style)
    {
        return style.Effect.BackfaceVisibility is CssValueKeyword.Hidden;
    }

    // Whether the children of the box are in the same space as the box itself. Everything that
    // needs a finished picture of the box prevents this.
    public static bool SharesSpace(ComputedStyle style)
    {
        var effect = style.Effect;
        return effect.TransformStyle is CssValueKeyword.Preserve3d
            && effect.Opacity >= 1
            && effect.MixBlendMode is CssValueKeyword.Normal
            && effect.Isolation is not CssValueKeyword.Isolate
            && !HasValue(effect.Filter)
            && !HasValue(effect.BackdropFilter)
            && !HasValue(effect.ClipPath)
            && !HasValue(effect.MaskImage)
            && !HasValue(effect.WebkitMaskBoxImageSource)
            && !HasValue(style.Rare.WebkitBoxReflect)
            && !style.HasClippedOverflow
            && !(style.IsAbsolute && style.Effect.Clip is not CssKeywordValue);
    }

    // An automatic index counts as zero.
    public static int GetIndex(LayoutNode node)
    {
        var isIndexUsed = node.Style.Box.Position is not CssValueKeyword.Static || node is LayoutBox { IsFlexOrGridItem: true };
        return isIndexUsed && !node.Style.Box.ZIndex.IsAuto
            ? (int)node.Style.Box.ZIndex.Number
            : 0;
    }

    // A list of images is empty if all of them are "none". The style engine does not compute some
    // of the properties yet, and they keep the word "initial".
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
