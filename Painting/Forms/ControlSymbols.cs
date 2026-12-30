// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Forms;

// The symbols beside dates and times
internal static class ControlSymbols
{
    // The coordinates in the paths go from zero to this number.
    private const float GridSize = 24;

    private static readonly Vector2 CalendarSize = new(16, 15);
    private static readonly Vector2 ClockSize = new(14, 14);

    private static readonly PaintPath Calendar = PaintPath.Parse(
        "M20 3h-1V1h-2v2H7V1H5v2H4c-1.1 0-2 .9-2 2v16c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm0 18H4V8h16v13z");

    private static readonly PaintPath ClockCircle = PaintPath.Parse(
        "M11.99 2C6.47 2 2 6.48 2 12s4.47 10 9.99 10C17.52 22 22 17.52 22 12S17.52 2 11.99 2z"
        + "M12 20c-4.42 0-8-3.58-8-8s3.58-8 8-8 8 3.58 8 8-3.58 8-8 8z");

    private static readonly PaintPath ClockHands = PaintPath.Parse("M12.5 7H11v6l5.25 3.15.75-1.23-4.5-2.67z");

    public static void DrawCalendar(DisplayListBuilder list, PaintRect rect, PaintColor color)
    {
        list.DrawPath(Calendar.Transform(FindMatrix(rect, CalendarSize)), color);
    }

    public static void DrawClock(DisplayListBuilder list, PaintRect rect, PaintColor color)
    {
        var matrix = FindMatrix(rect, ClockSize);
        list.DrawPath(ClockCircle.Transform(matrix), color);
        list.DrawPath(ClockHands.Transform(matrix), color);
    }

    // The symbol starts at the corner of the box and is as large as possible.
    private static Matrix3x2 FindMatrix(PaintRect rect, Vector2 size)
    {
        var scale = MathF.Min(rect.Width / size.X, rect.Height / size.Y);
        var gridScale = MathF.Min(size.X, size.Y) / GridSize;
        var offset = (size - new Vector2(gridScale * GridSize)) / 2;
        return Matrix3x2.CreateScale(gridScale)
            * Matrix3x2.CreateTranslation(offset)
            * Matrix3x2.CreateScale(scale)
            * Matrix3x2.CreateTranslation(rect.TopLeft);
    }
}
