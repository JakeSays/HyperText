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
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Floats;

// The shape of "inset()" and of the box itself, perhaps with round corners
internal sealed class BoxShape : FloatShape
{
    // Both include the distance of "shape-margin".
    private readonly PaintRect _rect;
    private readonly bool _isRounded;

    // The corners at the start and at the end of the block
    private readonly Corner _startLeft;
    private readonly Corner _startRight;
    private readonly Corner _endLeft;
    private readonly Corner _endRight;

    protected override LogicalRect Bounds
    {
        get
        {
            var start = new LogicalOffset(LayoutUnit.Floor(_rect.Left), LayoutUnit.Floor(_rect.Top));
            var size = new LogicalSize(LayoutUnit.Ceiling(_rect.Right) - start.Inline, LayoutUnit.Ceiling(_rect.Bottom) - start.Block);
            return new LogicalRect(start, size);
        }
    }

    // The rectangle is that of the shape in the coordinates of the lines. The shape itself has the coordinates of the screen.
    public BoxShape(RoundedRect shape, PaintRect rect, CssValueKeyword writingMode, float margin)
    {
        var topLeft = new Corner(shape.Radii.TopLeft, shape.Curves?.TopLeft);
        var topRight = new Corner(shape.Radii.TopRight, shape.Curves?.TopRight);
        var bottomRight = new Corner(shape.Radii.BottomRight, shape.Curves?.BottomRight);
        var bottomLeft = new Corner(shape.Radii.BottomLeft, shape.Curves?.BottomLeft);
        switch (writingMode)
        {
            case CssValueKeyword.HorizontalTb:
                _startLeft = topLeft.Expand(margin);
                _startRight = topRight.Expand(margin);
                _endLeft = bottomLeft.Expand(margin);
                _endRight = bottomRight.Expand(margin);
                break;
            case CssValueKeyword.VerticalLr:
                _startLeft = topLeft.Turn().Expand(margin);
                _startRight = bottomLeft.Turn().Expand(margin);
                _endLeft = topRight.Turn().Expand(margin);
                _endRight = bottomRight.Turn().Expand(margin);
                break;
            case CssValueKeyword.VerticalRl:
            case CssValueKeyword.SidewaysRl:
                _startLeft = topRight.Turn().Expand(margin);
                _startRight = bottomRight.Turn().Expand(margin);
                _endLeft = topLeft.Turn().Expand(margin);
                _endRight = bottomLeft.Turn().Expand(margin);
                break;
            case CssValueKeyword.SidewaysLr:
                _startLeft = bottomLeft.Turn().Expand(margin);
                _startRight = topLeft.Turn().Expand(margin);
                _endLeft = bottomRight.Turn().Expand(margin);
                _endRight = topRight.Turn().Expand(margin);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(writingMode), writingMode, "The writing mode is not defined.");
        }

        _rect = rect.Expand(margin);
        _isRounded = margin > 0 || shape.IsRounded;
    }

    public override ShapeInterval? FindInterval(LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        if (_rect.IsEmpty || !Overlaps(lineOffset, lineHeight))
        {
            return null;
        }

        var start = lineOffset.ToSingle();
        var end = (lineOffset + lineHeight).ToSingle();
        var startLeftEnd = _rect.Top + _startLeft.Radius.Y;
        var startRightEnd = _rect.Top + _startRight.Radius.Y;
        var endLeftStart = _rect.Bottom - _endLeft.Radius.Y;
        var endRightStart = _rect.Bottom - _endRight.Radius.Y;
        var startEnd = float.Max(startLeftEnd, startRightEnd);
        var endStart = float.Min(endLeftStart, endRightStart);
        if (!_isRounded || (startEnd <= endStart && start <= startEnd && end >= endStart))
        {
            return new ShapeInterval(_rect.Left, _rect.Right);
        }

        var left = start <= startLeftEnd && end >= endLeftStart
            ? _rect.Left
            : _rect.Right;
        var right = start <= startRightEnd && end >= endRightStart
            ? _rect.Right
            : _rect.Left;
        Extend(start);
        Extend(end);
        return new ShapeInterval(left, right);

        void Extend(float position)
        {
            if (position >= _rect.Top && position <= _rect.Bottom)
            {
                left = float.Min(left, FindLeft(position));
                right = float.Max(right, FindRight(position));
            }
        }
    }

    private float FindLeft(float position)
    {
        var startEnd = _rect.Top + _startLeft.Radius.Y;
        if (!_startLeft.IsEmpty && position < startEnd)
        {
            return _rect.Left + _startLeft.Radius.X - _startLeft.FindWidth(startEnd - position);
        }

        var endStart = _rect.Bottom - _endLeft.Radius.Y;
        return !_endLeft.IsEmpty && position >= endStart
            ? _rect.Left + _endLeft.Radius.X - _endLeft.FindWidth(position - endStart)
            : _rect.Left;
    }

    private float FindRight(float position)
    {
        var startEnd = _rect.Top + _startRight.Radius.Y;
        if (!_startRight.IsEmpty && position <= startEnd)
        {
            return _rect.Right - _startRight.Radius.X + _startRight.FindWidth(startEnd - position);
        }

        var endStart = _rect.Bottom - _endRight.Radius.Y;
        return !_endRight.IsEmpty && position >= endStart
            ? _rect.Right - _endRight.Radius.X + _endRight.FindWidth(position - endStart)
            : _rect.Right;
    }

    private readonly struct Corner
    {
        private const float Bevel = 1;

        public Vector2 Radius { get; }

        // The exponent of the superellipse
        public float Curvature { get; }

        public bool IsEmpty => Radius.X <= 0 || Radius.Y <= 0;

        public Corner(Vector2 radius, float? curvature)
        {
            Radius = radius;
            Curvature = curvature ?? CornerCurves.Round;
        }

        public Corner Turn()
        {
            return new Corner(new Vector2(Radius.Y, Radius.X), Curvature);
        }

        // Every corner is round at a distance from the shape.
        public Corner Expand(float margin)
        {
            return new Corner(Radius + new Vector2(margin), Curvature);
        }

        // The width of the filled part at a distance from the straight edge of the side
        public float FindWidth(float distance)
        {
            return FindWidth(distance, Curvature);
        }

        // A corner that curves to the inside is the mirror image of the opposite one.
        private float FindWidth(float distance, float curvature)
        {
            switch (curvature)
            {
                case CornerCurves.Round:
                    return Radius.X * MathF.Sqrt(1 - (distance * distance / (Radius.Y * Radius.Y)));
                case < Bevel:
                    return Radius.X - FindWidth(Radius.Y - distance, 1 / curvature);
                default:
                    return Radius.X * MathF.Pow(1 - MathF.Pow(distance / Radius.Y, curvature), 1 / curvature);
            }
        }
    }
}
