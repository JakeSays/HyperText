// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Layout.Scrolling;

// Which scroll bars a box has, and how much room they need
internal static class ScrollbarRules
{
    // The sizes of the theme in CSS pixels
    private const float UsualThickness = 15;
    private const float UsualThumbLength = 17;

    // The size of everything in a scroll bar with "scrollbar-width: thin"
    private const float ThinShare = 2f / 3;

    public static bool CanHaveScrollbars(LayoutBox box)
    {
        return box.Tree.ScrollbarKind is not ScrollbarKind.Hidden
            && box.IsScrollContainer
            && box is not LayoutFieldset
            && box.Kind is not LayoutBoxKind.Replaced
            && FindOwner(box).Style.Scroll.ScrollbarWidth is not CssValueKeyword.None;
    }

    // The box whose style decides about the look of the scroll bars. The content of a "fieldset"
    // element is a box of its own.
    public static LayoutBox FindOwner(LayoutBox box)
    {
        return box is { Source: null, Parent: LayoutFieldset fieldset }
            ? fieldset
            : box;
    }

    // The scroll bars before the content is known
    public static Scrollbars FindUsual(LayoutBox box)
    {
        // Scroll bars on top of the content are only visible if the user can scroll.
        if (!CanHaveScrollbars(box) || IsOverlay(box))
        {
            return Scrollbars.None;
        }

        var result = Scrollbars.None;
        if (box.Style.Box.OverflowX is CssValueKeyword.Scroll)
        {
            result |= Scrollbars.Horizontal;
        }

        if (box.Style.Box.OverflowY is CssValueKeyword.Scroll)
        {
            result |= Scrollbars.Vertical;
        }

        return result;
    }

    // The scroll bars that the box needs for its content. The layout has used the current ones of
    // the box. The last argument is true if they are still allowed to disappear together.
    public static Scrollbars FindNecessary(LayoutBox box, BoxFragment fragment, bool canRemove)
    {
        var result = FindUsual(box);
        if (!CanHaveScrollbars(box))
        {
            return result;
        }

        var isHorizontalAuto = IsAuto(box, box.Style.Box.OverflowX);
        var isVerticalAuto = IsAuto(box, box.Style.Box.OverflowY);
        if (!isHorizontalAuto && !isVerticalAuto)
        {
            return result;
        }

        var visibleSize = new PhysicalRect(default, fragment.Size).Shrink(fragment.Borders).Size;
        var contentSize = box.Tree.MeasureContentArea(fragment).Size;
        var room = fragment.ScrollbarRoom;
        var width = visibleSize.Width - room.HorizontalSum;
        var height = visibleSize.Height - room.VerticalSum;
        if (isHorizontalAuto && contentSize.Width.ToNearestInteger() > width.ToNearestInteger() && visibleSize.Height.ToNearestInteger() != 0)
        {
            result |= Scrollbars.Horizontal;
        }

        if (isVerticalAuto && contentSize.Height.ToNearestInteger() > height.ToNearestInteger() && visibleSize.Width.ToNearestInteger() != 0)
        {
            result |= Scrollbars.Vertical;
        }

        // The content can fit now because the scroll bars disappear.
        var fits = contentSize.Width <= visibleSize.Width && contentSize.Height <= visibleSize.Height;
        return canRemove && isHorizontalAuto && isVerticalAuto && fits
            ? Scrollbars.None
            : result;
    }

    // The room between the border and the padding of the box for its current scroll bars. The
    // property "scrollbar-gutter" can keep it free, too.
    public static PhysicalStrut FindRoom(LayoutBox box)
    {
        return FindRoom(box, box.Scrollbars);
    }

    // The same for the scroll bars that do not depend on the content
    public static PhysicalStrut FindUsualRoom(LayoutBox box)
    {
        return FindRoom(box, FindUsual(box));
    }

    private static PhysicalStrut FindRoom(LayoutBox box, Scrollbars scrollbars)
    {
        if (!CanHaveScrollbars(box) || IsOverlay(box))
        {
            return default;
        }

        var style = box.Style;
        var hasGutter = HasGutter(style, out var hasBothGutters);
        var isHorizontal = style.Direction.IsHorizontal;
        var left = LayoutUnit.Zero;
        var top = LayoutUnit.Zero;
        var right = LayoutUnit.Zero;
        var bottom = LayoutUnit.Zero;
        var hasVerticalGutter = hasGutter && isHorizontal;
        if (hasVerticalGutter || scrollbars.HasFlag(Scrollbars.Vertical))
        {
            var width = LayoutUnit.FromPixels(FindThickness(box, false));
            var isLeft = IsVerticalLeft(style);
            if (isLeft || (hasVerticalGutter && hasBothGutters))
            {
                left = width;
            }

            if (!isLeft || (hasVerticalGutter && hasBothGutters))
            {
                right = width;
            }
        }

        var hasHorizontalGutter = hasGutter && !isHorizontal;
        if (hasHorizontalGutter || scrollbars.HasFlag(Scrollbars.Horizontal))
        {
            bottom = LayoutUnit.FromPixels(FindThickness(box, true));
            top = hasHorizontalGutter && hasBothGutters
                ? bottom
                : LayoutUnit.Zero;
        }

        return new PhysicalStrut(top, right, bottom, left);
    }

    // Whether the vertical scroll bar is at the left side.
    public static bool IsVerticalLeft(ComputedStyle style)
    {
        return style.Direction is { IsRightToLeft: true, IsHorizontal: true };
    }

    // Whether the scroll bars are on top of the content.
    public static bool IsOverlay(LayoutBox box)
    {
        return box.Tree.ScrollbarKind is ScrollbarKind.Overlay && !HasCustomLook(box);
    }

    // Whether the box has scroll bars or a resizer above its content. If the scroll bars are
    // missing, a resizer always covers a part of the content.
    public static bool AreOnTop(BoxFragment box)
    {
        return box.Scrollbars is Scrollbars.None
            ? ScrollCorner.HasResizer(box)
            : IsOverlay((LayoutBox)box.Node);
    }

    // The room that a scroll bar needs if the page does not define another look. This also counts
    // if the scroll bars are hidden.
    public static LayoutUnit FindUsualThickness(LayoutBox box)
    {
        return box.Tree.ScrollbarKind is ScrollbarKind.Overlay
            ? LayoutUnit.Zero
            : LayoutUnit.FromPixels(FindThemeThickness(box));
    }

    // The width of a scroll bar of the theme on the screen, even if it does not need any room
    public static int FindThemeThickness(LayoutBox box)
    {
        return Round(FindScaledSize(box, UsualThickness));
    }

    // The width of a vertical scroll bar, or the height of a horizontal one. Scroll bars on top of
    // the content have this size, too. Pages can define another one with "::-webkit-scrollbar".
    public static int FindThickness(LayoutBox box, bool isHorizontal)
    {
        var usualSize = FindThemeThickness(box);
        if (!HasCustomLook(box))
        {
            return usualSize;
        }

        // Percentages do not have an effect.
        var state = new ScrollbarState(isHorizontal, true, box.Scrollbars is Scrollbars.Both);
        return FindPartStyle(box, CssPseudoElement.Scrollbar, state, ScrollbarPart.Bar) is { } style
            ? FindPartSize(style, !isHorizontal, 0, usualSize)
            : 0;
    }

    // The smallest length of the usual thumb
    public static int FindThumbLength(LayoutBox box)
    {
        return (int)FindScaledSize(box, UsualThumbLength);
    }

    // A size of the theme in pixels of the screen. The zoom of the page does not matter.
    public static float FindScaledSize(LayoutBox box, float size)
    {
        return FindOwner(box).Style.Scroll.ScrollbarWidth switch
        {
            CssValueKeyword.Auto => size * box.Tree.ScreenScale,
            CssValueKeyword.Thin => size * ThinShare * box.Tree.ScreenScale,
            CssValueKeyword.None => 0,
            var width => throw new InvalidOperationException($"The width '{width}' is not defined."),
        };
    }

    public static int Round(float value)
    {
        return (int)MathF.Round(value, MidpointRounding.AwayFromZero);
    }

    // The width or the height of a part of a scroll bar with its own style. The usual size replaces
    // words such as "auto", and percentages relate to the whole scroll bar.
    public static int FindPartSize(ComputedStyle style, bool isWidth, int barSize, int usualSize)
    {
        var box = style.Box;
        if (box.Display.IsNone)
        {
            return 0;
        }

        var styleSize = isWidth
            ? box.Width
            : box.Height;
        var size = FindSize(styleSize);
        var minimum = isWidth
            ? box.MinWidth
            : box.MinHeight;
        var maximum = isWidth
            ? box.MaxWidth
            : box.MaxHeight;
        size = maximum.IsNone
            ? size
            : int.Min(size, FindSize(maximum));
        return minimum.IsAuto
            ? int.Max(size, 0)
            : int.Max(size, FindSize(minimum));

        int FindSize(StyleLength length)
        {
            return length.IsKeyword
                ? usualSize
                : length.ToLayoutUnit(LayoutUnit.FromPixels(barSize)).ToInteger();
        }
    }

    // Whether the page defines the look of the scroll bars with "::-webkit-scrollbar". The standard
    // properties are more important.
    public static bool HasCustomLook(LayoutBox box)
    {
        var owner = FindOwner(box);
        return owner.Style.Scroll.ScrollbarWidth is CssValueKeyword.Auto
            && owner.Style.User.ScrollbarColor is CssKeywordValue
            && owner is { PseudoElement: null, Source: Element { RenderingData: ElementStyle style } }
            && style.FindPseudoElement(CssPseudoElement.Scrollbar) is not null;
    }

    // The style of a part of the scroll bars, of their corner or of the symbol in it. The result is
    // null if the page does not define it.
    public static ComputedStyle? FindPartStyle(
        LayoutBox box,
        CssPseudoElement pseudoElement,
        ScrollbarState? state = null,
        ScrollbarPart part = ScrollbarPart.None)
    {
        return FindOwner(box) is { PseudoElement: null, Source: Element element }
            ? box.Tree.Engine.FindScrollbarStyle(element, pseudoElement, state, part)
            : null;
    }

    private static bool IsAuto(LayoutBox box, CssValueKeyword overflow)
    {
        return overflow is CssValueKeyword.Auto || (overflow is CssValueKeyword.Scroll && IsOverlay(box));
    }

    private static bool HasGutter(ComputedStyle style, out bool hasBoth)
    {
        hasBoth = false;
        var overflow = style.Direction.IsHorizontal
            ? style.Box.OverflowY
            : style.Box.OverflowX;
        if (overflow is not (CssValueKeyword.Auto or CssValueKeyword.Scroll or CssValueKeyword.Hidden))
        {
            return false;
        }

        switch (style.Scroll.ScrollbarGutter)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Stable }:
                return true;
            case CssListValue:
                // "stable both-edges"
                hasBoth = true;
                return true;
            default:
                return false;
        }
    }
}
