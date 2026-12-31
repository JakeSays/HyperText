// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Layout.Styles;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Outlines;

// Draws the outline "auto", which shows the element with the focus. It consists of two lines, so
// that it is visible on every background.
internal static class FocusRingPainter
{
    private const float StrokeWidth = 3;

    // The rectangles are on whole pixels and not empty. The box is the first of them in its exact
    // place.
    public static void Draw(DisplayListBuilder list, ComputedStyle style, List<PaintRect> rects, PhysicalRect box, int distance)
    {
        const uint DarkColor = 0xFF101010;
        var strokeWidth = FindStrokeWidth(style);
        var width = strokeWidth / 3 * 2;
        var innerWidth = (int)MathF.Ceiling(strokeWidth / 3);
        var ringDistance = FindDistance(style, distance);
        var outerColor = style.IsDark
            ? PaintColor.Create(CssColor.CreateFromBytes(DarkColor))
            : PaintColor.White;
        if (BorderPathPainter.Find(style, box) is { } path)
        {
            list.DrawOutline(path.Expand(ringDistance + innerWidth), width, null, outerColor);
            list.DrawOutline(path.Expand(ringDistance), width, null, FindColor(style));
            return;
        }

        var radii = FindRadii(style, box, distance);
        var curves = FindCurves(style, box);
        DrawLine(list, rects, width, ringDistance + innerWidth, radii, curves, outerColor);

        // This line also covers a part of the other one, so that both touch each other.
        DrawLine(list, rects, width, ringDistance, radii, curves, FindColor(style));
    }

    // The form of the corners, or null if they are round. The result starts with the radii at the
    // edge of the box.
    private static CornerCurves? FindCurves(ComputedStyle style, PhysicalRect box)
    {
        var border = BorderShapes.GetBorder(style, box, BoxSides.All);
        return border.HasRoundCurves
            ? null
            : border.Curves?.WithOrigin(border.Rect, FindRadii(style, box, 0));
    }

    // The ring around a part of an image map can have any shape, and only consists of a single
    // line.
    public static void Draw(DisplayListBuilder list, ComputedStyle style, PaintPath path)
    {
        var width = FindStrokeWidth(style);
        list.DrawStroke(path, FindColor(style), new StrokeStyle(width, width));
    }

    private static PaintColor FindColor(ComputedStyle style)
    {
        return PaintColor.Create(style.Resolve(style.Border.OutlineColor));
    }

    // The ring never becomes so thin that it is hard to see.
    private static float FindStrokeWidth(ComputedStyle style)
    {
        return style.EffectiveZoom >= 1
            ? MathF.Floor(StrokeWidth * style.EffectiveZoom)
            : StrokeWidth;
    }

    // The ring covers a part of the border if the border is wide enough.
    private static int FindDistance(ComputedStyle style, int distance)
    {
        var overlap = MathF.Max(MathF.Floor(style.EffectiveZoom), 1);
        var borders = style.Borders;
        var smallestWidth = LayoutUnit.Min(LayoutUnit.Min(borders.Top, borders.Bottom), LayoutUnit.Min(borders.Left, borders.Right));
        return smallestWidth.ToSingle() >= overlap
            ? distance - (int)overlap
            : distance;
    }

    private static CornerRadii FindRadii(ComputedStyle style, PhysicalRect box, int distance)
    {
        const float ControlRadius = 2;
        var usualRadius = FindStrokeWidth(style);
        var appearance = style.Rare.ControlAppearance;
        if (BorderShapes.HasRadius(style) && appearance is not (ControlAppearance.CheckBox or ControlAppearance.RadioButton))
        {
            var radii = BorderShapes.GetExpandedBorder(style, box, new EdgeWidths(distance), BoxSides.All).Radii;
            var minimum = new Vector2(usualRadius);
            return new CornerRadii(
                Vector2.Max(radii.TopLeft, minimum),
                Vector2.Max(radii.TopRight, minimum),
                Vector2.Max(radii.BottomRight, minimum),
                Vector2.Max(radii.BottomLeft, minimum));
        }

        switch (appearance)
        {
            case ControlAppearance.CheckBox:
            case ControlAppearance.Button:
            case ControlAppearance.PushButton:
            case ControlAppearance.TextField:
            case ControlAppearance.TextArea:
            case ControlAppearance.SearchField:
                return new CornerRadii(MathF.Max(MathF.Floor(ControlRadius * style.EffectiveZoom), 1));
            case ControlAppearance.RadioButton:
                return new CornerRadii(LayoutUnit.Max(box.Size.Width, box.Size.Height).ToSingle() / 2);
            case ControlAppearance.None:
            case ControlAppearance.ColorButton:
            case ControlAppearance.ListBox:
            case ControlAppearance.MenuList:
            case ControlAppearance.MenuListButton:
            case ControlAppearance.Meter:
            case ControlAppearance.ProgressBar:
            case ControlAppearance.Slider:
            case ControlAppearance.SliderThumb:
            case ControlAppearance.SearchCancelButton:
            case ControlAppearance.SpinButton:
            case ControlAppearance.CalendarButton:
            case ControlAppearance.ClockButton:
                return new CornerRadii(usualRadius);
            default:
                throw new ArgumentException("The appearance is not defined.", nameof(style));
        }
    }

    private static void DrawLine(
        DisplayListBuilder list,
        List<PaintRect> rects,
        float width,
        int distance,
        CornerRadii radii,
        CornerCurves? curves,
        PaintColor color)
    {
        var edge = RightAnglePath.Create(rects, distance, 0);
        if (edge.IsEmpty)
        {
            return;
        }

        if (edge.Rectangle is { } rect)
        {
            var usedCurves = curves?.WithOrigin(rect.Expand(-distance), curves.OriginRadii);
            list.DrawOutline(new RoundedRect(rect, radii, usedCurves), width, null, color);
        }
        else if (radii.Equals(new CornerRadii(radii.TopLeft.X)))
        {
            list.DrawStroke(edge.ToPath(), color, new StrokeStyle(width, radii.TopLeft.X));
        }
        else
        {
            list.DrawStroke(edge.Round(radii, radii), color, new StrokeStyle(width));
        }
    }
}
