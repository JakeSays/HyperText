// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Painting.Display;
using HyperText.Style.Selectors;

namespace HyperText.Painting.Forms;

// Finds the colors of a form field or of a part of it, which depend on its state and on the accent
// color of the document.
internal static class ControlColorFinder
{
    // Below this difference between the accent color and the color around it, the other design has
    // better colors.
    private const float SmallestContrast = 3;

    public static ControlState FindState(BoxFragment box)
    {
        var engine = box.Node.Tree.Engine;
        if (box.Node is { PseudoElement: { } button, Source: Element owner } && ScrollControl.IsButton(button))
        {
            return FindState(engine.FindPartState(ScrollControl.CreateTarget(owner, button)));
        }

        if (box.Node.Source is not HtmlElement element)
        {
            return ControlState.Normal;
        }

        if (element.IsActuallyDisabled)
        {
            return ControlState.Disabled;
        }

        // A field that does not react should not look as if it did.
        if (!engine.InputEnabled)
        {
            return ControlState.Normal;
        }

        var part = (box.Node as LayoutContainer)?.PartName;
        if (engine.IsActive(element, part))
        {
            return ControlState.Pressed;
        }

        return engine.IsHovered(element, part)
            ? ControlState.Hovered
            : ControlState.Normal;
    }

    public static ControlColors Find(BoxFragment box)
    {
        return ControlColors.Find(box.Style.IsDark, FindState(box));
    }

    // The colors for the neighborhood of the accent color. If the difference is too small, those of
    // the other design are better.
    public static ControlColors FindForAccent(BoxFragment box, bool isOnFill)
    {
        var isDark = box.Style.IsDark;
        var state = FindState(box);
        var colors = ControlColors.Find(isDark, state);
        if (state is ControlState.Disabled || FindDefinedAccent(box) is not { } accent)
        {
            return colors;
        }

        var otherColors = ControlColors.Find(!isDark, state);
        var colorBehind = isOnFill
            ? colors.UsualFill
            : colors.UsualBackground;
        var otherColorBehind = isOnFill
            ? otherColors.UsualFill
            : otherColors.UsualBackground;
        var contrast = GetContrast(accent, colorBehind);
        var otherContrast = GetContrast(accent, otherColorBehind);
        return contrast < SmallestContrast && contrast < otherContrast
            ? otherColors
            : colors;
    }

    // The accent color of the document in the current state, or the usual color if the document
    // does not define any. A disabled field always has the usual one.
    public static PaintColor FindAccent(BoxFragment box, ControlColors colors, PaintColor usualColor)
    {
        return FindState(box) is not ControlState.Disabled && FindDefinedAccent(box) is { } accent
            ? colors.AdjustAccent(accent)
            : usualColor;
    }

    private static ControlState FindState(PartState state)
    {
        if ((state & PartState.Disabled) != 0)
        {
            return ControlState.Disabled;
        }

        if ((state & PartState.Active) != 0)
        {
            return ControlState.Pressed;
        }

        return (state & PartState.Hovered) != 0
            ? ControlState.Hovered
            : ControlState.Normal;
    }

    private static PaintColor? FindDefinedAccent(BoxFragment box)
    {
        var style = box.Style;
        if (style.User.AccentColor is CssKeywordValue { Keyword: CssValueKeyword.Auto })
        {
            return null;
        }

        return CssColorComputer.FindColor(style.User.AccentColor, style.Resolve(style.Text.Color)) is { } color
            ? PaintColor.Create(color).WithAlpha(1)
            : null;
    }

    private static float GetContrast(PaintColor first, PaintColor second)
    {
        const float Offset = 0.05f;
        var firstLuminance = first.GetLuminance() + Offset;
        var secondLuminance = second.GetLuminance() + Offset;
        return firstLuminance > secondLuminance
            ? firstLuminance / secondLuminance
            : secondLuminance / firstLuminance;
    }
}
