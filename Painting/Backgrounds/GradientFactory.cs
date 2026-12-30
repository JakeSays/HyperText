// Copyright 2008 Apple Inc.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Backgrounds;

// Creates the gradient for an area of a certain size.
internal static class GradientFactory
{
    private const float FullCircle = 360;
    private const float RightAngle = 90;

    public static PaintFill Create(CssGradientValue gradient, ComputedStyle style, Vector2 size)
    {
        return gradient switch
        {
            CssLinearGradientValue linear => CreateLinear(linear, style, size),
            CssRadialGradientValue radial => CreateRadial(radial, style, size),
            CssConicGradientValue conic => CreateConic(conic, style, size),
            CssPointGradientValue point => CreateOld(point, style, size),
            _ => throw new ArgumentException("The kind of gradient is not defined.", nameof(gradient)),
        };
    }

    private static PaintFill CreateLinear(CssLinearGradientValue gradient, ComputedStyle style, Vector2 size)
    {
        var line = FindLine(gradient, size);
        var start = line.Start;
        var end = line.End;
        var stops = GradientStops.Create(gradient, style, Vector2.Distance(start, end));
        if (stops.Normalize() is not { } normalizedStops)
        {
            return gradient.IsRepeating
                ? new SolidFill(stops.LastColor)
                : new LinearGradientFill(start, end, stops.CreateHardEdge(stops.First), GradientSpread.Pad);
        }

        var direction = end - start;
        return new LinearGradientFill(start + (direction * stops.First), start + (direction * stops.Last), normalizedStops, FindSpread(gradient));
    }

    private static GradientSpread FindSpread(CssGradientValue gradient)
    {
        return gradient.IsRepeating
            ? GradientSpread.Repeat
            : GradientSpread.Pad;
    }

    private static GradientLine FindLine(CssLinearGradientValue gradient, Vector2 size)
    {
        if (gradient.Angle is { } angle)
        {
            var degrees = FindDegrees(angle);
            if (gradient.IsPrefixed)
            {
                degrees = RightAngle - degrees;
            }

            return FindLine(degrees, size);
        }

        var horizontal = gradient.HorizontalSide?.Keyword;
        var vertical = gradient.VerticalSide?.Keyword;
        if (gradient.IsPrefixed)
        {
            // The old function tells where the gradient starts.
            var start = Vector2.Zero;
            if (horizontal is CssValueKeyword.Right)
            {
                start.X = size.X;
            }

            if (vertical is CssValueKeyword.Bottom)
            {
                start.Y = size.Y;
            }

            var end = size - start;
            if (horizontal is null)
            {
                end.X = start.X;
            }
            else if (vertical is null)
            {
                end.Y = start.Y;
            }

            return new GradientLine(start, end);
        }

        if (horizontal is not null && vertical is not null)
        {
            // The line in the middle goes through the other two corners.
            var slope = MathF.Atan2(size.Y, size.X) * (FullCircle / 2) / MathF.PI;
            var degrees = (horizontal, vertical) switch
            {
                (CssValueKeyword.Right, CssValueKeyword.Top) => slope,
                (CssValueKeyword.Right, CssValueKeyword.Bottom) => (2 * RightAngle) - slope,
                (CssValueKeyword.Left, CssValueKeyword.Bottom) => (2 * RightAngle) + slope,
                (CssValueKeyword.Left, CssValueKeyword.Top) => FullCircle - slope,
                _ => throw new InvalidOperationException("The corner is not defined."),
            };
            return FindLine(degrees, size);
        }

        // The default direction is that to the bottom.
        var sideDegrees = (horizontal, vertical) switch
        {
            (CssValueKeyword.Right, _) => RightAngle,
            (CssValueKeyword.Left, _) => 3 * RightAngle,
            (_, CssValueKeyword.Top) => 0,
            _ => 2 * RightAngle,
        };
        return FindLine(sideDegrees, size);
    }

    // The line goes through the center. Its ends are placed so that the colors at the corners are the first and the last one.
    private static GradientLine FindLine(float degrees, Vector2 size)
    {
        var angle = degrees % FullCircle;
        if (angle < 0)
        {
            angle += FullCircle;
        }

        switch (angle)
        {
            case 0:
                return new GradientLine(new Vector2(0, size.Y), Vector2.Zero);
            case RightAngle:
                return new GradientLine(Vector2.Zero, new Vector2(size.X, 0));
            case 2 * RightAngle:
                return new GradientLine(Vector2.Zero, new Vector2(0, size.Y));
            case 3 * RightAngle:
                return new GradientLine(new Vector2(size.X, 0), Vector2.Zero);
            default:
                break;
        }

        var slope = MathF.Tan((RightAngle - angle) * MathF.PI / (FullCircle / 2));
        var perpendicularSlope = -1 / slope;
        var half = size / 2;
        var corner = half;
        if (angle > 2 * RightAngle)
        {
            corner.X = -half.X;
        }

        if (angle is > RightAngle and < 3 * RightAngle)
        {
            corner.Y = -half.Y;
        }

        var constant = corner.Y - (perpendicularSlope * corner.X);
        var endX = constant / (slope - perpendicularSlope);
        var endY = (perpendicularSlope * endX) + constant;
        return new GradientLine(new Vector2(half.X - endX, half.Y + endY), new Vector2(half.X + endX, half.Y - endY));
    }

    private static PaintFill CreateRadial(CssRadialGradientValue gradient, ComputedStyle style, Vector2 size)
    {
        var center = FindCenter(gradient.CenterX, gradient.CenterY, size);
        var radii = FindRadii(gradient, center, size);
        var stops = GradientStops.Create(gradient, style, radii.X);
        if (radii.X <= 0 || radii.Y <= 0)
        {
            return new SolidFill(stops.LastColor);
        }

        if (!gradient.IsRepeating)
        {
            stops.CutNegativePositions();
        }

        var start = radii.X * stops.First;
        var end = radii.X * stops.Last;
        if (stops.Normalize() is not { } normalizedStops)
        {
            return gradient.IsRepeating || end <= 0
                ? new SolidFill(stops.LastColor)
                : new RadialGradientFill(center, 0, center, end, radii.X / radii.Y, stops.CreateHardEdge(1), GradientSpread.Pad);
        }

        if (start < 0)
        {
            // A repeated gradient looks the same if it is moved by its own length.
            var span = end - start;
            var shift = span * MathF.Ceiling(-start / span);
            start += shift;
            end += shift;
        }

        return new RadialGradientFill(center, start, center, end, radii.X / radii.Y, normalizedStops, FindSpread(gradient));
    }

    private static Vector2 FindRadii(CssRadialGradientValue gradient, Vector2 center, Vector2 size)
    {
        if (gradient.HorizontalSize is { } horizontal)
        {
            var radius = StyleLength.Create(horizontal).ToSingle(size.X);
            return gradient.VerticalSize is { } vertical
                ? new Vector2(radius, StyleLength.Create(vertical).ToSingle(size.Y))
                : new Vector2(radius);
        }

        var isCircle = gradient.Shape is { Keyword: CssValueKeyword.Circle };
        return gradient.Extent?.Keyword switch
        {
            CssValueKeyword.ClosestSide or CssValueKeyword.Contain => FindSideRadii(center, size, isCircle, true),
            CssValueKeyword.FarthestSide => FindSideRadii(center, size, isCircle, false),
            CssValueKeyword.ClosestCorner => FindCornerRadii(center, size, isCircle, true),
            CssValueKeyword.FarthestCorner or CssValueKeyword.Cover or null => FindCornerRadii(center, size, isCircle, false),
            _ => throw new InvalidOperationException("The extent of the gradient is not defined."),
        };
    }

    private static Vector2 FindSideRadii(Vector2 center, Vector2 size, bool isCircle, bool isClosest)
    {
        var start = Vector2.Abs(center);
        var end = Vector2.Abs(center - size);
        var distance = isClosest
            ? Vector2.Min(start, end)
            : Vector2.Max(start, end);
        if (!isCircle)
        {
            return distance;
        }

        var radius = isClosest
            ? MathF.Min(distance.X, distance.Y)
            : MathF.Max(distance.X, distance.Y);
        return new Vector2(radius);
    }

    private static Vector2 FindCornerRadii(Vector2 center, Vector2 size, bool isCircle, bool isClosest)
    {
        var corner = Vector2.Zero;
        var distance = Vector2.Distance(center, corner);
        foreach (var other in (ReadOnlySpan<Vector2>)[new(size.X, 0), size, new(0, size.Y)])
        {
            var otherDistance = Vector2.Distance(center, other);
            var isBetter = isClosest
                ? otherDistance < distance
                : otherDistance > distance;
            if (isBetter)
            {
                corner = other;
                distance = otherDistance;
            }
        }

        if (isCircle)
        {
            return new Vector2(distance);
        }

        // The ellipse has the shape of the one that touches the sides, and goes through the corner.
        var side = FindSideRadii(center, size, false, isClosest);
        if (side.X <= 0 || side.Y <= 0)
        {
            return Vector2.Zero;
        }

        var ratio = side.X / side.Y;
        var offset = corner - center;
        var radius = MathF.Sqrt((offset.X * offset.X) + (offset.Y * offset.Y * ratio * ratio));
        return new Vector2(radius, radius / ratio);
    }

    private static PaintFill CreateConic(CssConicGradientValue gradient, ComputedStyle style, Vector2 size)
    {
        var center = FindCenter(gradient.CenterX, gradient.CenterY, size);
        var rotation = gradient.Angle is { } angle
            ? FindDegrees(angle)
            : 0;
        var stops = GradientStops.Create(gradient, style, FullCircle);
        if (!gradient.IsRepeating)
        {
            // Skia extends the first and the last color itself.
            var isInside = stops.First >= 0 && stops.Last <= 1;
            if (isInside)
            {
                return new ConicGradientFill(center, rotation, 0, FullCircle, stops.ToArray(), GradientSpread.Pad);
            }
        }

        if (stops.Normalize() is { } normalizedStops)
        {
            return new ConicGradientFill(
                center,
                rotation,
                stops.First * FullCircle,
                stops.Last * FullCircle,
                normalizedStops,
                FindSpread(gradient));
        }

        return gradient.IsRepeating
            ? new SolidFill(stops.LastColor)
            : new ConicGradientFill(center, rotation, 0, FullCircle, stops.CreateHardEdge(stops.First), GradientSpread.Pad);
    }

    private static PaintFill CreateOld(CssPointGradientValue gradient, ComputedStyle style, Vector2 size)
    {
        var start = new Vector2(FindOldPosition(gradient.StartX, size.X), FindOldPosition(gradient.StartY, size.Y));
        var end = new Vector2(FindOldPosition(gradient.EndX, size.X), FindOldPosition(gradient.EndY, size.Y));
        var stops = GradientStops.Create(gradient, style, 1).ToArray();
        return gradient.StartRadius is null || gradient.EndRadius is null
            ? new LinearGradientFill(start, end, stops, GradientSpread.Pad)
            : new RadialGradientFill(
                start,
                FindOldPosition(gradient.StartRadius, size.X),
                end,
                FindOldPosition(gradient.EndRadius, size.X),
                1,
                stops,
                GradientSpread.Pad);
    }

    private static float FindOldPosition(CssValue value, float size)
    {
        return value is CssKeywordValue { Keyword: var keyword }
            ? keyword switch
            {
                CssValueKeyword.Left or CssValueKeyword.Top => 0,
                CssValueKeyword.Center => size / 2,
                CssValueKeyword.Right or CssValueKeyword.Bottom => size,
                _ => throw new ArgumentException("The word is not a position.", nameof(value)),
            }
            : StyleLength.Create(value).ToSingle(size);
    }

    private static Vector2 FindCenter(CssValue? x, CssValue? y, Vector2 size)
    {
        return x is null || y is null
            ? size / 2
            : new Vector2(FindPosition(x, size.X), FindPosition(y, size.Y));

        static float FindPosition(CssValue value, float size)
        {
            return StyleLength.Create(PositionValues.ConvertAxis(value)).ToSingle(size);
        }
    }

    private static float FindDegrees(CssValue angle)
    {
        return angle switch
        {
            CssNumericValue number => (float)(number.Number * CssUnits.GetCanonicalFactor(number.Unit)),
            CssMathValue calculation => (float)(calculation.FindKnownNumber() ?? 0),
            _ => 0,
        };
    }
}
