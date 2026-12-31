// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Paths;

// Finds the smallest rectangle around a line along a path.
internal static class StrokeMeasurer
{
    // The dashes of the style do not have an effect.
    public static PaintRect FindBounds(PaintPath path, StrokeStyle style)
    {
        var curves = CurvePath.Create(path);
        if (style.Width <= 0 || !curves.IsFinite)
        {
            return default;
        }

        // Skia handles closed rectangles on their own, so the line is also around one whose width
        // or height is zero.
        if (FindClosedRectangle(curves) is { } rectangle)
        {
            return rectangle.Expand(style.Width / 2);
        }

        var area = PathStroker.FindArea(curves, style);
        return area.IsFinite
            ? area.FindTightBounds()
            : default;
    }

    // Finds out whether a path is a closed rectangle, by the directions of its lines. Several lines
    // can form one side.
    private static PaintRect? FindClosedRectangle(CurvePath path)
    {
        const int SmallestCount = 4;
        if (path.Points.Count < SmallestCount || path.Commands.Count < SmallestCount)
        {
            return null;
        }

        Span<int> directions = [-1, -1, -1, -1];
        var corners = 0;
        var firstIndex = 0;
        var lastIndex = 0;
        var index = 0;
        var isClosed = false;
        var isInterrupted = false;
        var current = Vector2.Zero;
        var firstCorner = Vector2.Zero;
        var thirdCorner = Vector2.Zero;
        foreach (var command in path.Commands)
        {
            Vector2 end;
            switch (command)
            {
                case CurveCommand.Move:
                    if (corners == 0)
                    {
                        firstIndex = index;
                    }
                    else if (IsDiagonal(path.Points[firstIndex] - path.Points[lastIndex]))
                    {
                        return null;
                    }

                    current = path.Points[index];
                    index++;
                    isInterrupted = true;
                    continue;
                case CurveCommand.Line:
                    lastIndex = index;
                    end = path.Points[index];
                    index++;
                    break;
                case CurveCommand.Close:
                    isClosed = true;
                    end = path.Points[firstIndex];
                    break;
                case CurveCommand.Quadratic:
                case CurveCommand.Conic:
                case CurveCommand.Cubic:
                    return null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(path), command, "The command is not defined.");
            }

            var line = end - current;
            if (IsDiagonal(line) || !VectorMath.IsFinite(line))
            {
                return null;
            }

            if (line == Vector2.Zero)
            {
                continue;
            }

            var direction = FindDirection(line);
            if (corners == 0)
            {
                directions[0] = direction;
                corners = 1;
                isInterrupted = false;
                current = end;
                continue;
            }

            if (isInterrupted)
            {
                return null;
            }

            if (isClosed && direction == directions[0])
            {
                continue;
            }

            isInterrupted = isClosed;
            if (directions[corners - 1] == direction)
            {
                if (corners == 3 && command is CurveCommand.Line)
                {
                    thirdCorner = end;
                }

                current = end;
                continue;
            }

            if (corners == directions.Length)
            {
                return null;
            }

            directions[corners] = direction;
            corners++;
            if (corners == 2)
            {
                firstCorner = current;
            }
            else
            {
                // Opposite sides have opposite directions.
                if ((directions[corners - 1] ^ directions[corners - 3]) != 2)
                {
                    return null;
                }

                if (corners == 3)
                {
                    thirdCorner = end;
                }
            }

            current = end;
        }

        if (!isClosed || corners < 3 || IsDiagonal(path.Points[firstIndex] - path.Points[lastIndex]))
        {
            return null;
        }

        var minimum = Vector2.Min(firstCorner, thirdCorner);
        var maximum = Vector2.Max(firstCorner, thirdCorner);
        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
    }

    private static bool IsDiagonal(Vector2 line)
    {
        return line.X != 0 && line.Y != 0;
    }

    // Two directions are opposite if their numbers differ by the second bit alone.
    private static int FindDirection(Vector2 line)
    {
        var axis = line.X != 0
            ? 1
            : 0;
        return line.X > 0 || line.Y > 0
            ? axis + 2
            : axis;
    }
}
