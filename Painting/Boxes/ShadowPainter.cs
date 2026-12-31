// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws the shadows of boxes.
internal static class ShadowPainter
{
    // Draws the shadows outside of the box. They are never visible behind the box, even if it is
    // transparent. The background of the body can fill the page instead of the box.
    public static void DrawOuter(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalRect rect,
        BoxSides sides = BoxSides.All,
        bool hasBackground = true)
    {
        var shadows = Shadow.Create(style.Effect.BoxShadow, style);
        if (!shadows.Any(static shadow => !shadow.IsInset))
        {
            return;
        }

        if (BorderPathPainter.Find(style, rect) is { } path)
        {
            DrawOuter(list, path, shadows);
            return;
        }

        var border = BorderShapes.GetBorder(style, rect, sides);
        var hasOpaqueBackground = hasBackground && style.Resolve(style.Background.BackgroundColor).IsOpaque;
        list.Save();

        // Behind an opaque background, the shadow can be a little larger. This avoids gaps at the
        // soft edges. The exact form of round corners does not matter there.
        var innerBorder = border.HasRoundCurves
            ? new RoundedRect(border.Rect, border.Radii)
            : border;
        var hiddenShape = hasOpaqueBackground
            ? innerBorder.Expand(new EdgeWidths(-1))
            : border;
        list.ClipOut(hiddenShape);
        foreach (var shadow in shadows)
        {
            if (shadow.IsInset || shadow.PaintColor.IsTransparent || border.Rect.Expand(shadow.Spread).IsEmpty)
            {
                continue;
            }

            list.Save();
            var shape = border.WithRect(HideMissingSides(list, border.Rect, shadow, sides));
            var shadowShape = shadow.Spread == 0
                ? shape
                : shape.ExpandForShadow(new EdgeWidths(shadow.Spread));
            list.Fill(shadowShape.Move(shadow.Offset.X, shadow.Offset.Y), shadow.PaintColor, shadow.Deviation);
            list.Restore();
        }

        list.Restore();
    }

    private static void DrawOuter(DisplayListBuilder list, BorderPathPainter border, ImmutableArray<Shadow> shadows)
    {
        list.Save();
        list.ClipOut(border.Outer);
        foreach (var shadow in shadows)
        {
            if (!shadow.IsInset && !shadow.PaintColor.IsTransparent)
            {
                list.Fill(border.Expand(shadow.Spread).Move(shadow.Offset.X, shadow.Offset.Y), shadow.PaintColor, shadow.Deviation);
            }
        }

        list.Restore();
    }

    // Draws the shadows inside of the border. In a table with shared borders, the width of the
    // border is another one than that of the style, and rows and sections do not have borders at
    // all.
    public static void DrawInner(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalRect rect,
        BoxSides sides = BoxSides.All,
        PhysicalStrut? sharedBorders = null)
    {
        var path = BorderPathPainter.Find(style, rect);
        var inner = sharedBorders is { } borders
            ? new RoundedRect(PaintRect.Snap(rect.Shrink(borders)))
            : BorderShapes.GetInnerBorder(style, rect, sides);
        foreach (var shadow in Shadow.Create(style.Effect.BoxShadow, style))
        {
            if (!shadow.IsInset || shadow.PaintColor.IsTransparent)
            {
                continue;
            }

            var bounds = path?.Inner ?? inner;
            var hole = path?.ShrinkInside(shadow.Spread) ?? bounds.WithRect(ExtendMissingSides(bounds.Rect, shadow, sides));
            if (shadow.Spread != 0 && path is null)
            {
                hole = hole.ExpandForShadow(new EdgeWidths(-shadow.Spread));
            }

            if (hole.IsEmpty)
            {
                list.Fill(bounds, shadow.PaintColor);
                continue;
            }

            // The shadow comes from an area around the box that is large enough for the blur.
            var distance = shadow.Blur + MathF.Max(0, -shadow.Spread);
            var outside = bounds.Rect.Expand(distance);
            outside = outside.Unite(outside.Move(-shadow.Offset.X, -shadow.Offset.Y));
            list.Save();
            list.Clip(bounds);
            list.FillRing(
                new RoundedRect(outside.Move(shadow.Offset.X, shadow.Offset.Y)),
                hole.Move(shadow.Offset.X, shadow.Offset.Y),
                shadow.PaintColor,
                shadow.Deviation);
            list.Restore();
        }
    }

    // An inline element in several lines does not have a shadow where a line cuts it. The box
    // becomes longer there, and the clipping hides this part.
    private static PaintRect HideMissingSides(DisplayListBuilder list, PaintRect border, Shadow shadow, BoxSides sides)
    {
        if (sides is BoxSides.All)
        {
            return border;
        }

        var extent = (2 * shadow.Blur) + shadow.Spread;
        var visibleWidths = new EdgeWidths(
            MathF.Max(0, extent - shadow.Offset.Y),
            MathF.Max(0, extent + shadow.Offset.X),
            MathF.Max(0, extent + shadow.Offset.Y),
            MathF.Max(0, extent - shadow.Offset.X));
        list.Clip(border.Expand(visibleWidths.KeepSides(sides)));
        return ExtendMissingSides(border, shadow, sides);
    }

    private static PaintRect ExtendMissingSides(PaintRect rect, Shadow shadow, BoxSides sides)
    {
        var widths = new EdgeWidths(
            MathF.Max(shadow.Offset.Y, 0) + shadow.Blur,
            shadow.Blur - MathF.Min(shadow.Offset.X, 0),
            shadow.Blur - MathF.Min(shadow.Offset.Y, 0),
            MathF.Max(shadow.Offset.X, 0) + shadow.Blur);
        return rect.Expand(widths.KeepSides(BoxSides.All & ~sides));
    }
}
