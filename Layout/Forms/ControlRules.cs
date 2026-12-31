// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Forms;

// Decides which parts of a form field have the look of the browser, and which ones come from the
// style.
internal static class ControlRules
{
    // Whether the border of the style is also visible. For most fields, the theme draws another
    // one.
    public static bool HasStyledBorder(ControlAppearance appearance)
    {
        return appearance is
            ControlAppearance.MenuListButton or
            ControlAppearance.SearchField or
            ControlAppearance.ListBox or
            ControlAppearance.CalendarButton or
            ControlAppearance.ClockButton;
    }

    // Whether the theme draws a symbol over the background of the style.
    public static bool HasSymbol(ControlAppearance appearance)
    {
        return appearance is ControlAppearance.MenuListButton or ControlAppearance.CalendarButton or ControlAppearance.ClockButton;
    }

    // Whether the theme defines the background and the border of a field. Otherwise, the style
    // does.
    public static bool IsDrawnByTheme(ComputedStyle style)
    {
        switch (style.Rare.ControlAppearance)
        {
            case ControlAppearance.CheckBox:
            case ControlAppearance.RadioButton:
            case ControlAppearance.Button:
            case ControlAppearance.PushButton:
            case ControlAppearance.ColorButton:
            case ControlAppearance.MenuList:
            case ControlAppearance.ProgressBar:
            case ControlAppearance.Slider:
            case ControlAppearance.SliderThumb:
            case ControlAppearance.SearchCancelButton:
            case ControlAppearance.SpinButton:
                return true;
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.SearchField:
                return !BorderShapes.HasRadius(style) && BackgroundImages.Count(style.Background.BackgroundImage) == 0;
            case ControlAppearance.None:
            case ControlAppearance.ListBox:
            case ControlAppearance.MenuListButton:
            case ControlAppearance.Meter:
            case ControlAppearance.CalendarButton:
            case ControlAppearance.ClockButton:
                return false;
            default:
                throw new ArgumentException("The appearance is not defined.", nameof(style));
        }
    }

    // The whole pixels for a field. A check box always has the same size, even if its place is
    // between two pixels.
    public static PaintRect Snap(PhysicalRect rect, ControlAppearance appearance)
    {
        return appearance is ControlAppearance.CheckBox or ControlAppearance.RadioButton
            ? PaintRect.FromSize(
                rect.Left.ToNearestInteger(),
                rect.Top.ToNearestInteger(),
                rect.Size.Width.ToNearestInteger(),
                rect.Size.Height.ToNearestInteger())
            : PaintRect.Snap(rect);
    }
}
