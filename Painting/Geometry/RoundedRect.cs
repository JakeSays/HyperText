// Copyright (C) 2013 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Geometry;

// An area with round corners. If all radii are zero, it is a usual rectangle. The corners can also have another curvature, or the area can have any
// other form.
internal readonly struct RoundedRect : IEquatable<RoundedRect>
{
    // Radii that only exceed the area because of a rounding error do not matter.
    private const float Tolerance = 1.0001f;

    // The whole area, or a rectangle around it
    public PaintRect Rect { get; }

    public CornerRadii Radii { get; }

    // The form of the corners between their radii, or null for usual round corners
    public CornerCurves? Curves { get; }

    // The exact outline, or null if the rectangle and its corners define it
    public PaintPath? Path { get; }

    public bool IsRounded => !Radii.IsZero || Path is not null || Curves is { IsRound: false };

    public bool IsEmpty => Rect.IsEmpty;

    // Whether the corners fit into the area.
    public bool IsRenderable => Radii.TopLeft.X + Radii.TopRight.X <= Rect.Width * Tolerance
        && Radii.BottomLeft.X + Radii.BottomRight.X <= Rect.Width * Tolerance
        && Radii.TopLeft.Y + Radii.BottomLeft.Y <= Rect.Height * Tolerance
        && Radii.TopRight.Y + Radii.BottomRight.Y <= Rect.Height * Tolerance;

    // Whether the corners are either sharp or round.
    public bool HasRoundCurves => Path is null && Curves is null or { IsRound: true };

    // Whether round corners alone cannot describe the area. This is also the case if the corners of a border overlap each other at its inside.
    public bool NeedsPath => !HasRoundCurves || (Curves is not null && !IsRenderable && IsAtDistance);

    // Whether the area is inside or outside of the border whose corners it follows.
    private bool IsAtDistance => Curves is not null && (Curves.OriginRect != Rect || !Curves.OriginRadii.Equals(Radii));

    public RoundedRect(PaintRect rect)
        : this(rect, default(CornerRadii))
    {
    }

    public RoundedRect(PaintRect rect, CornerRadii radii, CornerCurves? curves = null)
    {
        Rect = rect;
        Radii = radii;
        Curves = curves;
    }

    // The rectangle around the path can be a bit larger than necessary.
    public RoundedRect(PaintRect rect, PaintPath path)
        : this(rect)
    {
        Path = path;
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

    // The corners keep the same distance from the original border as the edges.
    public RoundedRect Expand(EdgeWidths widths)
    {
        return new RoundedRect(Rect.Expand(widths), Radii.Expand(widths), Curves);
    }

    public RoundedRect ExpandForShadow(EdgeWidths distances)
    {
        return new RoundedRect(Rect.Expand(distances), Radii.ExpandForShadow(distances, Rect.Size), Curves);
    }

    // The same corners in another place
    public RoundedRect WithRect(PaintRect rect)
    {
        return new RoundedRect(rect, Radii, Curves);
    }

    public RoundedRect Move(float x, float y)
    {
        var rect = Rect.Move(x, y);
        return Path is null
            ? new RoundedRect(rect, Radii, Curves?.Move(x, y))
            : new RoundedRect(rect, Path.Transform(Matrix3x2.CreateTranslation(x, y)));
    }

    // The same area with a path, if it needs one. The calculation is too slow for every drawing, so this happens when a display list is created.
    public RoundedRect FixPath()
    {
        return Path is null && NeedsPath
            ? new RoundedRect(Rect, CornerPaths.Create(this))
            : this;
    }

    public PaintPath CreatePath()
    {
        if (Path is not null)
        {
            return Path;
        }

        return NeedsPath
            ? CornerPaths.Create(this)
            : PaintPath.CreateRounded(this);
    }

    public bool Equals(RoundedRect other)
    {
        return Rect == other.Rect && Radii.Equals(other.Radii) && Equals(Curves, other.Curves) && ReferenceEquals(Path, other.Path);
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
