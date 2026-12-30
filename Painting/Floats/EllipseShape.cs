// Copyright (C) 2012 Adobe Systems Incorporated. All rights reserved.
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
using System.Numerics;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Floats;

// The shape of "circle()" and "ellipse()"
internal sealed class EllipseShape : FloatShape
{
    private readonly Vector2 _center;

    // With the distance of "shape-margin"
    private readonly Vector2 _radii;

    protected override LogicalRect Bounds => new(
        new LogicalOffset(LayoutUnit.FromPixels(_center.X - _radii.X), LayoutUnit.FromPixels(_center.Y - _radii.Y)),
        new LogicalSize(LayoutUnit.FromPixels(_radii.X * 2), LayoutUnit.FromPixels(_radii.Y * 2)));

    public EllipseShape(Vector2 center, Vector2 radii, float margin)
    {
        _center = center;
        _radii = radii + new Vector2(margin);
    }

    public override ShapeInterval? FindInterval(LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        if (_radii.X == 0 || _radii.Y == 0)
        {
            return null;
        }

        var start = lineOffset.ToSingle();
        var end = (lineOffset + lineHeight).ToSingle();
        if (end < _center.Y - _radii.Y || start >= _center.Y + _radii.Y)
        {
            return null;
        }

        // The widest place counts if the line covers it. Otherwise, this is the edge of the line that is closer to it.
        var distance = _radii.X;
        if (start > _center.Y || end < _center.Y)
        {
            var edge = start > _center.Y
                ? start - _center.Y
                : end - _center.Y;
            distance = _radii.X * MathF.Sqrt(1 - (edge * edge / (_radii.Y * _radii.Y)));
        }

        return new ShapeInterval(_center.X - distance, _center.X + distance);
    }
}
