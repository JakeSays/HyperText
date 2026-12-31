// Copyright 2008 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

// Calculations with points and directions. The rounding is that of Skia, so that both have the same
// results.
internal static class VectorMath
{
    // The largest difference that does not matter for unit vectors and for positions on a curve
    public const float Tolerance = 1f / 4096;

    public static bool IsFinite(Vector2 vector)
    {
        return float.IsFinite(vector.X) && float.IsFinite(vector.Y);
    }

    public static bool IsNearlyZero(float number, float tolerance = Tolerance)
    {
        return MathF.Abs(number) <= tolerance;
    }

    public static bool AreNearlyEqual(Vector2 first, Vector2 second, float tolerance = Tolerance)
    {
        return IsNearlyZero(first.X - second.X, tolerance) && IsNearlyZero(first.Y - second.Y, tolerance);
    }

    // The value is positive if the second vector points to the right of the first one, on a screen
    // where y grows downward.
    public static float FindDeterminant(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }

    // Turns a direction by a quarter to the left, as a user sees it.
    public static Vector2 TurnLeft(Vector2 vector)
    {
        return new Vector2(vector.Y, -vector.X);
    }

    public static Vector2 TurnRight(Vector2 vector)
    {
        return new Vector2(-vector.Y, vector.X);
    }

    public static float FindDistance(Vector2 first, Vector2 second)
    {
        var distance = second - first;
        var square = (distance.X * distance.X) + (distance.Y * distance.Y);
        if (float.IsFinite(square))
        {
            return MathF.Sqrt(square);
        }

        var x = (double)distance.X;
        var y = (double)distance.Y;
        return (float)Math.Sqrt((x * x) + (y * y));
    }

    // Changes the length of a vector, but not its direction. The result is false if the vector is
    // too short, and the vector is zero then.
    public static bool ChangeLength(ref Vector2 vector, float length)
    {
        var x = (double)vector.X;
        var y = (double)vector.Y;
        var factor = length / Math.Sqrt((x * x) + (y * y));
        vector = new Vector2((float)(x * factor), (float)(y * factor));
        if (IsFinite(vector) && vector != Vector2.Zero)
        {
            return true;
        }

        vector = Vector2.Zero;
        return false;
    }

    public static Vector2 Normalize(Vector2 vector)
    {
        ChangeLength(ref vector, 1);
        return vector;
    }
}
