// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Paths;

namespace HyperText.Painting.Display;

// The dashes or dots of a line. The gaps get a size that lets the line start and end with a whole
// dash.
internal readonly struct DashPattern
{
    // From this width on, dots are round.
    private const int RoundDotWidth = 4;

    // From this width on, dashes are shorter in relation to their width.
    private const int ShortDashWidth = 3;

    public float Length { get; }

    public float Gap { get; }

    // Whether the pattern consists of circles. Their length is zero, and the ends of the line make
    // them round.
    public bool IsRound { get; }

    private DashPattern(float length, float gap, bool isRound)
    {
        Length = length;
        Gap = gap;
        IsRound = isRound;
    }

    // The line is continuous if it is too short for a pattern.
    public static StrokeStyle CreateStroke(float width, DashPattern? dashes)
    {
        if (dashes is not { } pattern)
        {
            return new StrokeStyle(width);
        }

        var cap = pattern.IsRound
            ? LineCap.Round
            : LineCap.Butt;
        return new StrokeStyle(width, cap, LineJoin.Miter, StrokeStyle.DefaultMiterLimit, [pattern.Length, pattern.Gap], 0);
    }

    // Whether the dots of such a line are circles.
    public static bool HasRoundDots(int width, bool isDotted)
    {
        return isDotted && width >= RoundDotWidth;
    }

    // Returns null if the line is too short for a pattern.
    public static DashPattern? Create(int width, bool isDotted, int lineLength, bool isClosed)
    {
        if (HasRoundDots(width, isDotted))
        {
            return CreateDots(width, lineLength, isClosed);
        }

        float dash = width;
        var gap = dash;
        if (!isDotted && width >= ShortDashWidth)
        {
            dash *= 2;
        }
        else if (!isDotted)
        {
            dash *= 3;
            gap *= 2;
        }

        if (lineLength <= dash * 2)
        {
            return null;
        }

        var gapCount = isClosed
            ? 2
            : 1;
        var smallestLength = (2 * dash) + (gapCount * gap);
        if (lineLength <= smallestLength)
        {
            // There is only room for two dashes.
            var factor = lineLength / smallestLength;
            return new DashPattern(dash * factor, gap * factor, false);
        }

        return isDotted
            ? new DashPattern(dash, gap, false)
            : new DashPattern(dash, FindBestGap(lineLength, dash, gap, isClosed), false);
    }

    private static DashPattern CreateDots(int width, int lineLength, bool isClosed)
    {
        // A rounding error could remove the last dot otherwise.
        const float Tolerance = 0.01f;
        var distance = width * 2;
        return lineLength < distance
            ? new DashPattern(0, distance, true)
            : new DashPattern(0, FindBestGap(lineLength, width, width, isClosed) + width - Tolerance, true);
    }

    // Finds the gap closest to the usual one with which a whole number of dashes fits.
    private static float FindBestGap(float lineLength, float dash, float gap, bool isClosed)
    {
        var availableLength = isClosed
            ? lineLength
            : lineLength + gap;
        var minimumCount = MathF.Floor(availableLength / (dash + gap));
        var maximumCount = minimumCount + 1;
        var closedGaps = isClosed
            ? 0
            : 1;
        var maximumGap = (lineLength - (minimumCount * dash)) / (minimumCount - closedGaps);
        var minimumGap = (lineLength - (maximumCount * dash)) / (maximumCount - closedGaps);
        return minimumGap <= 0 || MathF.Abs(maximumGap - gap) < MathF.Abs(minimumGap - gap)
            ? maximumGap
            : minimumGap;
    }
}
