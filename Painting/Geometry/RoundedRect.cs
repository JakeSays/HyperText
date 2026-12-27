// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace Std.Html.Painting.Geometry;

// An area with round corners. If all radii are zero, it is a usual rectangle.
internal readonly struct RoundedRect : IEquatable<RoundedRect>
{
    // Radii that only exceed the area because of a rounding error do not matter.
    private const float Tolerance = 1.0001f;

    public PaintRect Rect { get; }

    public CornerRadii Radii { get; }

    public bool IsRounded => !Radii.IsZero;

    public bool IsEmpty => Rect.IsEmpty;

    // Whether the corners fit into the area.
    public bool IsRenderable => Radii.TopLeft.X + Radii.TopRight.X <= Rect.Width * Tolerance
        && Radii.BottomLeft.X + Radii.BottomRight.X <= Rect.Width * Tolerance
        && Radii.TopLeft.Y + Radii.BottomLeft.Y <= Rect.Height * Tolerance
        && Radii.TopRight.Y + Radii.BottomRight.Y <= Rect.Height * Tolerance;

    public RoundedRect(PaintRect rect)
        : this(rect, default)
    {
    }

    public RoundedRect(PaintRect rect, CornerRadii radii)
    {
        Rect = rect;
        Radii = radii;
    }

    public static RoundedRect CreateEllipse(PaintRect rect)
    {
        var radius = new Vector2(rect.Width / 2, rect.Height / 2);
        return new RoundedRect(rect, new CornerRadii(radius));
    }

    // Makes all radii smaller by the same factor if two of them do not fit beside each other.
    public RoundedRect ConstrainRadii()
    {
        var factor = 1f;
        var horizontalSum = MathF.Max(Radii.TopLeft.X + Radii.TopRight.X, Radii.BottomLeft.X + Radii.BottomRight.X);
        if (horizontalSum > Rect.Width)
        {
            factor = MathF.Min(Rect.Width / horizontalSum, factor);
        }

        var verticalSum = MathF.Max(Radii.TopLeft.Y + Radii.BottomLeft.Y, Radii.TopRight.Y + Radii.BottomRight.Y);
        if (verticalSum > Rect.Height)
        {
            factor = MathF.Min(Rect.Height / verticalSum, factor);
        }

        return new RoundedRect(Rect, Radii.Scale(factor));
    }

    public RoundedRect Expand(EdgeWidths widths)
    {
        return new RoundedRect(Rect.Expand(widths), Radii.Expand(widths));
    }

    public RoundedRect ExpandForShadow(float distance)
    {
        return new RoundedRect(Rect.Expand(distance), Radii.ExpandForShadow(distance, Rect.Width, Rect.Height));
    }

    public RoundedRect Move(float x, float y)
    {
        return new RoundedRect(Rect.Move(x, y), Radii);
    }

    public bool Equals(RoundedRect other)
    {
        return Rect == other.Rect && Radii.Equals(other.Radii);
    }

    public override bool Equals(object? obj)
    {
        return obj is RoundedRect other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Rect, Radii);
    }

    public override string ToString()
    {
        return IsRounded
            ? $"{Rect} {Radii.TopLeft} {Radii.TopRight} {Radii.BottomRight} {Radii.BottomLeft}"
            : Rect.ToString();
    }
}
