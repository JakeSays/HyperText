// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Geometry;

// How much the corners of a box are curved. Each number is the exponent of a superellipse, as the
// standard "CSS Borders and Box Decorations" describes it: 2 is a usual round corner, 1 is a
// straight line, and smaller numbers curve to the inside.
internal sealed class CornerCurves : IEquatable<CornerCurves>
{
    public const float Round = 2;

    public float TopLeft { get; }

    public float TopRight { get; }

    public float BottomRight { get; }

    public float BottomLeft { get; }

    // The outside of the border. The corners of all shapes inside and outside of it follow its
    // corners, so that the distance between them is the same everywhere.
    public PaintRect OriginRect { get; }

    public CornerRadii OriginRadii { get; }

    public bool IsRound => TopLeft == Round && TopRight == Round && BottomRight == Round && BottomLeft == Round;

    // Whether the corners never curve to the inside.
    public bool IsConvex => TopLeft >= 1 && TopRight >= 1 && BottomRight >= 1 && BottomLeft >= 1;

    // Whether all corners are at least as close to a sharp corner as a round one.
    public bool IsRoundOrFuller => TopLeft >= Round && TopRight >= Round && BottomRight >= Round && BottomLeft >= Round;

    public CornerCurves(float topLeft, float topRight, float bottomRight, float bottomLeft, PaintRect originRect, CornerRadii originRadii)
    {
        TopLeft = topLeft;
        TopRight = topRight;
        BottomRight = bottomRight;
        BottomLeft = bottomLeft;
        OriginRect = originRect;
        OriginRadii = originRadii;
    }

    // The same curves for a shape that is the outside of a border itself
    public CornerCurves WithOrigin(PaintRect rect, CornerRadii radii)
    {
        return new CornerCurves(TopLeft, TopRight, BottomRight, BottomLeft, rect, radii);
    }

    public CornerCurves Move(float x, float y)
    {
        return WithOrigin(OriginRect.Move(x, y), OriginRadii);
    }

    public bool Equals(CornerCurves? other)
    {
        return other is not null
            && TopLeft == other.TopLeft
            && TopRight == other.TopRight
            && BottomRight == other.BottomRight
            && BottomLeft == other.BottomLeft
            && OriginRect == other.OriginRect
            && OriginRadii.Equals(other.OriginRadii);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as CornerCurves);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(TopLeft, TopRight, BottomRight, BottomLeft, OriginRect, OriginRadii);
    }
}
