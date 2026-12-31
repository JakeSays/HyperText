// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Style.Animations;

// A Bézier curve from (0, 0) to (1, 1) with two other points between them: "cubic-bezier(0.25, 0.1,
// 0.25, 1)".
internal sealed class CurveEasing : EasingFunction
{
    private const int SampleCount = 11;
    private const double SampleDistance = 1.0 / (SampleCount - 1);
    private const int MaximumNewtonStepCount = 4;
    private const double Tolerance = 1e-7;

    // The curve as polynomials: x = ((a * t + b) * t + c) * t, and the same for y
    private readonly double _ax;
    private readonly double _bx;
    private readonly double _cx;
    private readonly double _ay;
    private readonly double _by;
    private readonly double _cy;

    // The slope at both ends, which continues outside of the curve
    private readonly double _startSlope;
    private readonly double _endSlope;

    private readonly double[] _samples = new double[SampleCount];

    public CurveEasing(double x1, double y1, double x2, double y2)
    {
        _cx = 3 * x1;
        _bx = (3 * (x2 - x1)) - _cx;
        _ax = 1 - _cx - _bx;
        _cy = ToFinite(3 * y1);
        _by = ToFinite((3 * (y2 - y1)) - _cy);
        _ay = ToFinite(1 - _cy - _by);
        _startSlope = FindStartSlope(x1, y1, x2, y2);
        _endSlope = FindStartSlope(1 - x2, 1 - y2, 1 - x1, 1 - y1);
        for (var i = 0; i < SampleCount; i++)
        {
            _samples[i] = FindX(i * SampleDistance);
        }
    }

    public override double Evaluate(double progress, bool isBefore = false)
    {
        return progress switch
        {
            < 0 => ToFinite(_startSlope * progress),
            > 1 => ToFinite(1 + (_endSlope * (progress - 1))),
            _ => FindY(FindParameter(progress)),
        };
    }

    // If the first point is at the start, the direction of the curve is that to the second one. A
    // vertical curve does not have a usable slope.
    private static double FindStartSlope(double x1, double y1, double x2, double y2)
    {
        if (x1 > 0)
        {
            return y1 / x1;
        }

        if (y1 == 0 && x2 > 0)
        {
            return y2 / x2;
        }

        return y1 == 0 && y2 == 0
            ? 1
            : 0;
    }

    private static double ToFinite(double number)
    {
        return double.Clamp(number, double.MinValue, double.MaxValue);
    }

    private double FindX(double parameter)
    {
        return ((((_ax * parameter) + _bx) * parameter) + _cx) * parameter;
    }

    private double FindY(double parameter)
    {
        return ToFinite(((((_ay * parameter) + _by) * parameter) + _cy) * parameter);
    }

    // The slope of the horizontal place
    private double FindSpeed(double parameter)
    {
        return (((3 * _ax * parameter) + (2 * _bx)) * parameter) + _cx;
    }

    // The place on the curve with this horizontal coordinate
    private double FindParameter(double x)
    {
        var start = 0.0;
        var end = 1.0;
        var parameter = x;
        for (var i = 1; i < SampleCount; i++)
        {
            if (x <= _samples[i])
            {
                end = SampleDistance * i;
                start = end - SampleDistance;
                parameter = start + ((end - start) * (x - _samples[i - 1]) / (_samples[i] - _samples[i - 1]));
                break;
            }
        }

        // The method of Newton is usually very fast.
        var difference = 0.0;
        for (var i = 0; i < MaximumNewtonStepCount; i++)
        {
            difference = FindX(parameter) - x;
            if (double.Abs(difference) < Tolerance)
            {
                return parameter;
            }

            var speed = FindSpeed(parameter);
            if (double.Abs(speed) < Tolerance)
            {
                break;
            }

            parameter -= difference / speed;
        }

        if (double.Abs(difference) < Tolerance)
        {
            return parameter;
        }

        // Halving the interval always works.
        parameter = double.Clamp(parameter, start, end);
        while (start < end)
        {
            var place = FindX(parameter);
            if (double.Abs(place - x) < Tolerance)
            {
                return parameter;
            }

            if (x > place)
            {
                start = parameter;
            }
            else
            {
                end = parameter;
            }

            var middle = (start + end) / 2;
            if (middle == parameter)
            {
                break;
            }

            parameter = middle;
        }

        return parameter;
    }
}
