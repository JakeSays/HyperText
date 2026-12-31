// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Outlines;

// Draws a single outline around several rectangles, for example around a link that continues in the
// next line.
internal sealed class JoinedOutlinePainter
{
    private readonly DisplayListBuilder _list;
    private readonly ComputedStyle _style;
    private readonly PhysicalRect _box;
    private readonly int _width;
    private readonly int _distance;
    private readonly bool _isRounded;
    private readonly RightAnglePath _outerEdge;
    private readonly PaintRect _bounds;
    private CssValueKeyword _lineStyle;
    private PaintColor _color;

    // The rectangles are on whole pixels. The box is the first of them in its exact place, which
    // matters for round corners.
    public JoinedOutlinePainter(DisplayListBuilder list, ComputedStyle style, List<PaintRect> rects, PhysicalRect box, int width, int distance)
    {
        _list = list;
        _style = style;
        _box = box;
        _width = width;
        _distance = distance;
        _isRounded = BorderShapes.HasRadius(style);
        _outerEdge = RightAnglePath.Create(rects, distance, width);
        _bounds = _outerEdge.FindBounds();
        _lineStyle = style.Border.OutlineStyle;
        _color = PaintColor.Create(style.Resolve(style.Border.OutlineColor));
    }

    public void Draw()
    {
        if (_outerEdge.IsEmpty)
        {
            return;
        }

        SimplifyThinLine();
        var usesLayer = !_color.IsOpaque && _lineStyle is not (CssValueKeyword.Solid or CssValueKeyword.Double);
        if (usesLayer)
        {
            // The parts overlap, so they have to be opaque at first.
            _list.BeginLayer(_color.Alpha);
            _color = _color.WithAlpha(1);
        }

        _list.Save();
        _list.ClipPaths([CreateEdge(0)]);
        ClipOut(CreateEdge(_width));
        switch (_lineStyle)
        {
            case CssValueKeyword.Solid:
                _list.Fill(_bounds, _color);
                break;
            case CssValueKeyword.Double:
                DrawDouble();
                break;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
                DrawDashes(_lineStyle is CssValueKeyword.Dotted);
                break;
            case CssValueKeyword.Groove:
            case CssValueKeyword.Ridge:
                DrawRidge(_lineStyle is CssValueKeyword.Ridge);
                break;
            case CssValueKeyword.Inset:
            case CssValueKeyword.Outset:
                DrawInset(_lineStyle is CssValueKeyword.Inset);
                break;
            default:
                throw new InvalidOperationException($"The style '{_lineStyle}' of an outline is not defined.");
        }

        _list.Restore();
        if (usesLayer)
        {
            _list.Restore();
        }
    }

    private void SimplifyThinLine()
    {
        const int SmallestDoubleWidth = 3;
        if (_lineStyle is CssValueKeyword.Double && _width < SmallestDoubleWidth)
        {
            _lineStyle = CssValueKeyword.Solid;
        }
        else if (_lineStyle is CssValueKeyword.Ridge or CssValueKeyword.Groove && _width == 1)
        {
            // The mixture of both colors
            var dark = _color.Darken();
            _lineStyle = CssValueKeyword.Solid;
            _color = new PaintColor((_color.Channels + dark.Channels) / 2, _color.Alpha);
        }
    }

    // The line inside of the outer edge at a distance, with round corners if the box has some
    private PaintPath CreateEdge(int distance)
    {
        var edge = _outerEdge.Shrink(distance);
        return _isRounded
            ? edge.Round(FindRadii(_width - distance), FindRadii(distance))
            : edge.ToPath();
    }

    private CornerRadii FindRadii(int distanceFromInside)
    {
        return BorderShapes.GetExpandedBorder(_style, _box, new EdgeWidths(_distance + distanceFromInside), BoxSides.All).Radii;
    }

    // The second rectangle goes in the other direction, so everything inside of the path
    // disappears. This also works where the edges of a thick line cross each other.
    private void ClipOut(PaintPath path)
    {
        var builder = new PaintPathBuilder();
        builder.Add(path);
        builder.MoveTo(_bounds.TopLeft);
        builder.LineTo(_bounds.BottomLeft);
        builder.LineTo(_bounds.BottomRight);
        builder.LineTo(_bounds.TopRight);
        builder.Close();
        _list.ClipPaths([builder.Build()]);
    }

    private void DrawDouble()
    {
        var lineWidth = (int)MathF.Round(_width / 3f, MidpointRounding.AwayFromZero);
        _list.DrawPath(CreateEdge(_width - lineWidth), _color);
        ClipOut(CreateEdge(lineWidth));
        _list.Fill(_bounds, _color);
    }

    private void DrawDashes(bool isDotted)
    {
        var thickness = DashPattern.HasRoundDots(_width, isDotted)
            ? _width
            : FindThickness();
        if (!_isRounded)
        {
            // Each side has its own pattern, so that the corners are complete.
            var lineStyle = isDotted
                ? CssValueKeyword.Dotted
                : CssValueKeyword.Dashed;
            foreach (var contour in FindCenter(false).Contours)
            {
                for (var i = 0; i < contour.Corners.Length; i++)
                {
                    DrawStraightLine(contour, i, thickness, lineStyle, _color);
                }
            }

            return;
        }

        var path = CreateCenterPath(false);
        var pattern = DashPattern.Create(_width, isDotted, (int)new PathMeasure(path).Length, true);
        _list.DrawStroke(path, _color, DashPattern.CreateStroke(thickness, pattern));
    }

    // The outer half looks like the opposite of the inner one.
    private void DrawRidge(bool isRidge)
    {
        DrawInset(!isRidge);
        _list.ClipPaths([CreateCenterPath(false)]);
        DrawSides(isRidge, _color.Darken());
        if (_width % 2 != 0)
        {
            // The light half looks wider, so it gets one pixel less.
            _list.ClipPaths([CreateCenterPath(true)]);
        }

        DrawSides(!isRidge, _color);
    }

    private void DrawInset(bool isInset)
    {
        DrawSides(!isInset, _color);
        DrawSides(isInset, _color.Darken());
    }

    // Draws the sides at the top and at the left, or all others.
    private void DrawSides(bool isTopOrLeft, PaintColor color)
    {
        var thickness = FindThickness();
        var center = FindCenter(false);
        var radii = _isRounded
            ? FindRadii(FindCenterDistance(false))
            : default;
        for (var i = 0; i < center.Contours.Length; i++)
        {
            var contour = center.Contours[i];
            var roundedContour = _isRounded
                ? new RoundedContour(contour, radii, radii)
                : null;

            // With round corners, the cut starts at the corner of the outer edge, because the
            // curves are longer there.
            var cutContour = _isRounded
                ? _outerEdge.Contours[i]
                : contour;
            for (var j = 0; j < contour.Corners.Length; j++)
            {
                if (contour.IsTopOrLeft(j) != isTopOrLeft)
                {
                    continue;
                }

                _list.Save();
                ClipCorners(cutContour, j);
                if (roundedContour is null)
                {
                    DrawStraightLine(contour, j, thickness, CssValueKeyword.Solid, color);
                }
                else
                {
                    _list.DrawPath(roundedContour.CreatePart(j, (_width + 1) / 2), color, thickness);
                }

                _list.Restore();
            }
        }
    }

    // An odd line is a bit wider, because its middle is not on a whole pixel. The clip cuts the
    // rest.
    private int FindThickness()
    {
        return _width % 2 == 0
            ? _width
            : _width + 2;
    }

    // The distance between the inner edge and the middle. If the width is odd, one half is a pixel
    // wider.
    private int FindCenterDistance(bool prefersOutside)
    {
        return prefersOutside
            ? _width / 2
            : (_width + 1) / 2;
    }

    private RightAnglePath FindCenter(bool prefersOutside)
    {
        return _outerEdge.Shrink(_width - FindCenterDistance(prefersOutside));
    }

    private PaintPath CreateCenterPath(bool prefersOutside)
    {
        var center = FindCenter(prefersOutside);
        if (!_isRounded)
        {
            return center.ToPath();
        }

        var radii = FindRadii(FindCenterDistance(prefersOutside));
        return center.Round(radii, radii);
    }

    // Two sides meet at an angle of 45 degrees. The area has to be large enough for the round
    // corners.
    private void ClipCorners(RightAngleContour contour, int index)
    {
        var start = contour.Corners[index];
        var end = contour.GetNext(index);
        var startSlope = FindSlope(contour.GetPrevious(index), start, end);
        var endSlope = FindSlope(start, end, contour.GetNext((index + 1) % contour.Corners.Length));
        Vector2[] points =
        [
            new(start.X + (startSlope * (start.Y - _bounds.Top)), _bounds.Top),
            new(end.X + (endSlope * (end.Y - _bounds.Top)), _bounds.Top),
            new(end.X - (endSlope * (_bounds.Bottom - end.Y)), _bounds.Bottom),
            new(start.X - (startSlope * (_bounds.Bottom - start.Y)), _bounds.Bottom),
        ];

        // If the slopes differ, a vertical side is outside of the area.
        var isOutside = startSlope != endSlope && start.X == end.X;
        _list.ClipPolygon(points, false, isOutside);
    }

    private static int FindSlope(Vector2 previous, Vector2 corner, Vector2 next)
    {
        var isRising = previous.X == corner.X
            ? next.X > corner.X == corner.Y > previous.Y
            : next.Y > corner.Y == corner.X > previous.X;
        return isRising
            ? 1
            : -1;
    }

    // Draws one side, together with the corners at both of its ends.
    private void DrawStraightLine(RightAngleContour contour, int index, int thickness, CssValueKeyword lineStyle, PaintColor color)
    {
        var start = Vector2.Min(contour.Corners[index], contour.GetNext(index));
        var end = Vector2.Max(contour.Corners[index], contour.GetNext(index));
        var extension = (_width + 1) / 2;
        var isHorizontal = start.Y == end.Y;
        var side = isHorizontal
            ? BoxSide.Top
            : BoxSide.Left;
        if (isHorizontal)
        {
            var top = (int)start.Y - (thickness / 2);
            BorderLines.Draw(_list, (int)start.X - extension, top, (int)end.X + extension, top + thickness, side, color, lineStyle);
        }
        else
        {
            var left = (int)start.X - (thickness / 2);
            BorderLines.Draw(_list, left, (int)start.Y - extension, left + thickness, (int)end.Y + extension, side, color, lineStyle);
        }
    }
}
