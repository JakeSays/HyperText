// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace Std.Html.Painting.Geometry;

// The width and the height of the four round corners of a box
internal readonly struct CornerRadii : IEquatable<CornerRadii>
{
    public Vector2 TopLeft { get; }

    public Vector2 TopRight { get; }

    public Vector2 BottomRight { get; }

    public Vector2 BottomLeft { get; }

    public bool IsZero => TopLeft == Vector2.Zero && TopRight == Vector2.Zero && BottomRight == Vector2.Zero && BottomLeft == Vector2.Zero;

    public CornerRadii(float radius)
        : this(new Vector2(radius))
    {
    }

    public CornerRadii(Vector2 radius)
        : this(radius, radius, radius, radius)
    {
    }

    public CornerRadii(Vector2 topLeft, Vector2 topRight, Vector2 bottomRight, Vector2 bottomLeft)
    {
        TopLeft = topLeft;
        TopRight = topRight;
        BottomRight = bottomRight;
        BottomLeft = bottomLeft;
    }

    // A corner that lacks one of the two radii is not round.
    public CornerRadii Scale(float factor)
    {
        return factor == 1
            ? this
            : new CornerRadii(ScaleCorner(TopLeft), ScaleCorner(TopRight), ScaleCorner(BottomRight), ScaleCorner(BottomLeft));

        Vector2 ScaleCorner(Vector2 radius)
        {
            var result = radius * factor;
            return result.X == 0 || result.Y == 0
                ? Vector2.Zero
                : result;
        }
    }

    // The radii at another distance from the same center. A sharp corner stays sharp.
    public CornerRadii Expand(EdgeWidths widths)
    {
        return new CornerRadii(
            ExpandCorner(TopLeft, widths.Left, widths.Top),
            ExpandCorner(TopRight, widths.Right, widths.Top),
            ExpandCorner(BottomRight, widths.Right, widths.Bottom),
            ExpandCorner(BottomLeft, widths.Left, widths.Bottom));
    }

    // The radii of a shadow that is larger than its box. The corners of nearly sharp boxes stay nearly sharp.
    public CornerRadii ExpandForShadow(float distance, float width, float height)
    {
        return new CornerRadii(
            ExpandShadowCorner(TopLeft, distance, width, height),
            ExpandShadowCorner(TopRight, distance, width, height),
            ExpandShadowCorner(BottomRight, distance, width, height),
            ExpandShadowCorner(BottomLeft, distance, width, height));
    }

    public bool Equals(CornerRadii other)
    {
        return TopLeft == other.TopLeft && TopRight == other.TopRight && BottomRight == other.BottomRight && BottomLeft == other.BottomLeft;
    }

    public override bool Equals(object? obj)
    {
        return obj is CornerRadii other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(TopLeft, TopRight, BottomRight, BottomLeft);
    }

    private static Vector2 ExpandCorner(Vector2 radius, float width, float height)
    {
        return new Vector2(
            radius.X > 0 ? MathF.Max(radius.X + width, 0) : 0,
            radius.Y > 0 ? MathF.Max(radius.Y + height, 0) : 0);
    }

    // The formula of the standard "CSS Backgrounds and Borders", section "Corner Shaping"
    private static Vector2 ExpandShadowCorner(Vector2 radius, float distance, float width, float height)
    {
        if (radius == Vector2.Zero || distance == 0)
        {
            return radius;
        }

        var coverage = 2 * MathF.Min(radius.X / width, radius.Y / height);
        var result = new Vector2(ExpandShadowRadius(radius.X, distance, coverage), ExpandShadowRadius(radius.Y, distance, coverage));
        return Vector2.Max(result, Vector2.Zero);
    }

    private static float ExpandShadowRadius(float radius, float distance, float coverage)
    {
        if (radius > distance || coverage > 1)
        {
            return radius + distance;
        }

        var rest = 1 - (radius / distance);
        return radius + (distance * (1 - (rest * rest * rest * (1 - (coverage * coverage * coverage)))));
    }
}
