// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Borders;

// Corners that curve to the inside can touch those on the opposite side of the box. The radii
// become smaller then.
internal static class OppositeCorners
{
    // The factor for all radii, which is 1 unless corners overlap each other
    public static float FindFactor(ImmutableArray<BoxCorner> corners)
    {
        return float.Min(FindFactor(corners[0], corners[2]), FindFactor(corners[1], corners[3]));
    }

    private static float FindFactor(BoxCorner first, BoxCorner second)
    {
        // Rounding errors can make areas overlap that only touch each other.
        const float NearlyOne = 1 - (5 * 1.1920929e-7f);
        const float Precision = 0.05f;
        if (!first.Bounds.Intersects(second.Bounds))
        {
            return 1;
        }

        var firstArea = FindArea(first);
        var secondArea = FindArea(second);
        if (!Overlap(NearlyOne))
        {
            return 1;
        }

        var smallest = 0f;
        var largest = 1f;
        while (largest - smallest > Precision)
        {
            var middle = (smallest + largest) / 2;
            if (Overlap(middle))
            {
                largest = middle;
            }
            else
            {
                smallest = middle;
            }
        }

        return smallest;

        bool Overlap(float scale)
        {
            return AreOverlapping(Scale(firstArea, first.Outer, scale), Scale(secondArea, second.Outer, scale));
        }
    }

    // The part of a corner that is certainly missing in the box: everything between the two edges
    // and the tangent in the middle of the curve
    private static Vector2[] FindArea(BoxCorner corner)
    {
        var middle = corner.Middle;
        var direction = middle - corner.Outer;
        var next = middle + new Vector2(-direction.Y, direction.X);
        return
        [
            corner.Start,
            Lines.Cross(middle, next, corner.Start, corner.Center) ?? corner.Center,
            Lines.Cross(middle, next, corner.End, corner.Center) ?? corner.Center,
            corner.End,
        ];
    }

    private static Vector2[] Scale(Vector2[] points, Vector2 origin, float scale)
    {
        var result = new Vector2[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            result[i] = origin + ((points[i] - origin) * scale);
        }

        return result;
    }

    // Areas that only touch each other do not overlap.
    private static bool AreOverlapping(Vector2[] first, Vector2[] second)
    {
        return !IsOutsideOfOneEdge(first, second) && !IsOutsideOfOneEdge(second, first);
    }

    private static bool IsOutsideOfOneEdge(Vector2[] area, Vector2[] other)
    {
        var turn = 0f;
        for (var i = 0; i < area.Length; i++)
        {
            turn += Lines.FindDeterminant(area[i], area[(i + 1) % area.Length]);
        }

        for (var i = 0; i < area.Length; i++)
        {
            var edge = area[(i + 1) % area.Length] - area[i];
            var isOutside = true;
            foreach (var point in other)
            {
                isOutside &= Lines.FindDeterminant(edge, point - area[i]) * turn < 0;
            }

            if (isOutside)
            {
                return true;
            }
        }

        return false;
    }
}
