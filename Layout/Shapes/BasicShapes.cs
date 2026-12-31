// Copyright (C) 2012 Adobe Systems Incorporated. All rights reserved.
// Copyright 2024 The Chromium Authors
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
// THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDER "AS IS" AND ANY
// EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
// IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
// PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER BE
// LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY,
// OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
// PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
// PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
// THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR
// TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF
// THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF
// SUCH DAMAGE.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style.Values;

namespace HyperText.Layout.Shapes;

// Creates the outlines of functions such as "circle()" in a box.
internal static class BasicShapes
{
    // Shorter lines and smaller radii do not have visible round corners.
    private const float MinimumRounding = 0.5f;

    private const float FullPercentage = 100;

    // The lengths of the shape contain the zoom, except those of "path()".
    public static PaintPath Create(CssValue shape, PaintRect box, float zoom)
    {
        return shape switch
        {
            CssInsetValue inset => PaintPath.CreateRounded(CreateInset(inset, box)),
            CssEllipseValue ellipse => CreateEllipse(ellipse, FindCenter(ellipse, box.Size), box),
            CssPolygonValue polygon => CreatePolygon(polygon, box),
            CssPathValue path => PaintPath.Create(SvgPathNormalizer.Normalize(path.Segments))
                .WithRule(path.IsEvenOdd)
                .Transform(Matrix3x2.CreateScale(zoom) * Matrix3x2.CreateTranslation(box.TopLeft)),
            CssShapeValue commands => ShapeFunction.CreatePath(commands, box.Size)
                .WithRule(commands.IsEvenOdd)
                .Transform(Matrix3x2.CreateTranslation(box.TopLeft)),
            _ => throw new ArgumentException($"The value '{shape}' is not a shape.", nameof(shape)),
        };
    }

    public static RoundedRect CreateInset(CssInsetValue inset, PaintRect box)
    {
        var left = Resolve(inset.Distances.Left, box.Width);
        var top = Resolve(inset.Distances.Top, box.Height);
        var width = float.Max(box.Width - left - Resolve(inset.Distances.Right, box.Width), 0);
        var height = float.Max(box.Height - top - Resolve(inset.Distances.Bottom, box.Height), 0);
        var rect = PaintRect.FromSize(box.Left + left, box.Top + top, width, height);
        if (inset.Corners is not { } corners)
        {
            return new RoundedRect(rect);
        }

        var radii = new CornerRadii(
            FindRadius(corners.Horizontal.Top, corners.Vertical.Top, box.Size),
            FindRadius(corners.Horizontal.Right, corners.Vertical.Right, box.Size),
            FindRadius(corners.Horizontal.Bottom, corners.Vertical.Bottom, box.Size),
            FindRadius(corners.Horizontal.Left, corners.Vertical.Left, box.Size));
        return new RoundedRect(rect, radii).ConstrainRadii();
    }

    // The center of a circle or an ellipse in a box of this size
    public static Vector2 FindCenter(CssEllipseValue ellipse, Vector2 size)
    {
        return ellipse.Center is { } point
            ? FindPoint(point, size)
            : size / 2;
    }

    public static Vector2 FindRadii(CssEllipseValue ellipse, Vector2 center, Vector2 size)
    {
        return ellipse.RadiusY is { } radiusY
            ? new Vector2(
                FindRadius(ellipse.RadiusX, center, size, center.X, size.X),
                FindRadius(radiusY, center, size, center.Y, size.Y))
            : new Vector2(FindCircleRadius(ellipse.RadiusX, center, size));
    }

    // A place in a box of this size
    public static Vector2 FindPoint(CssPairValue point, Vector2 size)
    {
        return new Vector2(Resolve(point.First, size.X), Resolve(point.Second, size.Y));
    }

    public static float Resolve(CssValue length, float percentageBase)
    {
        return StyleLength.Create(length).ToSingle(percentageBase);
    }

    private static Vector2 FindRadius(CssValue horizontal, CssValue vertical, Vector2 size)
    {
        return new Vector2(Resolve(horizontal, size.X), Resolve(vertical, size.Y));
    }

    // The center is relative to the box.
    public static PaintPath CreateEllipse(CssEllipseValue ellipse, Vector2 center, PaintRect box)
    {
        var radius = FindRadii(ellipse, center, box.Size);
        center += box.TopLeft;
        return PaintPath.CreateEllipse(new PaintRect(center.X - radius.X, center.Y - radius.Y, center.X + radius.X, center.Y + radius.Y));
    }

    private static float FindCircleRadius(CssValue radius, Vector2 center, Vector2 size)
    {
        if (radius is not CssKeywordValue { Keyword: var keyword })
        {
            return Resolve(radius, size.Length() / MathF.Sqrt(2));
        }

        var other = Vector2.Abs(size - center);
        return keyword switch
        {
            CssValueKeyword.ClosestSide => float.Min(float.Min(MathF.Abs(center.X), other.X), float.Min(MathF.Abs(center.Y), other.Y)),
            CssValueKeyword.FarthestSide => float.Max(float.Max(center.X, other.X), float.Max(center.Y, other.Y)),
            CssValueKeyword.ClosestCorner or CssValueKeyword.FarthestCorner => FindCornerDistance(keyword, center, size),
            _ => throw new ArgumentOutOfRangeException(nameof(radius), keyword, "The word is not a radius."),
        };
    }

    // One of the two radii of an ellipse, with the place of the center and the size of the box in
    // the same direction
    private static float FindRadius(CssValue radius, Vector2 center, Vector2 size, float centerPosition, float length)
    {
        if (radius is not CssKeywordValue { Keyword: var keyword })
        {
            return Resolve(radius, length);
        }

        var other = MathF.Abs(length - centerPosition);
        return keyword switch
        {
            CssValueKeyword.ClosestSide => float.Min(MathF.Abs(centerPosition), other),
            CssValueKeyword.FarthestSide => float.Max(centerPosition, other),
            CssValueKeyword.ClosestCorner or CssValueKeyword.FarthestCorner => FindCornerDistance(keyword, center, size),
            _ => throw new ArgumentOutOfRangeException(nameof(radius), keyword, "The word is not a radius."),
        };
    }

    private static float FindCornerDistance(CssValueKeyword keyword, Vector2 center, Vector2 size)
    {
        var other = size - center;
        var distance = keyword is CssValueKeyword.ClosestCorner
            ? Vector2.Min(center, other)
            : Vector2.Max(center, other);
        return distance.Length();
    }

    private static PaintPath CreatePolygon(CssPolygonValue polygon, PaintRect box)
    {
        const int MinimumRoundedCount = 3;
        var points = new Vector2[polygon.Points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = box.TopLeft + FindPoint((CssPairValue)polygon.Points[i], box.Size);
        }

        var radius = polygon.CornerRadius is { } cornerRadius
            ? Resolve(cornerRadius, 0)
            : 0;
        var path = radius > MinimumRounding && points.Length >= MinimumRoundedCount
            ? CreateRoundedPolygon(points, radius)
            : PaintPath.CreateLines(points, true);
        return path.WithRule(polygon.IsEvenOdd);
    }

    // The path starts in the middle of an edge, which is always outside of the round corners.
    private static PaintPath CreateRoundedPolygon(Vector2[] points, float radius)
    {
        var segments = ImmutableArray.CreateBuilder<SvgPathSegment>();
        var middle = (points[^1] + points[0]) / 2;
        segments.Add(new SvgPathSegment('M', [middle.X, middle.Y]));
        for (var i = 0; i < points.Length; i++)
        {
            var previous = i == 0
                ? points[^1]
                : points[i - 1];
            AddCorner(segments, previous, points[i], points[(i + 1) % points.Length], radius);
        }

        segments.Add(new SvgPathSegment('Z', []));
        return PaintPath.Create(SvgPathNormalizer.Normalize(segments.DrainToImmutable()));
    }

    private static void AddCorner(ImmutableArray<SvgPathSegment>.Builder segments, Vector2 previous, Vector2 corner, Vector2 next, float radius)
    {
        var incoming = previous - corner;
        var outgoing = next - corner;
        var incomingLength = incoming.Length();
        var outgoingLength = outgoing.Length();
        if (incomingLength > MinimumRounding && outgoingLength > MinimumRounding)
        {
            incoming /= incomingLength;
            outgoing /= outgoingLength;
            var tangent = Math.Tan(Math.Acos(Math.Clamp(Vector2.Dot(incoming, outgoing), -1.0, 1.0)) / 2);
            var usedRadius = double.Min(radius, tangent * double.Min(incomingLength, outgoingLength) / 2);
            if (double.IsFinite(tangent) && tangent > double.Epsilon && usedRadius > double.Epsilon && tangent < 1 / double.Epsilon)
            {
                var distance = (float)(usedRadius / tangent);
                var start = corner + (incoming * distance);
                var end = corner + (outgoing * distance);
                var isClockwise = (incoming.X * outgoing.Y) - (incoming.Y * outgoing.X) < 0;
                var direction = isClockwise
                    ? 1
                    : 0;
                segments.Add(new SvgPathSegment('L', [start.X, start.Y]));
                segments.Add(new SvgPathSegment('A', [usedRadius, usedRadius, 0, 0, direction, end.X, end.Y]));
                return;
            }
        }

        segments.Add(new SvgPathSegment('L', [corner.X, corner.Y]));
    }
}
