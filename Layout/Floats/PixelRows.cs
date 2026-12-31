// Copyright (C) 2013 Adobe Systems Incorporated. All rights reserved.
//
// Redistribution and use in source and binary forms, with or without
// modification, are permitted provided that the following conditions
// are met:
//
// 1. Redistributions of source code must retain the above
//    copyright notice, this list of conditions and the following
//    disclaimer.
// 2. Redistributions in binary form must reproduce the above
//    copyright notice, this list of conditions and the following
//    disclaimer in the documentation and/or other materials
//    provided with the distribution.
//
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
// "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
// LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS
// FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE
// COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT,
// INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
// (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
// SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION)
// HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT,
// STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
// ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED
// OF THE POSSIBILITY OF SUCH DAMAGE.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Threading;

namespace HyperText.Layout.Floats;

// The rows of pixels of a shape. The first row can have a negative number, because the shape can
// extend into the margin.
internal sealed class PixelRows
{
    private readonly PixelInterval[] _rows;
    private readonly int _start;

    // The first row with content, and the first empty one after the last
    public int ContentStart { get; private set; }

    public int ContentEnd { get; private set; }

    // The columns with content in any row
    public PixelInterval ContentColumns { get; private set; }

    public bool IsEmpty => ContentColumns.IsEmpty;

    private int End => _start + _rows.Length;

    public PixelRows(int start, int count)
    {
        _start = start;
        _rows = new PixelInterval[count];
    }

    public PixelInterval GetRow(int row)
    {
        return _rows[row - _start];
    }

    public void Add(int row, PixelInterval interval)
    {
        if (interval.IsEmpty)
        {
            return;
        }

        _rows[row - _start] = GetRow(row).Unite(interval);
        ContentStart = IsEmpty
            ? row
            : int.Min(ContentStart, row);
        ContentEnd = IsEmpty
            ? row + 1
            : int.Max(ContentEnd, row + 1);
        ContentColumns = ContentColumns.Unite(interval);
    }

    // All pixels of the same rows within a distance of this shape
    public PixelRows Expand(int margin, CancellationToken cancellationToken)
    {
        var result = new PixelRows(_start, _rows.Length);
        var widths = FindCircleWidths(margin);
        for (var row = ContentStart; row < ContentEnd; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var interval = GetRow(row);
            if (interval.IsEmpty)
            {
                continue;
            }

            result.Add(row, Widen(interval, widths[0]));

            // A row that is at least as wide has a larger circle for everything behind it.
            var first = int.Max(_start, row - margin);
            for (var above = row - 1; above >= first && !(above > ContentStart && GetRow(above).Contains(interval)); above--)
            {
                result.Add(above, Widen(interval, widths[row - above]));
            }

            var last = int.Min(End, row + margin + 1);
            for (var below = row + 1; below < last && !(below < ContentEnd && GetRow(below).Contains(interval)); below++)
            {
                result.Add(below, Widen(interval, widths[below - row]));
            }
        }

        return result;
    }

    private static PixelInterval Widen(PixelInterval interval, int distance)
    {
        return new PixelInterval(interval.Start - distance, interval.End + distance);
    }

    // Half of the width of a circle at each distance from its center
    private static int[] FindCircleWidths(int radius)
    {
        var widths = new int[radius + 1];
        var square = (double)radius * radius;
        for (var i = 0; i <= radius; i++)
        {
            widths[i] = double.ConvertToInteger<int>(Math.Sqrt(square - ((double)i * i)));
        }

        return widths;
    }
}
