// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Linq;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Style;

namespace Std.Html.Painting.Boxes;

// Draws the shadows of boxes.
internal static class ShadowPainter
{
    // Draws the shadows outside of the box. They are never visible behind the box, even if it is transparent.
    public static void DrawOuter(DisplayListBuilder list, ComputedStyle style, PhysicalRect rect, BoxSides sides = BoxSides.All)
    {
        var shadows = Shadow.Create(style.Effect.BoxShadow, style);
        if (!shadows.Any(static shadow => !shadow.IsInset))
        {
            return;
        }

        var border = BorderShapes.GetBorder(style, rect, sides);
        var hasOpaqueBackground = style.Resolve(style.Background.BackgroundColor).IsOpaque;
        list.Save();

        // Behind an opaque background, the shadow can be a little larger. This avoids gaps at the soft edges.
        list.ClipOut(hasOpaqueBackground
            ? border.Expand(new EdgeWidths(-1))
            : border);
        foreach (var shadow in shadows)
        {
            if (shadow.IsInset || shadow.Color.IsTransparent || border.Rect.Expand(shadow.Spread).IsEmpty)
            {
                continue;
            }

            list.Save();
            var shape = new RoundedRect(HideMissingSides(list, border.Rect, shadow, sides), border.Radii);
            var shadowShape = shadow.Spread == 0
                ? shape
                : shape.ExpandForShadow(shadow.Spread);
            list.Fill(shadowShape.Move(shadow.Offset.X, shadow.Offset.Y), shadow.Color, shadow.Deviation);
            list.Restore();
        }

        list.Restore();
    }

    // Draws the shadows inside of the border.
    public static void DrawInner(DisplayListBuilder list, ComputedStyle style, PhysicalRect rect, BoxSides sides = BoxSides.All)
    {
        foreach (var shadow in Shadow.Create(style.Effect.BoxShadow, style))
        {
            if (!shadow.IsInset || shadow.Color.IsTransparent)
            {
                continue;
            }

            var bounds = BorderShapes.GetInnerBorder(style, rect, sides);
            var innerRect = ExtendMissingSides(bounds.Rect, shadow, sides);
            var hole = new RoundedRect(innerRect, bounds.Radii);
            if (shadow.Spread != 0)
            {
                hole = hole.ExpandForShadow(-shadow.Spread);
            }

            if (hole.IsEmpty)
            {
                list.Fill(bounds, shadow.Color);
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
                shadow.Color,
                shadow.Deviation);
            list.Restore();
        }
    }

    // An inline element in several lines does not have a shadow where a line cuts it. The box becomes longer there, and the
    // clipping hides this part.
    private static PaintRect HideMissingSides(DisplayListBuilder list, PaintRect border, Shadow shadow, BoxSides sides)
    {
        if (sides is BoxSides.All)
        {
            return border;
        }

        var extent = (2 * shadow.Blur) + shadow.Spread;
        list.Clip(border.Expand(new EdgeWidths(
            sides.HasFlag(BoxSides.Top) ? MathF.Max(0, extent - shadow.Offset.Y) : 0,
            sides.HasFlag(BoxSides.Right) ? MathF.Max(0, extent + shadow.Offset.X) : 0,
            sides.HasFlag(BoxSides.Bottom) ? MathF.Max(0, extent + shadow.Offset.Y) : 0,
            sides.HasFlag(BoxSides.Left) ? MathF.Max(0, extent - shadow.Offset.X) : 0)));
        return ExtendMissingSides(border, shadow, sides);
    }

    private static PaintRect ExtendMissingSides(PaintRect rect, Shadow shadow, BoxSides sides)
    {
        return rect.Expand(new EdgeWidths(
            sides.HasFlag(BoxSides.Top) ? 0 : MathF.Max(shadow.Offset.Y, 0) + shadow.Blur,
            sides.HasFlag(BoxSides.Right) ? 0 : shadow.Blur - MathF.Min(shadow.Offset.X, 0),
            sides.HasFlag(BoxSides.Bottom) ? 0 : shadow.Blur - MathF.Min(shadow.Offset.Y, 0),
            sides.HasFlag(BoxSides.Left) ? 0 : MathF.Max(shadow.Offset.X, 0) + shadow.Blur));
    }
}
