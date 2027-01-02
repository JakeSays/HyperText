// Copyright 2023 Google LLC
// Copyright (c) 2019 Fontations Developers
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace HyperText.Fonts.Colors;

// The colors of a gradient in a color font. The offsets of the font can start and end anywhere, but
// Skia needs them between zero and one. The ends of the gradient move accordingly.
internal sealed class ColorLine
{
    private readonly List<SKColor> _colors;
    private readonly List<float> _offsets;
    private readonly SKShaderTileMode _tileMode;

    // The offsets of the first and the last color in the font
    private readonly float _first;
    private readonly float _last;

    private ColorLine(List<SKColor> colors, List<float> offsets, SKShaderTileMode tileMode, float first, float last)
    {
        _colors = colors;
        _offsets = offsets;
        _tileMode = tileMode;
        _first = first;
        _last = last;
    }

    // The result is null if a gradient with these colors is invisible.
    public static ColorLine? Create(SKColor[] colors, float[] offsets, SKShaderTileMode tileMode)
    {
        if (colors.Length == 0)
        {
            return null;
        }

        // Colors with the same offset keep their order.
        var order = Enumerable.Range(0, colors.Length).OrderBy(i => offsets[i]).ToArray();
        var sortedColors = order.Select(i => colors[i]).ToList();
        var first = offsets[order[0]];
        var last = offsets[order[^1]];
        var length = last - first;
        if (length > 0)
        {
            return new ColorLine(sortedColors, order.Select(i => (offsets[i] - first) / length).ToList(), tileMode, first, last);
        }

        if (tileMode is not SKShaderTileMode.Clamp)
        {
            return null;
        }

        // The first color ends at this offset, and the last one starts there.
        sortedColors.Add(sortedColors[^1]);
        var sortedOffsets = order.Select(static _ => 0f).Append(1).ToList();
        return new ColorLine(sortedColors, sortedOffsets, tileMode, first, last);
    }

    // The colors change at a right angle to the line from the start to the third point.
    public SKShader? CreateLinearShader(SKPoint start, SKPoint end, SKPoint third)
    {
        var direction = end - start;
        var side = third - start;
        if ((direction.X * side.Y) - (direction.Y * side.X) == 0)
        {
            return SKShader.CreateColor(_colors[0]);
        }

        var normal = new SKPoint(side.Y, -side.X);
        var share = ((direction.X * normal.X) + (direction.Y * normal.Y)) / normal.LengthSquared;
        direction = Multiply(normal, share);
        return SKShader.CreateLinearGradient(
            start + Multiply(direction, _first),
            start + Multiply(direction, FindLast()),
            [.. _colors],
            [.. _offsets],
            _tileMode);
    }

    // The result is null if the gradient is invisible.
    public SKShader? CreateRadialShader(SKPoint start, float startRadius, SKPoint end, float endRadius)
    {
        var direction = end - start;
        var growth = endRadius - startRadius;
        end = start + Multiply(direction, FindLast());
        endRadius = startRadius + (growth * FindLast());
        start += Multiply(direction, _first);
        startRadius += growth * _first;
        if (startRadius >= 0 && endRadius >= 0)
        {
            return CreateRadialShader(start, startRadius, end, endRadius, _colors, _offsets);
        }

        if (startRadius == endRadius)
        {
            return null;
        }

        return _tileMode is SKShaderTileMode.Clamp
            ? CreateCutShader(start, startRadius, end, endRadius)
            : CreateMovedShader(start, startRadius, end, endRadius);
    }

    // The angles are in degrees, and grow from the horizontal axis to the vertical one.
    public SKShader? CreateSweepShader(SKPoint center, float startAngle, float endAngle)
    {
        var angle = endAngle - startAngle;
        var start = startAngle + (angle * _first);
        var end = startAngle + (angle * _last);
        if (start == end && _tileMode is not SKShaderTileMode.Clamp)
        {
            return null;
        }

        if (start <= end)
        {
            return SKShader.CreateSweepGradient(center, [.. _colors], [.. _offsets], _tileMode, start, end);
        }

        var colors = Enumerable.Reverse(_colors).ToArray();
        var offsets = Enumerable.Reverse(_offsets).Select(static offset => 1 - offset).ToArray();
        return SKShader.CreateSweepGradient(center, colors, offsets, _tileMode, end, start);
    }

    // As in Chrome, colors that all have the same offset only have a visible border if this offset
    // is zero.
    private float FindLast()
    {
        return _first == _last && _first == 0
            ? 1
            : _last;
    }

    private SKShader? CreateRadialShader(SKPoint start, float startRadius, SKPoint end, float endRadius, List<SKColor> colors, List<float> offsets)
    {
        return SKShader.CreateTwoPointConicalGradient(start, startRadius, end, endRadius, [.. colors], [.. offsets], _tileMode);
    }

    // Leaves out the part with a negative radius.
    private SKShader? CreateCutShader(SKPoint start, float startRadius, SKPoint end, float endRadius)
    {
        var direction = end - start;
        var growth = endRadius - startRadius;
        var colors = new List<SKColor>(_colors);
        var offsets = new List<float>(_offsets);
        var zeroOffset = -startRadius / growth;
        var center = start + Multiply(direction, zeroOffset);
        if (startRadius < 0 && endRadius < 0)
        {
            // Skia would fill everything with a single color if both circles were points.
            return growth > 0
                ? CreateRadialShader(center, 0, center + direction, growth, [colors[^1]], [1])
                : CreateRadialShader(center - direction, -growth, center, 0, [colors[0]], [0]);
        }

        if (startRadius < 0)
        {
            CutStart(colors, offsets, zeroOffset);
            return CreateRadialShader(center, 0, end, endRadius, colors, offsets);
        }

        CutEnd(colors, offsets, zeroOffset);
        return CreateRadialShader(start, startRadius, center, 0, colors, offsets);
    }

    // Moves both circles by a whole number of repetitions, so that their radii are positive.
    private SKShader? CreateMovedShader(SKPoint start, float startRadius, SKPoint end, float endRadius)
    {
        var direction = end - start;
        var growth = endRadius - startRadius;
        var zeroOffset = -startRadius / growth;
        var isReversed = zeroOffset is >= 0 and <= 1 && growth < 0;
        var firstOffset = isReversed
            ? -zeroOffset
            : zeroOffset;
        var count = FindRepetitionCount(firstOffset);
        var distance = Multiply(direction, count);
        return CreateRadialShader(start + distance, startRadius + (count * growth), end + distance, endRadius + (count * growth), _colors, _offsets);
    }

    private float FindRepetitionCount(float zeroOffset)
    {
        var count = zeroOffset > 0
            ? MathF.Ceiling(zeroOffset)
            : MathF.Floor(zeroOffset) - 1;

        // Every second repetition is mirrored.
        if (_tileMode is SKShaderTileMode.Mirror && count % 2 != 0)
        {
            count += count < 0
                ? -1
                : 1;
        }

        return count;
    }

    // The first color is then the one at the given offset, and the remaining offsets do not change.
    private static void CutStart(List<SKColor> colors, List<float> offsets, float offset)
    {
        var next = offsets.FindIndex(other => other >= offset);
        if (next > 0)
        {
            var color = Mix(colors, offsets, next, offset);
            colors.RemoveRange(0, next);
            offsets.RemoveRange(0, next);
            colors.Insert(0, color);
            offsets.Insert(0, 0);
        }
    }

    // The same for the last color
    private static void CutEnd(List<SKColor> colors, List<float> offsets, float offset)
    {
        var next = offsets.FindIndex(other => other > offset);
        if (next > 0)
        {
            var color = Mix(colors, offsets, next, offset);
            colors.RemoveRange(next, colors.Count - next);
            offsets.RemoveRange(next, offsets.Count - next);
            colors.Add(color);
            offsets.Add(1);
        }
    }

    // The color between the one with this index and the one before it
    private static SKColor Mix(List<SKColor> colors, List<float> offsets, int next, float offset)
    {
        var share = float.Clamp((offset - offsets[next - 1]) / (offsets[next] - offsets[next - 1]), 0, 1);
        var before = colors[next - 1];
        var after = colors[next];
        return new SKColor(
            Mix(before.Red, after.Red, share),
            Mix(before.Green, after.Green, share),
            Mix(before.Blue, after.Blue, share),
            Mix(before.Alpha, after.Alpha, share));
    }

    private static byte Mix(byte before, byte after, float share)
    {
        return (byte)MathF.Round(before + ((after - before) * share));
    }

    private static SKPoint Multiply(SKPoint point, float factor)
    {
        return new SKPoint(point.X * factor, point.Y * factor);
    }
}
