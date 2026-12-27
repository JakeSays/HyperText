// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using Std.Html.Css.Values;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Geometry;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Boxes;

// Finds the shapes of boxes with round corners. Nearly all edges are on whole pixels.
internal static class BorderShapes
{
    public static bool HasRadius(ComputedStyle style)
    {
        var border = style.Border;
        return !IsZero(border.BorderTopLeftRadius)
            || !IsZero(border.BorderTopRightRadius)
            || !IsZero(border.BorderBottomRightRadius)
            || !IsZero(border.BorderBottomLeftRadius);
    }

    // The outside of the border
    public static RoundedRect GetBorder(ComputedStyle style, PhysicalRect rect, BoxSides sides)
    {
        return GetBorder(style, PaintRect.Snap(rect), rect.Size, sides);
    }

    // The same without whole pixels, for the property "clip-path"
    public static RoundedRect GetExactBorder(ComputedStyle style, PhysicalRect rect)
    {
        return GetBorder(style, PaintRect.FromExactRect(rect), rect.Size, BoxSides.All);
    }

    // The inside of the border
    public static RoundedRect GetInnerBorder(ComputedStyle style, PhysicalRect rect, BoxSides sides)
    {
        var borders = style.Borders;
        var widths = new EdgeWidths(
            borders.Top.ToInteger(),
            borders.Right.ToInteger(),
            borders.Bottom.ToInteger(),
            borders.Left.ToInteger());
        return GetExpandedBorder(style, rect, widths * -1, sides);
    }

    // A shape at some distance from the outside of the border. The numbers are positive if it is outside.
    public static RoundedRect GetExpandedBorder(ComputedStyle style, PhysicalRect rect, EdgeWidths widths, BoxSides sides)
    {
        var usedWidths = new EdgeWidths(
            sides.HasFlag(BoxSides.Top) ? widths.Top : 0,
            sides.HasFlag(BoxSides.Right) ? widths.Right : 0,
            sides.HasFlag(BoxSides.Bottom) ? widths.Bottom : 0,
            sides.HasFlag(BoxSides.Left) ? widths.Left : 0);
        return GetBorder(style, rect, sides).Expand(usedWidths);
    }

    private static RoundedRect GetBorder(ComputedStyle style, PaintRect rect, PhysicalSize size, BoxSides sides)
    {
        return HasRadius(style)
            ? new RoundedRect(rect, FindRadii(style, size, sides)).ConstrainRadii()
            : new RoundedRect(rect);
    }

    private static CornerRadii FindRadii(ComputedStyle style, PhysicalSize size, BoxSides sides)
    {
        var border = style.Border;
        return new CornerRadii(
            FindRadius(border.BorderTopLeftRadius, BoxSides.Top | BoxSides.Left),
            FindRadius(border.BorderTopRightRadius, BoxSides.Top | BoxSides.Right),
            FindRadius(border.BorderBottomRightRadius, BoxSides.Bottom | BoxSides.Right),
            FindRadius(border.BorderBottomLeftRadius, BoxSides.Bottom | BoxSides.Left));

        // The corner is sharp if one of its sides belongs to another part of the box.
        Vector2 FindRadius(CssValue value, BoxSides corner)
        {
            if (!sides.HasFlag(corner))
            {
                return Vector2.Zero;
            }

            var pair = value as CssPairValue;
            var horizontal = StyleLength.Create(pair?.First ?? value).ToSingle(size.Width.ToSingle());
            var vertical = StyleLength.Create(pair?.Second ?? value).ToSingle(size.Height.ToSingle());
            return horizontal > 0 && vertical > 0
                ? new Vector2(horizontal, vertical)
                : Vector2.Zero;
        }
    }

    private static bool IsZero(CssValue radius)
    {
        return radius switch
        {
            CssNumericValue number => number.Number == 0,
            CssPairValue pair => IsZero(pair.First) || IsZero(pair.Second),
            CssKeywordValue => true,
            _ => false,
        };
    }
}
