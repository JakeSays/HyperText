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

using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Floats;

// The shape of a picture, or of a path that is too complex for a calculation
internal sealed class PixelShape : FloatShape
{
    // With the distance of "shape-margin"
    private readonly PixelRows _rows;

    protected override LogicalRect Bounds => new(
        new LogicalOffset(LayoutUnit.FromPixels(_rows.ContentColumns.Start), LayoutUnit.FromPixels(_rows.ContentStart)),
        new LogicalSize(
            LayoutUnit.FromPixels(_rows.ContentColumns.End - _rows.ContentColumns.Start),
            LayoutUnit.FromPixels(_rows.ContentEnd - _rows.ContentStart)));

    public PixelShape(PixelRows rows)
    {
        _rows = rows;
    }

    public override ShapeInterval? FindInterval(LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        var start = lineOffset.ToInteger();
        var end = (lineOffset + lineHeight).ToInteger();
        if (_rows.IsEmpty || end < _rows.ContentStart || start >= _rows.ContentEnd)
        {
            return null;
        }

        // A line that lacks a height still has a position.
        var first = int.Max(start, _rows.ContentStart);
        var last = int.Max(int.Min(end, _rows.ContentEnd), first + 1);
        var interval = default(PixelInterval);
        for (var row = first; row < last; row++)
        {
            interval = interval.Unite(_rows.GetRow(row));
        }

        return new ShapeInterval(LayoutUnit.FromPixels(interval.Start), LayoutUnit.FromPixels(interval.End));
    }
}
