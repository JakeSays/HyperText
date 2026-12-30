// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Geometry;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// Cuts an image with two horizontal and two vertical lines, and finds the place of each of the nine parts: the corners, the sides and the middle.
internal sealed class BorderImageGrid
{
    private const int PieceCount = 9;

    private readonly BorderImage _image;
    private readonly Vector2 _imageSize;
    private readonly PaintRect _area;
    private readonly float _zoom;
    private readonly Edge _top;
    private readonly Edge _right;
    private readonly Edge _bottom;
    private readonly Edge _left;

    // The size is that of the image in its own pixels, and the scale is the number of these for each CSS pixel. If a side is missing, the middle
    // of the image is larger.
    public BorderImageGrid(BorderImage image, Vector2 imageSize, Vector2 imageScale, ComputedStyle style, PaintRect area, BoxSides sides)
    {
        _image = image;
        _imageSize = imageSize;
        _area = area;
        _zoom = style.EffectiveZoom;
        var offsets = image.Slice.Offsets;
        var top = FindSlice(offsets.Top, imageScale.Y, imageSize.Y);
        var right = FindSlice(offsets.Right, imageScale.X, imageSize.X);
        var bottom = FindSlice(offsets.Bottom, imageScale.Y, imageSize.Y);
        var left = FindSlice(offsets.Left, imageScale.X, imageSize.X);
        var pixelSize = new Vector2(_zoom) / imageScale;
        var borders = style.Borders;
        var exactWidths = new PhysicalStrut(
            FindWidth(image.Widths.Top, borders.Top, top * pixelSize.Y, area.Height, sides.HasFlag(BoxSides.Top)),
            FindWidth(image.Widths.Right, borders.Right, right * pixelSize.X, area.Width, sides.HasFlag(BoxSides.Right)),
            FindWidth(image.Widths.Bottom, borders.Bottom, bottom * pixelSize.Y, area.Height, sides.HasFlag(BoxSides.Bottom)),
            FindWidth(image.Widths.Left, borders.Left, left * pixelSize.X, area.Width, sides.HasFlag(BoxSides.Left)));
        var widths = Snap(Fit(exactWidths, area.Size), area.Size);
        _top = new Edge(top, widths.Top);
        _right = new Edge(right, widths.Right);
        _bottom = new Edge(bottom, widths.Bottom);
        _left = new Edge(left, widths.Left);
    }

    // The parts in the order of drawing. Empty ones are left out.
    public List<BorderImagePiece> CreatePieces()
    {
        var middleSource = new PaintRect(_left.Slice, _top.Slice, _imageSize.X - _right.Slice, _imageSize.Y - _bottom.Slice);
        var middleArea = new PaintRect(_area.Left + _left.Width, _area.Top + _top.Width, _area.Right - _right.Width, _area.Bottom - _bottom.Width);
        var pieces = new List<BorderImagePiece>(PieceCount);
        AddCorner(pieces, _top, _left, false, false);
        AddCorner(pieces, _bottom, _left, true, false);
        AddVerticalEdge(pieces, _left, middleSource, middleArea, false);
        AddCorner(pieces, _top, _right, false, true);
        AddCorner(pieces, _bottom, _right, true, true);
        AddVerticalEdge(pieces, _right, middleSource, middleArea, true);
        AddHorizontalEdge(pieces, _top, middleSource, middleArea, false);
        AddHorizontalEdge(pieces, _bottom, middleSource, middleArea, true);
        if (_image.Slice.IsFilled && !middleSource.IsEmpty && !middleArea.IsEmpty)
        {
            pieces.Add(new BorderImagePiece(middleSource, middleArea, FindMiddleScale(middleSource, middleArea), _image.RepeatX, _image.RepeatY));
        }

        return pieces;
    }

    private static float FindSlice(CssValue value, float imageScale, float maximum)
    {
        // As in Chrome, only whole pixels are possible.
        var slice = BorderImage.FindNumber(value) is { } number
            ? MathF.Round(number, MidpointRounding.AwayFromZero) * imageScale
            : StyleLength.Create(value).Resolve(maximum);
        return LayoutUnit.Round(float.Min(slice, maximum)).ToSingle();
    }

    // The word "auto" stands for the size of the part of the image.
    private static LayoutUnit FindWidth(CssValue value, LayoutUnit border, float sliceSize, float areaSize, bool isIncluded)
    {
        if (!isIncluded)
        {
            return LayoutUnit.Zero;
        }

        if (BorderImage.FindNumber(value) is { } number)
        {
            return LayoutUnit.FromPixels(number * border.ToSingle());
        }

        return value is CssKeywordValue
            ? LayoutUnit.FromPixels(sliceSize)
            : StyleLength.Create(value).ToLayoutUnit(LayoutUnit.FromPixels(areaSize));
    }

    // Opposite sides must not overlap, so all of them shrink if the box is too small.
    private static PhysicalStrut Fit(PhysicalStrut widths, Vector2 areaSize)
    {
        var sum = new Vector2((widths.Left + widths.Right).ToSingle(), (widths.Top + widths.Bottom).ToSingle());
        var factors = areaSize / sum;
        var factor = float.Min(factors.X, factors.Y);
        return factor < 1
            ? new PhysicalStrut(Scale(widths.Top), Scale(widths.Right), Scale(widths.Bottom), Scale(widths.Left))
            : widths;

        LayoutUnit Scale(LayoutUnit width)
        {
            return LayoutUnit.FromPixels(width.ToSingle() * factor);
        }
    }

    // Moves the inner edges to whole pixels. Sides that meet in the middle must not leave a gap.
    private static EdgeWidths Snap(PhysicalStrut widths, Vector2 areaSize)
    {
        var left = widths.Left.ToFloor();
        var right = widths.Right.ToFloor();
        var top = widths.Top.ToFloor();
        var bottom = widths.Bottom.ToFloor();
        var width = LayoutUnit.FromPixels(areaSize.X);
        var height = LayoutUnit.FromPixels(areaSize.Y);
        if (width - widths.Left - widths.Right <= LayoutUnit.FromRawValue(1))
        {
            left = widths.Left.ToNearestInteger();
            right = width.ToNearestInteger() - left;
        }

        if (height - widths.Top - widths.Bottom <= LayoutUnit.FromRawValue(1))
        {
            top = widths.Top.ToNearestInteger();
            bottom = height.ToNearestInteger() - top;
        }

        return new EdgeWidths(top, right, bottom, left);
    }

    private void AddCorner(List<BorderImagePiece> pieces, Edge horizontal, Edge vertical, bool isAtBottom, bool isAtRight)
    {
        if (horizontal.IsVisible && vertical.IsVisible)
        {
            pieces.Add(new BorderImagePiece(
                FindCorner(new PaintRect(0, 0, _imageSize.X, _imageSize.Y), vertical.Slice, horizontal.Slice, isAtBottom, isAtRight),
                FindCorner(_area, vertical.Width, horizontal.Width, isAtBottom, isAtRight)));
        }
    }

    private static PaintRect FindCorner(PaintRect area, float width, float height, bool isAtBottom, bool isAtRight)
    {
        var left = isAtRight
            ? area.Right - width
            : area.Left;
        var top = isAtBottom
            ? area.Bottom - height
            : area.Top;
        return PaintRect.FromSize(left, top, width, height);
    }

    private void AddHorizontalEdge(List<BorderImagePiece> pieces, Edge edge, PaintRect middleSource, PaintRect middleArea, bool isAtBottom)
    {
        if (!edge.IsVisible || middleSource.Width <= 0 || middleArea.Width <= 0)
        {
            return;
        }

        var sourceTop = isAtBottom
            ? _imageSize.Y - edge.Slice
            : 0;
        var areaTop = isAtBottom
            ? _area.Bottom - edge.Width
            : _area.Top;
        pieces.Add(new BorderImagePiece(
            PaintRect.FromSize(middleSource.Left, sourceTop, middleSource.Width, edge.Slice),
            PaintRect.FromSize(middleArea.Left, areaTop, middleArea.Width, edge.Width),
            new Vector2(edge.Scale),
            _image.RepeatX,
            CssValueKeyword.Stretch));
    }

    private void AddVerticalEdge(List<BorderImagePiece> pieces, Edge edge, PaintRect middleSource, PaintRect middleArea, bool isAtRight)
    {
        if (!edge.IsVisible || middleSource.Height <= 0 || middleArea.Height <= 0)
        {
            return;
        }

        var sourceLeft = isAtRight
            ? _imageSize.X - edge.Slice
            : 0;
        var areaLeft = isAtRight
            ? _area.Right - edge.Width
            : _area.Left;
        pieces.Add(new BorderImagePiece(
            PaintRect.FromSize(sourceLeft, middleSource.Top, edge.Slice, middleSource.Height),
            PaintRect.FromSize(areaLeft, middleArea.Top, edge.Width, middleArea.Height),
            new Vector2(edge.Scale),
            CssValueKeyword.Stretch,
            _image.RepeatY));
    }

    // The middle has the same enlargement as the upper side and the left one, or as the opposite side if one of them is missing.
    private Vector2 FindMiddleScale(PaintRect source, PaintRect area)
    {
        var horizontalEdge = _top.IsVisible
            ? _top
            : _bottom;
        var verticalEdge = _left.IsVisible
            ? _left
            : _right;
        var x = horizontalEdge.IsVisible
            ? horizontalEdge.Scale
            : _zoom;
        var y = verticalEdge.IsVisible
            ? verticalEdge.Scale
            : _zoom;
        if (_image.RepeatX is CssValueKeyword.Stretch)
        {
            x = area.Width / source.Width;
        }

        if (_image.RepeatY is CssValueKeyword.Stretch)
        {
            y = area.Height / source.Height;
        }

        return new Vector2(x, y);
    }

    // One side of the border: the size of the part of the image, and the size on the screen
    private readonly struct Edge
    {
        public float Slice { get; }

        public float Width { get; }

        public bool IsVisible => Slice > 0 && Width > 0;

        public float Scale => IsVisible
            ? Width / Slice
            : 1;

        public Edge(float slice, float width)
        {
            Slice = slice;
            Width = width;
        }
    }
}
