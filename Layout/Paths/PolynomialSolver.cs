// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Paths;

// Solves equations whose solutions are positions on a curve. Only solutions between zero and one
// count.
internal static class PolynomialSolver
{
    // Solves ax² + bx + c = 0. The solutions are in ascending order, and the result is their
    // number.
    public static int SolveQuadratic(float a, float b, float c, Span<float> solutions)
    {
        if (a == 0)
        {
            return AddQuotient(-c, b, solutions, 0);
        }

        // The double precision avoids an overflow.
        var discriminant = ((double)b * b) - (4 * (double)a * c);
        if (discriminant < 0)
        {
            return 0;
        }

        var root = (float)Math.Sqrt(discriminant);
        if (!float.IsFinite(root))
        {
            return 0;
        }

        // This form avoids the difference of two nearly equal numbers.
        var q = b < 0
            ? -(b - root) / 2
            : -(b + root) / 2;
        var count = AddQuotient(q, a, solutions, 0);
        count = AddQuotient(c, q, solutions, count);
        if (count < 2)
        {
            return count;
        }

        if (solutions[0] > solutions[1])
        {
            (solutions[0], solutions[1]) = (solutions[1], solutions[0]);
        }

        return solutions[0] == solutions[1]
            ? 1
            : 2;
    }

    // Solves ax³ + bx² + cx + d = 0. Solutions outside of the range move to its closer end.
    public static int SolveCubic(float a, float b, float c, float d, Span<float> solutions)
    {
        if (VectorMath.IsNearlyZero(a))
        {
            return SolveQuadratic(b, c, d, solutions);
        }

        var inverse = 1 / a;
        var b1 = b * inverse;
        var c1 = c * inverse;
        var d1 = d * inverse;
        var q = ((b1 * b1) - (c1 * 3)) / 9;
        var r = ((2 * b1 * b1 * b1) - (9 * b1 * c1) + (27 * d1)) / 54;
        var cube = q * q * q;
        var difference = (r * r) - cube;
        var shift = b1 / 3;
        if (difference < 0)
        {
            const float FullTurn = 2 * MathF.PI;
            var angle = MathF.Acos(Limit(r / MathF.Sqrt(cube), -1));
            var factor = -2 * MathF.Sqrt(q);
            solutions[0] = Limit((factor * MathF.Cos(angle / 3)) - shift, 0);
            solutions[1] = Limit((factor * MathF.Cos((angle + FullTurn) / 3)) - shift, 0);
            solutions[2] = Limit((factor * MathF.Cos((angle - FullTurn) / 3)) - shift, 0);
            solutions[..3].Sort();
            return RemoveDuplicates(solutions[..3]);
        }

        const float Third = 0.3333333f;
        var sum = MathF.Pow(MathF.Abs(r) + MathF.Sqrt(difference), Third);
        if (r > 0)
        {
            sum = -sum;
        }

        if (sum != 0)
        {
            sum += q / sum;
        }

        solutions[0] = Limit(sum - shift, 0);
        return 1;
    }

    // Adds the quotient if it is between zero and one, and returns the new number of solutions.
    private static int AddQuotient(float numerator, float denominator, Span<float> solutions, int count)
    {
        if (numerator < 0)
        {
            numerator = -numerator;
            denominator = -denominator;
        }

        if (denominator == 0 || numerator == 0 || numerator >= denominator)
        {
            return count;
        }

        // A tiny quotient can be zero because of the rounding.
        var quotient = numerator / denominator;
        if (float.IsNaN(quotient) || quotient == 0)
        {
            return count;
        }

        solutions[count] = quotient;
        return count + 1;
    }

    // The upper limit is one. Like in Skia, the lower one replaces a result that is not a number.
    private static float Limit(float number, float minimum)
    {
        if (number > 1)
        {
            return 1;
        }

        return number > minimum
            ? number
            : minimum;
    }

    private static int RemoveDuplicates(Span<float> sorted)
    {
        var count = 1;
        for (var i = 1; i < sorted.Length; i++)
        {
            if (sorted[i] != sorted[count - 1])
            {
                sorted[count] = sorted[i];
                count++;
            }
        }

        return count;
    }
}
