// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// Finds the shapes of boxes with round corners. Nearly all edges are on whole pixels.
internal static class BorderShapes
{
    // Beyond this number, nobody can see a difference to a sharp corner.
    private const float MaximumCurvature = 16;

    // The radii do not have an effect on a border with a form of its own.
    public static bool HasRadius(ComputedStyle style)
    {
        var border = style.Border;
        return !BorderPath.Exists(style)
            && !(IsZero(border.BorderTopLeftRadius)
                && IsZero(border.BorderTopRightRadius)
                && IsZero(border.BorderBottomRightRadius)
                && IsZero(border.BorderBottomLeftRadius));
    }

    // The outside of the border
    public static RoundedRect GetBorder(ComputedStyle style, PhysicalRect rect, BoxSides sides)
    {
        return GetBorder(style, PaintRect.Snap(rect), rect.Size, sides);
    }

    // The same with exact coordinates, for the property "clip-path"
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
        return GetBorder(style, rect, sides).Expand(widths.KeepSides(sides));
    }

    // The place for the content of an image or of another replaced element, or null if the usual rectangle is right. The widths are those of the border
    // and the padding.
    public static RoundedRect? FindContentShape(ComputedStyle style, PhysicalRect rect, PhysicalStrut widths)
    {
        if (BorderPath.Find(style, rect) is { } path)
        {
            return path.Inner;
        }

        if (!HasRadius(style))
        {
            return null;
        }

        var edges = new EdgeWidths(
            widths.Top.ToNearestInteger(),
            widths.Right.ToNearestInteger(),
            widths.Bottom.ToNearestInteger(),
            widths.Left.ToNearestInteger());
        return GetExpandedBorder(style, rect, edges * -1, BoxSides.All);
    }

    private static RoundedRect GetBorder(ComputedStyle style, PaintRect rect, PhysicalSize size, BoxSides sides)
    {
        if (!HasRadius(style))
        {
            return new RoundedRect(rect);
        }

        var shape = new RoundedRect(rect, FindRadii(style, size, sides)).ConstrainRadii();
        if (!shape.IsRounded)
        {
            return shape;
        }

        var border = style.Border;
        var radii = shape.Radii;
        var curves = new CornerCurves(
            FindCurve(border.CornerTopLeftShape, radii.TopLeft),
            FindCurve(border.CornerTopRightShape, radii.TopRight),
            FindCurve(border.CornerBottomRightShape, radii.BottomRight),
            FindCurve(border.CornerBottomLeftShape, radii.BottomLeft),
            rect,
            radii);
        if (!curves.IsConvex)
        {
            radii = radii.Scale(OppositeCorners.FindFactor(BoxCorner.CreateAll(rect, radii, curves)));
        }

        return new RoundedRect(rect, radii, curves.WithOrigin(rect, radii));
    }

    // The exponent of the superellipse
    private static float FindCurve(CssValue shape, Vector2 radius)
    {
        return radius == Vector2.Zero
            ? CornerCurves.Round
            : float.Pow(2, float.Clamp(FindCurvature(shape), -MaximumCurvature, MaximumCurvature));
    }

    // The number of the function "superellipse()": 1 is a round corner, 0 a straight line, and negative numbers curve to the inside.
    private static float FindCurvature(CssValue shape)
    {
        return shape is CssFunctionValue { Arguments: [CssNumericValue curvature] }
            ? (float)curvature.Number
            : 1;
    }

    private static CornerRadii FindRadii(ComputedStyle style, PhysicalSize size, BoxSides sides)
    {
        var border = style.Border;
        return new CornerRadii(
            FindRadius(border.BorderTopLeftRadius, border.CornerTopLeftShape, BoxSides.Top | BoxSides.Left),
            FindRadius(border.BorderTopRightRadius, border.CornerTopRightShape, BoxSides.Top | BoxSides.Right),
            FindRadius(border.BorderBottomRightRadius, border.CornerBottomRightShape, BoxSides.Bottom | BoxSides.Right),
            FindRadius(border.BorderBottomLeftRadius, border.CornerBottomLeftShape, BoxSides.Bottom | BoxSides.Left));

        // The corner is sharp if one of its sides belongs to another part of the box, or if its curve is nearly a right angle.
        Vector2 FindRadius(CssValue value, CssValue shape, BoxSides corner)
        {
            if (!sides.HasFlag(corner) || FindCurvature(shape) >= MaximumCurvature)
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
