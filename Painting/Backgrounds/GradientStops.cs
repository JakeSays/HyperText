// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Backgrounds;

// Finds the position of each color of a gradient. The result only has colors between which a simple transition is right, so
// other color spaces and transparent colors get additional stops.
internal sealed class GradientStops
{
    // How many stops replace a transition in another color space
    private const int StepCount = 16;

    // The same if the transition goes around the circle of hues, where the screen cannot show all colors
    private const int HueStepCount = 64;
    private const float FullPercentage = 100;

    private readonly List<(float Position, CssColor Color)> _stops = [];

    // The positions of the first and the last color, relative to the length of the gradient
    public float First => _stops[0].Position;

    public float Last => _stops[^1].Position;

    private GradientStops()
    {
    }

    // The length is that of the gradient in pixels, or the degrees of the whole circle for a conic gradient.
    public static GradientStops Create(CssGradientValue gradient, ComputedStyle style, float length)
    {
        var result = new GradientStops();
        if (gradient is CssPointGradientValue)
        {
            result.AddOldStops(gradient, style);
        }
        else
        {
            result.AddStops(gradient, style, length);
        }

        return result;
    }

    // The positions are between 0 and 1 after this. If all colors have the same position, the result is null.
    public ImmutableArray<GradientStop>? Normalize()
    {
        var first = First;
        var span = Last - first;
        if (span < float.Epsilon)
        {
            return null;
        }

        return Convert(position => float.Clamp((position - first) / span, 0, 1));
    }

    public ImmutableArray<GradientStop> ToArray()
    {
        return Convert(static position => position);
    }

    // The stops if all colors have the same position: one color before it, and one after it.
    public ImmutableArray<GradientStop> CreateHardEdge(float position)
    {
        var limitedPosition = float.Clamp(position, 0, 1);
        return
        [
            new GradientStop(limitedPosition, PaintColor.Create(_stops[0].Color)),
            new GradientStop(limitedPosition, PaintColor.Create(_stops[^1].Color)),
        ];
    }

    public PaintColor LastColor => PaintColor.Create(_stops[^1].Color);

    // A circle cannot start with a negative radius, so the gradient has to start at the center. All transitions are simple here.
    public void CutNegativePositions()
    {
        var method = new CssColorInterpolation(CssColorSpace.Srgb, CssHueInterpolation.Shorter);
        for (var i = 0; i < _stops.Count; i++)
        {
            var (position, color) = _stops[i];
            if (position >= 0)
            {
                if (i > 0)
                {
                    var (previousPosition, previousColor) = _stops[i - 1];
                    var part = -previousPosition / (position - previousPosition);
                    _stops[i - 1] = (0, CssColor.Interpolate(method, previousColor, color, part));
                    _stops.RemoveRange(0, i - 1);
                }

                return;
            }
        }

        // The whole gradient is before the center, so only the last color is visible.
        var last = _stops[^1].Color;
        _stops.Clear();
        _stops.Add((0, last));
    }

    // The color space for the transitions. Colors in the forms of the past use the usual one of the screen.
    private static CssColorInterpolation FindMethod(CssGradientValue gradient)
    {
        if (gradient.Interpolation is { } interpolation)
        {
            return interpolation;
        }

        foreach (var stop in gradient.Stops)
        {
            if (stop.Color is CssColorValue { Color.IsLegacy: false })
            {
                return CssColorInterpolation.Default;
            }
        }

        return new CssColorInterpolation(CssColorSpace.Srgb, CssHueInterpolation.Shorter);
    }

    private static CssColor FindColor(CssValue color, ComputedStyle style)
    {
        return CssColorComputer.FindColor(color, style.TextColor) ?? style.TextColor;
    }

    private void AddOldStops(CssGradientValue gradient, ComputedStyle style)
    {
        foreach (var stop in gradient.Stops)
        {
            var position = stop.Position switch
            {
                CssNumericValue { IsPercentage: true } percentage => (float)percentage.Number / FullPercentage,
                CssNumericValue number => (float)number.Number,
                CssMathValue calculation => (float)(calculation.FindKnownNumber() ?? 0),
                _ => 0,
            };
            _stops.Add((position, FindColor(stop.Color!, style)));
        }

        // The old form allows any order.
        _stops.Sort(static (left, right) => left.Position.CompareTo(right.Position));
        if (_stops.Count == 0)
        {
            _stops.Add((0, default(CssColor).MultiplyAlpha(0)));
        }
    }

    private void AddStops(CssGradientValue gradient, ComputedStyle style, float length)
    {
        var positions = FindPositions(gradient.Stops, length);
        var method = FindMethod(gradient);
        for (var i = 0; i < positions.Length; i++)
        {
            if (gradient.Stops[i].Color is { } color)
            {
                _stops.Add((positions[i], FindColor(color, style)));
                continue;
            }

            // A position that lacks a color moves the middle of the transition.
            var next = (Position: positions[i + 1], Color: FindColor(gradient.Stops[i + 1].Color!, style));
            AddHint(positions[i], next.Position, next.Color, method);
        }

        CompleteColors(method.Space);
        AddTransitions(method);
    }

    // The missing parts of a color come from its neighbors. Between two of them, the stop has two colors.
    private void CompleteColors(CssColorSpace space)
    {
        if (_stops.Count == 1)
        {
            return;
        }

        var stops = new List<(float Position, CssColor Color)>(_stops.Count);
        for (var i = 0; i < _stops.Count; i++)
        {
            var (position, color) = _stops[i];
            CssColor? before = i > 0
                ? color.Complete(_stops[i - 1].Color, space) ?? color
                : null;
            CssColor? after = i < _stops.Count - 1
                ? color.Complete(_stops[i + 1].Color, space) ?? color
                : null;
            if (before is { } left)
            {
                stops.Add((position, left));
            }

            if (after is { } right && right != before)
            {
                stops.Add((position, right));
            }
        }

        _stops.Clear();
        _stops.AddRange(stops);
    }

    private static float[] FindPositions(ImmutableArray<CssColorStop> stops, float length)
    {
        var positions = new float[stops.Length];
        var isKnown = new bool[stops.Length];
        var largest = float.NegativeInfinity;
        for (var i = 0; i < stops.Length; i++)
        {
            if (stops[i].Position is { } position)
            {
                positions[i] = FindPosition(position, length);
                isKnown[i] = true;
            }
            else if (i == 0 || i == stops.Length - 1)
            {
                positions[i] = i == 0
                    ? 0
                    : 1;
                isKnown[i] = true;
            }

            // The positions never go back.
            if (isKnown[i])
            {
                largest = MathF.Max(largest, positions[i]);
                positions[i] = largest;
            }
        }

        // The others are at equal distances between the known ones.
        var start = 0;
        for (var i = 1; i < stops.Length; i++)
        {
            if (!isKnown[i])
            {
                continue;
            }

            var step = (positions[i] - positions[start]) / (i - start);
            for (var k = start + 1; k < i; k++)
            {
                positions[k] = positions[start] + ((k - start) * step);
            }

            start = i;
        }

        return positions;
    }

    private static float FindPosition(CssValue value, float length)
    {
        if (value is CssNumericValue number)
        {
            if (number.IsPercentage)
            {
                return (float)number.Number / FullPercentage;
            }

            if (CssUnits.GetCategory(number.Unit) is CssMathCategory.Angle)
            {
                return (float)(number.Number * CssUnits.GetCanonicalFactor(number.Unit)) / length;
            }
        }

        return length > 0
            ? StyleLength.Create(value).ToSingle(length) / length
            : 0;
    }

    // The numbers of the additional stops are those of Chromium.
    private void AddHint(float hint, float right, CssColor rightColor, CssColorInterpolation method)
    {
        var (left, leftColor) = _stops[^1];
        var leftDistance = hint - left;
        var rightDistance = right - hint;
        if (leftDistance == rightDistance)
        {
            return;
        }

        if (leftDistance == 0)
        {
            _stops.Add((hint, rightColor));
            return;
        }

        if (rightDistance == 0)
        {
            _stops.Add((hint, leftColor));
            return;
        }

        const int PartCount = 13;
        const int NearCount = 7;
        Span<float> positions = stackalloc float[NearCount + 2];
        if (leftDistance > rightDistance)
        {
            for (var i = 0; i < NearCount; i++)
            {
                positions[i] = left + (leftDistance * (NearCount + i) / PartCount);
            }

            positions[NearCount] = hint + (rightDistance / 3);
            positions[NearCount + 1] = hint + (rightDistance * 2 / 3);
        }
        else
        {
            positions[0] = left + (leftDistance / 3);
            positions[1] = left + (leftDistance * 2 / 3);
            for (var i = 0; i < NearCount; i++)
            {
                positions[i + 2] = hint + (rightDistance * i / PartCount);
            }
        }

        var exponent = MathF.Log(0.5f) / MathF.Log(leftDistance / (right - left));
        foreach (var position in positions)
        {
            var part = MathF.Pow((position - left) / (right - left), exponent);
            _stops.Add((position, CssColor.Interpolate(method, leftColor, rightColor, part)));
        }
    }

    // Skia only knows the simplest way between two colors: the numbers of the screen, which do not depend on the opacity.
    private void AddTransitions(CssColorInterpolation method)
    {
        var stepCount = CssColorSpaces.HasChroma(method.Space)
            ? HueStepCount
            : StepCount;
        for (var i = _stops.Count - 1; i > 0; i--)
        {
            var (start, startColor) = _stops[i - 1];
            var (end, endColor) = _stops[i];
            var hasOneColor = startColor == endColor && method.Hue is not CssHueInterpolation.Longer;
            var isSimple = start == end || hasOneColor || (method.Space is CssColorSpace.Srgb && startColor.Alpha == endColor.Alpha);
            if (isSimple)
            {
                continue;
            }

            var steps = new List<(float Position, CssColor Color)>(stepCount - 1);
            for (var k = 1; k < stepCount; k++)
            {
                var part = (float)k / stepCount;
                steps.Add((float.Lerp(start, end, part), CssColor.Interpolate(method, startColor, endColor, part)));
            }

            _stops.InsertRange(i, steps);
        }
    }

    private ImmutableArray<GradientStop> Convert(Func<float, float> convertPosition)
    {
        var stops = ImmutableArray.CreateBuilder<GradientStop>(_stops.Count);
        foreach (var (position, color) in _stops)
        {
            stops.Add(new GradientStop(convertPosition(position), PaintColor.Create(color)));
        }

        return stops.MoveToImmutable();
    }
}
