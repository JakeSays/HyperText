// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Css.Math;

// Computes the operators and functions. All of them have a defined result for infinite numbers and
// for zero with a sign.
internal static class CssMathFunctions
{
    // Unlike the constant of .NET, this one does not have the bit for a minus sign, which would
    // appear in the text of a sum.
    public static readonly double NotANumber = BitConverter.UInt64BitsToDouble(0x7FF8_0000_0000_0000);

    // The methods of .NET round in a different order than Chromium.
    public const double DegreesPerRadian = 180 / double.Pi;
    private const double RadiansPerDegree = double.Pi / 180;

    private const double DegreesPerTurn = 360;
    private const double DegreesPerOctant = 45;
    private const int OctantCount = 8;

    // Beyond this number of degrees, a table lookup is not precise.
    private const double MaximumTableAngle = 90_000_000;

    // Half of the square root of two.
    private const double Diagonal = 0.70710678118654757;

    // The sine of 0, 45, 90 and more degrees. The cosine is two places further.
    private static ReadOnlySpan<double> OctantSines => [0, Diagonal, 1, Diagonal, 0, -Diagonal, -1, -Diagonal];

    public static double Compute(CssMathOperator mathOperator, params ReadOnlySpan<double> operands)
    {
        if (mathOperator is CssMathOperator.Logarithm)
        {
            // The logarithm of 1 is zero for every base.
            return ComputeLogarithm(operands);
        }

        foreach (var operand in operands)
        {
            if (double.IsNaN(operand))
            {
                return operand;
            }
        }

        return mathOperator switch
        {
            CssMathOperator.Add => operands[0] + operands[1],
            CssMathOperator.Subtract => operands[0] - operands[1],
            CssMathOperator.Multiply => operands[0] * operands[1],
            CssMathOperator.Divide => operands[0] / operands[1],
            CssMathOperator.Invert => 1 / operands[0],
            CssMathOperator.Minimum => ComputeMinimum(operands),
            CssMathOperator.Maximum => ComputeMaximum(operands),
            CssMathOperator.Clamp => double.Max(operands[0], double.Min(operands[1], operands[2])),
            CssMathOperator.RoundNearest => RoundNearest(operands[0], operands[1]),
            CssMathOperator.RoundUp => RoundUp(operands[0], operands[1]),
            CssMathOperator.RoundDown => RoundDown(operands[0], operands[1]),
            CssMathOperator.RoundToZero => RoundToZero(operands[0], operands[1]),
            CssMathOperator.Modulo => ComputeModulo(operands[0], operands[1]),
            CssMathOperator.Remainder => ComputeRemainder(operands[0], operands[1]),
            CssMathOperator.Sine => ComputeSine(operands[0]),
            CssMathOperator.Cosine => ComputeCosine(operands[0]),
            CssMathOperator.Tangent => ComputeTangent(operands[0]),
            CssMathOperator.ArcSine => double.Asin(operands[0]) * DegreesPerRadian,
            CssMathOperator.ArcCosine => double.Acos(operands[0]) * DegreesPerRadian,
            CssMathOperator.ArcTangent => double.Atan(operands[0]) * DegreesPerRadian,
            CssMathOperator.PointAngle => double.Atan2(operands[0], operands[1]) * DegreesPerRadian,
            CssMathOperator.Power => ComputePower(operands[0], operands[1]),
            CssMathOperator.SquareRoot => double.Sqrt(operands[0]),
            CssMathOperator.Hypotenuse => ComputeHypotenuse(operands),
            CssMathOperator.Exponential => double.Exp(operands[0]),
            CssMathOperator.AbsoluteValue => double.Abs(operands[0]),
            CssMathOperator.Sign => ComputeSign(operands[0]),
            CssMathOperator.Progress => ComputeProgress(operands[0], operands[1], operands[2]),

            // As long as the size of the content is unknown, only a calculation that does not use
            // it has a result.
            CssMathOperator.CalculatedSize => operands[1],
            _ => throw new ArgumentOutOfRangeException(nameof(mathOperator), mathOperator, "The operator is not defined."),
        };
    }

    private static double ComputeMinimum(ReadOnlySpan<double> operands)
    {
        var minimum = operands[0];
        foreach (var operand in operands)
        {
            minimum = double.Min(minimum, operand);
        }

        return minimum;
    }

    private static double ComputeMaximum(ReadOnlySpan<double> operands)
    {
        var maximum = operands[0];
        foreach (var operand in operands)
        {
            maximum = double.Max(maximum, operand);
        }

        return maximum;
    }

    private static double RoundNearest(double number, double step)
    {
        if (HasSpecialRounding(number, step, out var result))
        {
            return result;
        }

        if (double.IsInfinity(step))
        {
            return double.CopySign(0, number);
        }

        FindMultiples(number, step, out var lower, out var upper);

        // A number in the middle of both goes up.
        var isNegative = number < 0;
        var distance = double.Abs(number % step);
        var half = double.Abs(step) / 2;
        var isCloserToZero = distance < half || (isNegative && distance == half);
        return isCloserToZero == isNegative
            ? upper
            : lower;
    }

    private static double RoundUp(double number, double step)
    {
        if (HasSpecialRounding(number, step, out var result))
        {
            return result;
        }

        if (double.IsInfinity(step))
        {
            return number > 0
                ? double.PositiveInfinity
                : double.CopySign(0, number);
        }

        FindMultiples(number, step, out _, out var upper);
        return upper;
    }

    private static double RoundDown(double number, double step)
    {
        if (HasSpecialRounding(number, step, out var result))
        {
            return result;
        }

        if (double.IsInfinity(step))
        {
            return number < 0
                ? double.NegativeInfinity
                : double.CopySign(0, number);
        }

        FindMultiples(number, step, out var lower, out _);
        return lower;
    }

    private static double RoundToZero(double number, double step)
    {
        if (HasSpecialRounding(number, step, out var result))
        {
            return result;
        }

        if (double.IsInfinity(step))
        {
            return double.CopySign(0, number);
        }

        FindMultiples(number, step, out var lower, out var upper);
        return double.Abs(upper) < double.Abs(lower)
            ? upper
            : lower;
    }

    // The cases with the same result for all four directions.
    private static bool HasSpecialRounding(double number, double step, out double result)
    {
        if (step == 0 || (double.IsInfinity(number) && double.IsInfinity(step)))
        {
            result = NotANumber;
            return true;
        }

        result = number;
        return double.IsInfinity(number) || number % step == 0;
    }

    // Finds the multiples of the step on both sides of the number.
    private static void FindMultiples(double number, double step, out double lower, out double upper)
    {
        var isNegative = number < 0;
        var first = double.Abs(number);
        var second = double.Abs(step);
        var third = -(first % second);
        lower = first + third;

        // The sum is more precise if it starts with the smallest number.
        if (double.Abs(first) > double.Abs(third))
        {
            (first, third) = (third, first);
        }

        if (double.Abs(first) > double.Abs(second))
        {
            (first, second) = (second, first);
        }

        if (double.Abs(second) > double.Abs(third))
        {
            (second, third) = (third, second);
        }

        upper = first + second + third;
        if (isNegative)
        {
            (lower, upper) = (-upper, -lower);
        }
    }

    // The result has the sign of the step.
    private static double ComputeModulo(double number, double step)
    {
        if (step == 0 || double.IsInfinity(number) || (double.IsInfinity(step) && double.IsNegative(number) != double.IsNegative(step)))
        {
            return NotANumber;
        }

        var remainder = number % step;
        if (remainder == 0)
        {
            return double.CopySign(0, step);
        }

        return double.IsNegative(remainder) == double.IsNegative(step)
            ? remainder
            : remainder + step;
    }

    // The result has the sign of the number.
    private static double ComputeRemainder(double number, double step)
    {
        return step == 0 || double.IsInfinity(number)
            ? NotANumber
            : number % step;
    }

    // Multiples of half a right angle have an exact result. All other angles become one between 0
    // and 45 degrees first, which makes the result more precise.
    public static void FindSineAndCosine(double degrees, out double sine, out double cosine)
    {
        if (double.Abs(degrees) >= MaximumTableAngle)
        {
            (sine, cosine) = double.SinCos(degrees % DegreesPerTurn * RadiansPerDegree);
            return;
        }

        var octants = degrees / DegreesPerOctant;
        var octant = (int)octants;
        if (octant == octants)
        {
            sine = OctantSines[octant & (OctantCount - 1)];
            cosine = OctantSines[(octant + 2) & (OctantCount - 1)];
            return;
        }

        if (degrees < 0)
        {
            octant--;
        }

        var angle = degrees - (octant * DegreesPerOctant);
        if ((octant & 1) != 0)
        {
            angle = DegreesPerOctant - angle;
        }

        (sine, cosine) = double.SinCos(angle * RadiansPerDegree);
        if (((octant + 1) & 2) != 0)
        {
            (sine, cosine) = (cosine, sine);
        }

        if ((octant & 4) != 0)
        {
            sine = -sine;
        }

        if (((octant + 2) & 4) != 0)
        {
            cosine = -cosine;
        }
    }

    private static double ComputeSine(double degrees)
    {
        FindSineAndCosine(degrees, out var sine, out _);
        return sine;
    }

    private static double ComputeCosine(double degrees)
    {
        FindSineAndCosine(degrees, out _, out var cosine);
        return cosine;
    }

    // Multiples of half a right angle have an exact result here too.
    private static double ComputeTangent(double degrees)
    {
        if (double.Abs(degrees) >= MaximumTableAngle || degrees % DegreesPerOctant != 0)
        {
            return double.Tan(degrees * RadiansPerDegree);
        }

        var octant = (int)(degrees / DegreesPerOctant) & (OctantCount - 1);
        return octant switch
        {
            0 or 4 => 0,
            1 or 5 => 1,
            2 => double.PositiveInfinity,
            6 => double.NegativeInfinity,
            _ => -1,
        };
    }

    private static double ComputePower(double number, double exponent)
    {
        return double.Abs(number) == 1 && double.IsInfinity(exponent)
            ? NotANumber
            : double.Pow(number, exponent);
    }

    private static double ComputeHypotenuse(ReadOnlySpan<double> operands)
    {
        var result = 0.0;
        foreach (var operand in operands)
        {
            result = double.Hypot(result, operand);
        }

        return result;
    }

    // The second operand is the base. If it is missing, the result is the natural logarithm.
    private static double ComputeLogarithm(ReadOnlySpan<double> operands)
    {
        var number = operands[0];
        if (operands.Length == 1)
        {
            return double.Log(number);
        }

        var logarithmBase = operands[1];
        if (logarithmBase == 1)
        {
            return NotANumber;
        }

        return number == 1
            ? 0
            : double.Log2(number) / double.Log2(logarithmBase);
    }

    private static double ComputeSign(double number)
    {
        if (number == 0)
        {
            return number;
        }

        return number > 0
            ? 1
            : -1;
    }

    private static double ComputeProgress(double number, double start, double end)
    {
        // Chromium 159 does not treat an empty range in a special way. A zero keeps its sign.
        var progress = (number - start) / (end - start);
        return progress switch
        {
            < 0 => 0,
            > 1 => 1,
            _ => progress,
        };
    }
}
