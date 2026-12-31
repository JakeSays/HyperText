// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Layout.Geometry;

// The area of one corner of a box. Its points go clockwise around the box, so all four corners need
// only one calculation.
internal readonly struct BoxCorner
{
    // Beyond these limits, nobody can see a difference to a sharp corner or to a missing rectangle.
    // Both numbers are powers of two, so that each is the exact inverse of the other.
    private const float Straight = 1024;
    private const float Notch = 1 / Straight;

    private const float Bevel = 1;

    // Where the corner begins on the first edge
    public Vector2 Start { get; }

    // Where both edges would meet
    public Vector2 Outer { get; }

    // Where the corner ends on the second edge
    public Vector2 End { get; }

    // The opposite point of the area, which is the center of a round corner
    public Vector2 Center { get; }

    public float Curvature { get; }

    public bool IsConcave => Curvature < Bevel;

    public bool IsStraight => Curvature >= Straight;

    public bool IsNotch => Curvature <= Notch;

    // Whether the corner is sharp, because one of its two radii is missing.
    public bool IsEmpty => Start == Outer || Outer == End;

    public PaintRect Bounds => new(
        MathF.Min(Start.X, End.X),
        MathF.Min(Start.Y, End.Y),
        MathF.Max(Start.X, End.X),
        MathF.Max(Start.Y, End.Y));

    // The place where the curve is halfway between both edges
    public Vector2 Middle => Map(new Vector2(FindMiddle(Curvature)));

    private Vector2 FirstSide => Outer - Start;

    private Vector2 SecondSide => End - Outer;

    private Vector2 ThirdSide => Center - End;

    public BoxCorner(Vector2 start, Vector2 outer, Vector2 end, Vector2 center, float curvature)
    {
        Start = start;
        Outer = outer;
        End = end;
        Center = center;
        Curvature = Math.Clamp(curvature, Notch, Straight);
    }

    // The four corners of a box in clockwise order, starting at the top left. These do not follow
    // the outside of the border.
    public static ImmutableArray<BoxCorner> CreateAll(PaintRect rect, CornerRadii radii, CornerCurves? curves)
    {
        return
        [
            Create(rect.TopLeft, new Vector2(radii.TopLeft.X, 0), new Vector2(0, radii.TopLeft.Y), curves?.TopLeft, true),
            Create(rect.TopRight, new Vector2(-radii.TopRight.X, 0), new Vector2(0, radii.TopRight.Y), curves?.TopRight, false),
            Create(rect.BottomRight, new Vector2(-radii.BottomRight.X, 0), new Vector2(0, -radii.BottomRight.Y), curves?.BottomRight, true),
            Create(rect.BottomLeft, new Vector2(radii.BottomLeft.X, 0), new Vector2(0, -radii.BottomLeft.Y), curves?.BottomLeft, false),
        ];
    }

    // The same line in the other direction
    public BoxCorner Reverse()
    {
        return new BoxCorner(End, Outer, Start, Center, Curvature);
    }

    // The area on the other side of the curve
    public BoxCorner Invert()
    {
        return new BoxCorner(Start, Center, End, Outer, 1 / Curvature);
    }

    // A place in the area. The vector (1, 1) is the outer point, and (0, 0) is the center.
    public Vector2 Map(Vector2 place)
    {
        return Center + (FirstSide * place.X) + ((Start - Center) * place.Y);
    }

    // The point that both ends of the curve point to
    public Vector2 FindControlPoint()
    {
        if (IsConcave)
        {
            return Invert().FindControlPoint();
        }

        return Curvature >= CornerCurves.Round
            ? Outer
            : Map(new Vector2((2 * FindMiddle(Curvature)) - 0.5f));
    }

    // Where the middle of the curve is on the way from the center to the outer point
    public static float FindMiddle(float curvature)
    {
        return MathF.Pow(0.5f, 1 / Math.Clamp(curvature, Notch, Straight));
    }

    // Moves and bends this corner so that it is at the same distance from another one along its
    // whole curve. The two distances are those of the edges.
    public BoxCorner AlignTo(BoxCorner origin, float startDistance, float endDistance)
    {
        if (origin.IsEmpty || (Start == origin.Start && Outer == origin.Outer && End == origin.End))
        {
            return this;
        }

        FindInsets(origin, startDistance, endDistance, out var startInset, out var endInset);
        var startRadius = origin.SecondSide.Length();
        var endRadius = origin.ThirdSide.Length();
        var parameter = MathF.Log2(origin.Curvature);
        FindNormals(origin, startInset, endInset, out var startNormal, out var endNormal);
        var across = Vector2.Normalize(origin.ThirdSide);
        var along = Vector2.Normalize(origin.SecondSide);
        var originalOuter = Outer - (across * endInset) - (along * startInset);
        var start = originalOuter + (across * endRadius) + (startNormal * startInset);
        var end = originalOuter + (along * startRadius) + (endNormal * endInset);
        var startTangent = new Vector2(-startNormal.Y, startNormal.X);
        var endTangent = new Vector2(-endNormal.Y, endNormal.X);
        if (parameter >= 0 && startInset < 0)
        {
            start = Lines.Cross(start, start - startTangent, Outer + across, Outer) ?? start;
        }

        if (parameter >= 0 && endInset < 0)
        {
            end = Lines.Cross(end, end + endTangent, Outer + along, Outer) ?? end;
        }

        if (parameter is <= -1 or >= 0)
        {
            var height = along * Vector2.Dot(end - start, along);
            return new BoxCorner(start, end - height, end, start + height, origin.Curvature);
        }

        // A slightly concave corner becomes a part of an ellipse whose ends have the same
        // direction.
        var corner = Lines.Cross(start, start - startTangent, end, end + endTangent) ?? start;
        return new BoxCorner(start, corner, end, start + (end - corner), CornerCurves.Round);
    }

    // The part of the box that this corner cuts off, or null if nothing is missing. The other
    // corner is that of the border, and the two distances are those between the edges of both.
    public PaintPath? FindMissingArea(BoxCorner origin, float startDistance, float endDistance)
    {
        var startRadius = origin.SecondSide.Length();
        var endRadius = origin.ThirdSide.Length();
        if (startRadius == 0 || endRadius == 0 || origin.IsStraight)
        {
            return null;
        }

        FindInsets(origin, startDistance, endDistance, out var startInset, out var endInset);
        var isConcave = origin.IsConcave;
        var difference = Math.Clamp(endInset - startInset, -startRadius, endRadius);
        if (origin.Curvature <= Bevel && (difference == -startRadius || difference == endRadius))
        {
            return null;
        }

        var aligned = AlignTo(origin, startDistance, endDistance);
        var across = Vector2.Normalize(origin.ThirdSide);
        var along = Vector2.Normalize(origin.SecondSide);
        var originalOuter = Outer - (across * endInset) - (along * startInset);
        var start = aligned.Start;
        var end = aligned.End;
        if (isConcave && startInset < 0)
        {
            var normal = Vector2.Normalize((aligned.Start - (originalOuter + (across * endRadius))) / startInset);
            start = Lines.Cross(aligned.Start, aligned.Start - new Vector2(-normal.Y, normal.X), Outer + across, Outer) ?? aligned.Start;
        }

        if (isConcave && endInset < 0)
        {
            var normal = Vector2.Normalize((aligned.End - (originalOuter + (along * startRadius))) / endInset);
            end = Lines.Cross(aligned.End, aligned.End + new Vector2(-normal.Y, normal.X), Outer + along, Outer) ?? aligned.End;
        }

        var hasLoop = isConcave && startInset < 0 && endInset < 0 && (-endInset >= startRadius || -startInset >= endRadius);
        var path = new PaintPathBuilder();
        path.MoveTo(start);
        if (hasLoop && Lines.CrossOnSegment(start, aligned.Start, end, aligned.End) is { } crossing)
        {
            path.LineTo(crossing);
        }
        else if (origin.IsNotch)
        {
            path.LineTo(aligned.Center);
        }
        else
        {
            aligned.AddTo(path);
        }

        path.LineTo(end);
        path.LineTo(Outer);
        path.Close();
        return path.Build();
    }

    // Continues a path with a line to the start of the corner, and with the corner itself.
    public void AddTo(PaintPathBuilder path)
    {
        if (IsConcave)
        {
            Invert().AddTo(path);
            return;
        }

        path.LineTo(Start);
        if (IsStraight || IsEmpty)
        {
            path.LineTo(Outer);
            path.LineTo(End);
            return;
        }

        switch (Curvature)
        {
            case Bevel:
                path.LineTo(End);
                break;
            case CornerCurves.Round:
                path.ArcTo(Outer, End);
                break;
            default:
                // Both halves of the curve look alike.
                FindHalfCurve(Curvature, out var first, out var second, out var middle);
                path.CurveTo(Map(first), Map(second), Map(middle));
                path.CurveTo(Map(new Vector2(second.Y, second.X)), Map(new Vector2(first.Y, first.X)), End);
                break;
        }
    }

    private static BoxCorner Create(Vector2 outer, Vector2 horizontal, Vector2 vertical, float? curvature, bool startsVertically)
    {
        var start = startsVertically
            ? vertical
            : horizontal;
        var end = startsVertically
            ? horizontal
            : vertical;
        return new BoxCorner(outer + start, outer, outer + end, outer + start + end, curvature ?? CornerCurves.Round);
    }

    // How far the ends of the curves are apart. If a border is wider than its radius, the inner
    // radius is zero, and the distance does not follow from it.
    private void FindInsets(BoxCorner origin, float startDistance, float endDistance, out float startInset, out float endInset)
    {
        var startRadius = SecondSide.Length();
        var endRadius = ThirdSide.Length();
        startInset = startDistance >= 0 && startRadius == 0
            ? startDistance
            : origin.SecondSide.Length() - startRadius;
        endInset = endDistance >= 0 && endRadius == 0
            ? endDistance
            : origin.ThirdSide.Length() - endRadius;
    }

    // The directions from both ends of the original curve to those of the new one
    private static void FindNormals(BoxCorner origin, float startInset, float endInset, out Vector2 startNormal, out Vector2 endNormal)
    {
        var startRadius = origin.SecondSide.Length();
        var endRadius = origin.ThirdSide.Length();
        var parameter = MathF.Log2(origin.Curvature);
        var convexMiddle = MathF.Pow(0.5f, 1 / MathF.Pow(2, MathF.Abs(parameter)));
        var middle = parameter < 0
            ? 1 - convexMiddle
            : convexMiddle;
        var control = Math.Clamp((middle / (MathF.Sqrt(2) - 1)) - (1 / MathF.Sqrt(2)), 0, 1);
        var startControl = control;
        var endControl = control;
        var difference = Math.Clamp(endInset - startInset, -startRadius, endRadius);
        if (difference != 0)
        {
            var root = MathF.Sqrt((startRadius * startRadius) + (endRadius * endRadius) - (difference * difference));
            var x = (endRadius * difference) + (startRadius * root);
            var y = (-startRadius * difference) + (endRadius * root);
            var bevelControl = startRadius * y / ((startRadius * y) + (endRadius * x));
            startControl = parameter < 0
                ? bevelControl * (2 * control)
                : 1 - ((1 - bevelControl) * (2 * (1 - control)));
            endControl = (2 * control) - startControl;
        }

        var start = Vector2.Normalize(new Vector2((1 - startControl) * startRadius, startControl * endRadius));
        var end = Vector2.Normalize(new Vector2(endControl * startRadius, (1 - endControl) * endRadius));
        var across = Vector2.Normalize(origin.ThirdSide);
        var along = Vector2.Normalize(origin.SecondSide);
        startNormal = (across * start.X) + (along * start.Y);
        endNormal = (across * end.X) + (along * end.Y);
    }

    // The numbers approximate the first half of a superellipse with one cubic curve. They come from
    // Chromium, which found them by optimization.
    private static void FindHalfCurve(float curvature, out Vector2 first, out Vector2 second, out Vector2 middle)
    {
        const float SlopeStart = 1.2430920942724248f;
        const float SlopeCenter = 2.010479023614843f;
        const float SlopeEnd = 0.9106507102917086f;
        const float SlopeSteepness = 2.9149468637949814f;
        const float Offset = 0.32922901179443753f;
        const float OffsetDecay = 0.2823023142212073f;
        const float OffsetExponent = 1.3473704261055421f;
        var parameter = MathF.Log2(curvature);
        var slope = SlopeStart + ((SlopeEnd - SlopeStart) * 0.5f * (1 + MathF.Tanh(SlopeSteepness * (parameter - SlopeCenter))));
        var lowest = 1 / (1 + MathF.Exp(slope * SlopeCenter));
        var logistic = 1 / (1 + MathF.Exp(-slope * (parameter - SlopeCenter)));
        var distance = Offset * MathF.Exp(-OffsetDecay * MathF.Pow(parameter, OffsetExponent));
        var half = FindMiddle(curvature);
        first = new Vector2((logistic - lowest) / (1 - lowest), 1);
        second = new Vector2(half - distance, half + distance);
        middle = new Vector2(half);
    }
}
