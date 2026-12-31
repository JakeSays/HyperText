// Copyright 2016 The Chromium Authors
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
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws the border of a box, or its outline. Most borders only need one step. All others consist of
// their four sides, and the corners between sides with different colors or styles are cut
// diagonally.
internal sealed class BorderPainter
{
    private readonly DisplayListBuilder _list;
    private readonly ComputedStyle _style;
    private readonly PhysicalRect _rect;
    private readonly BoxSides _sides;
    private readonly BleedAvoidance _bleedAvoidance;
    private readonly BorderEdge[] _edges;

    // The distance of the outside from the box. It is only positive for an outline.
    private readonly EdgeWidths _outerWidths;
    private readonly RoundedRect _outer;
    private readonly RoundedRect _inner;
    private readonly BoxSides _visibleSides;
    private readonly BorderEdge _firstEdge;
    private readonly bool _hasUniformStyle = true;
    private readonly bool _hasUniformWidth = true;
    private readonly bool _hasUniformColor = true;
    private readonly bool _hasTransparency;

    private BorderPainter(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalRect rect,
        BoxSides sides,
        BleedAvoidance bleedAvoidance,
        BorderEdge[] edges,
        RoundedRect outer,
        RoundedRect inner,
        EdgeWidths outerWidths)
    {
        _list = list;
        _style = style;
        _rect = rect;
        _sides = sides;
        _bleedAvoidance = bleedAvoidance;
        _outer = outer;
        _inner = inner;
        _outerWidths = outerWidths;
        _edges = edges;
        for (var i = 0; i < edges.Length; i++)
        {
            var edge = edges[i];
            if (!edge.IsVisible)
            {
                if (edge.IsPresentButInvisible)
                {
                    _hasUniformWidth = false;
                    _hasUniformColor = false;
                }

                continue;
            }

            _hasTransparency |= !edge.Color.IsOpaque;
            if (_visibleSides is BoxSides.None)
            {
                _firstEdge = edge;
            }

            _visibleSides |= GetFlag((BoxSide)i);
            _hasUniformStyle &= edge.LineStyle == _firstEdge.LineStyle;
            _hasUniformWidth &= edge.Width == _firstEdge.Width;
            _hasUniformColor &= edge.Color == _firstEdge.Color;
        }
    }

    // How a side ends where it meets another one
    private enum CornerCut : byte
    {
        None,

        // With soft edges, for sides with different colors
        Soft,

        // The edges must not be soft, because a line between equal colors would become visible.
        Hard,
    }

    public static void Draw(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalRect rect,
        BoxSides sides = BoxSides.All,
        BleedAvoidance bleedAvoidance = BleedAvoidance.None)
    {
        if (BorderPathPainter.Find(style, rect) is { } path)
        {
            path.Draw(list);
            return;
        }

        Draw(list, style, rect, sides, bleedAvoidance, BorderEdge.Create(style, sides));
    }

    // Draws the border as a mask, for a background that is only visible in its place. The colors of
    // the border do not matter.
    public static void DrawMask(DisplayListBuilder list, ComputedStyle style, PhysicalRect rect, BoxSides sides, BleedAvoidance bleedAvoidance)
    {
        if (BorderPathPainter.Find(style, rect) is { } path)
        {
            path.DrawMask(list);
            return;
        }

        Draw(list, style, rect, sides, bleedAvoidance, Array.ConvertAll(BorderEdge.Create(style, sides), static edge => edge.ToMask()));
    }

    private static void Draw(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalRect rect,
        BoxSides sides,
        BleedAvoidance bleedAvoidance,
        BorderEdge[] edges)
    {
        if (!Array.Exists(edges, static edge => edge.IsVisible))
        {
            return;
        }

        var outer = BorderShapes.GetBorder(style, rect, sides);
        var inner = BorderShapes.GetInnerBorder(style, rect, sides);
        for (var i = 0; i < edges.Length; i++)
        {
            var limit = (BoxSide)i is BoxSide.Top or BoxSide.Bottom
                ? outer.Rect.Height
                : outer.Rect.Width;
            edges[i] = edges[i].Limit((int)limit);
        }

        new BorderPainter(list, style, rect, sides, bleedAvoidance, edges, outer, inner, default).Draw();
    }

    // Draws the outline around a box. The distances are from the box to the inside of the outline.
    public static void DrawOutline(DisplayListBuilder list, ComputedStyle style, PhysicalRect rect, int width, EdgeWidths innerWidths)
    {
        var color = PaintColor.Create(style.Resolve(style.Border.OutlineColor));
        var edge = new BorderEdge(width, color, style.Border.OutlineStyle, true);
        var outerWidths = innerWidths + new EdgeWidths(width);
        var outer = BorderShapes.GetExpandedBorder(style, rect, outerWidths, BoxSides.All);
        var inner = BorderShapes.GetExpandedBorder(style, rect, innerWidths, BoxSides.All);
        new BorderPainter(list, style, rect, BoxSides.All, BleedAvoidance.None, [edge, edge, edge, edge], outer, inner, outerWidths).Draw();
    }

    private static BoxSides GetFlag(BoxSide side)
    {
        return (BoxSides)(1 << (int)side);
    }

    private void Draw()
    {
        if (_visibleSides is BoxSides.None || _outer.IsEmpty || DrawSimple())
        {
            return;
        }

        var isClipped = _outer.IsRounded;
        if (isClipped)
        {
            _list.Save();
            if (_bleedAvoidance is not BleedAvoidance.ClipOnly and not BleedAvoidance.ClipLayer)
            {
                _list.Clip(_outer);
            }

            if (_inner.IsRenderable)
            {
                _list.ClipOut(_inner);
            }
        }

        DrawGroups();
        if (isClipped)
        {
            _list.Restore();
        }
    }

    // Draws a border that is the same on all sides with one or two steps.
    private bool DrawSimple()
    {
        if (!_hasUniformColor || !_hasUniformStyle || !_inner.IsRenderable || !_inner.HasRoundCurves)
        {
            return false;
        }

        if (_visibleSides is BoxSides.All)
        {
            switch (_firstEdge.LineStyle)
            {
                case CssValueKeyword.Solid:
                    DrawRing(_outer, _inner);
                    return true;
                case CssValueKeyword.Double:
                    DrawRing(_outer, GetDoubleLineShape(true));
                    _list.FillRing(GetDoubleLineShape(false), _inner, _firstEdge.Color);
                    return true;
                default:
                    return false;
            }
        }

        if (_firstEdge.LineStyle is not CssValueKeyword.Solid || _outer.IsRounded || !_hasTransparency)
        {
            return false;
        }

        // Transparent sides must not overlap at the corners.
        var rect = _outer.Rect;
        var inner = rect.Expand(new EdgeWidths(
            GetVisibleWidth(BoxSide.Top),
            GetVisibleWidth(BoxSide.Right),
            GetVisibleWidth(BoxSide.Bottom),
            GetVisibleWidth(BoxSide.Left)) * -1);
        _list.FillRing(_outer, new RoundedRect(inner), _firstEdge.Color);
        return true;
    }

    private int GetVisibleWidth(BoxSide side)
    {
        var edge = _edges[(int)side];
        return edge.IsVisible
            ? edge.Width
            : 0;
    }

    private void DrawRing(RoundedRect outer, RoundedRect inner)
    {
        // If the clipping cuts the outside already, a second soft edge at the same place would be
        // too light.
        var usedOuter = _bleedAvoidance switch
        {
            BleedAvoidance.None or BleedAvoidance.ShrinkBackground => outer,
            BleedAvoidance.ClipOnly => new RoundedRect(outer.Rect),
            BleedAvoidance.ClipLayer => new RoundedRect(outer.Rect.Expand(1)),
            _ => throw new InvalidOperationException("The way to avoid bleeding is not defined."),
        };
        _list.FillRing(usedOuter, inner, _firstEdge.Color);
    }

    private RoundedRect GetDoubleLineShape(bool isOuter)
    {
        var widths = new EdgeWidths(
            _edges[(int)BoxSide.Top].GetDoubleLineWidth(isOuter),
            _edges[(int)BoxSide.Right].GetDoubleLineWidth(isOuter),
            _edges[(int)BoxSide.Bottom].GetDoubleLineWidth(isOuter),
            _edges[(int)BoxSide.Left].GetDoubleLineWidth(isOuter));
        return GetShapeInside(widths);
    }

    // The shape in the middle of the border, rounded to the outside
    private RoundedRect GetCenterShape()
    {
        var widths = new EdgeWidths(
            _edges[(int)BoxSide.Top].UsedWidth / 2,
            _edges[(int)BoxSide.Right].UsedWidth / 2,
            _edges[(int)BoxSide.Bottom].UsedWidth / 2,
            _edges[(int)BoxSide.Left].UsedWidth / 2);
        return GetShapeInside(widths);
    }

    private RoundedRect GetShapeInside(EdgeWidths widths)
    {
        return BorderShapes.GetExpandedBorder(_style, _rect, _outerWidths - widths, _sides);
    }

    // Sides with the same opacity are drawn together with opaque colors, so that they can overlap
    // at the corners. Sides that are less opaque come first, inside of the layers of the others.
    private void DrawGroups()
    {
        var sides = new List<BoxSide>(_edges.Length);
        for (var side = BoxSide.Top; (int)side < _edges.Length; side++)
        {
            if (_edges[(int)side].IsVisible)
            {
                sides.Add(side);
            }
        }

        sides.Sort(CompareSides);
        var groups = new List<(float Alpha, List<BoxSide> Sides)>(1);
        foreach (var side in sides)
        {
            var alpha = _edges[(int)side].Color.Alpha;
            if (groups.Count == 0 || groups[^1].Alpha != alpha)
            {
                groups.Add((alpha, new List<BoxSide>(sides.Count)));
            }

            groups[^1].Sides.Add(side);
        }

        DrawGroup(groups, 0, 1);
    }

    private int CompareSides(BoxSide first, BoxSide second)
    {
        var firstEdge = _edges[(int)first];
        var secondEdge = _edges[(int)second];
        var order = secondEdge.Color.Alpha.CompareTo(firstEdge.Color.Alpha);
        if (order == 0)
        {
            order = GetStyleOrder(firstEdge.LineStyle).CompareTo(GetStyleOrder(secondEdge.LineStyle));
        }

        return order == 0
            ? GetSideOrder(first).CompareTo(GetSideOrder(second))
            : order;
    }

    // Returns the sides that are complete.
    private BoxSides DrawGroup(List<(float Alpha, List<BoxSide> Sides)> groups, int index, float layerOpacity)
    {
        if (index >= groups.Count)
        {
            // The others are not visible, so nothing will cover their corners.
            return BoxSides.All & ~_visibleSides;
        }

        var (alpha, sides) = groups[index];
        var paintAlpha = alpha / layerOpacity;
        var hasNeighbors = sides.Exists(static side => side is BoxSide.Top or BoxSide.Bottom)
            && sides.Exists(static side => side is BoxSide.Left or BoxSide.Right);
        var needsLayer = alpha != 1 && (hasNeighbors || index + 1 < groups.Count);
        if (needsLayer)
        {
            _list.BeginLayer(alpha / layerOpacity);
            layerOpacity = alpha;
            paintAlpha = 1;
        }

        var completeSides = DrawGroup(groups, index + 1, layerOpacity);
        foreach (var side in sides)
        {
            DrawSide(side, _edges[(int)side].Color.WithAlpha(paintAlpha), completeSides);
            completeSides |= GetFlag(side);
        }

        if (needsLayer)
        {
            _list.Restore();
        }

        return completeSides;
    }

    // Solid sides are last, because they can cover the ends of the others.
    private static int GetStyleOrder(CssValueKeyword lineStyle)
    {
        return lineStyle switch
        {
            CssValueKeyword.Dotted or CssValueKeyword.Dashed or CssValueKeyword.Double => 1,
            CssValueKeyword.Inset or CssValueKeyword.Groove or CssValueKeyword.Outset or CssValueKeyword.Ridge => 2,
            CssValueKeyword.Solid => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The border style is not visible."),
        };
    }

    private static int GetSideOrder(BoxSide side)
    {
        return side switch
        {
            BoxSide.Top => 0,
            BoxSide.Bottom => 1,
            BoxSide.Right => 2,
            BoxSide.Left => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    private void DrawSide(BoxSide side, PaintColor color, BoxSides completeSides)
    {
        var edge = _edges[(int)side];
        var isHorizontal = side is BoxSide.Top or BoxSide.Bottom;
        var firstNeighbor = isHorizontal
            ? BoxSide.Left
            : BoxSide.Top;
        var secondNeighbor = isHorizontal
            ? BoxSide.Right
            : BoxSide.Bottom;
        if (IsCurved(side, edge.LineStyle))
        {
            _list.Save();
            ClipSide(side, FindCurvedCut(side, firstNeighbor), FindCurvedCut(side, secondNeighbor));
            if (!_inner.IsRenderable)
            {
                _list.ClipOut(AdjustInnerShape(side));
            }

            var thickness = Math.Max(edge.Width, Math.Max(_edges[(int)firstNeighbor].Width, _edges[(int)secondNeighbor].Width));
            DrawCurvedSide(side, color, edge, thickness);
            _list.Restore();
            return;
        }

        var firstCut = FindCut(side, firstNeighbor, completeSides);
        var secondCut = FindCut(side, secondNeighbor, completeSides);
        var isDashed = edge.LineStyle is CssValueKeyword.Dotted or CssValueKeyword.Dashed;
        var isClipped = firstCut is CornerCut.Hard
            || secondCut is CornerCut.Hard
            || (isDashed && (firstCut is not CornerCut.None || secondCut is not CornerCut.None));
        if (isClipped)
        {
            _list.Save();
            ClipSide(side, firstCut, secondCut);
            firstCut = CornerCut.None;
            secondCut = CornerCut.None;
        }

        var rect = _outer.Rect;
        var left = (int)rect.Left;
        var top = (int)rect.Top;
        var right = (int)rect.Right;
        var bottom = (int)rect.Bottom;
        switch (side)
        {
            case BoxSide.Top:
                bottom = top + edge.Width;
                break;
            case BoxSide.Right:
                left = right - edge.Width;
                break;
            case BoxSide.Bottom:
                top = bottom - edge.Width;
                break;
            case BoxSide.Left:
                right = left + edge.Width;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined.");
        }

        var firstWidth = firstCut is CornerCut.None
            ? 0
            : _edges[(int)firstNeighbor].Width;
        var secondWidth = secondCut is CornerCut.None
            ? 0
            : _edges[(int)secondNeighbor].Width;
        BorderLines.Draw(_list, left, top, right, bottom, side, color, edge.LineStyle, firstWidth, secondWidth);
        if (isClipped)
        {
            _list.Restore();
        }
    }

    // The edge between two sides with the same color must not be visible.
    private CornerCut FindCurvedCut(BoxSide side, BoxSide neighbor)
    {
        return HasSameColorAtCorner(side, neighbor)
            ? CornerCut.Hard
            : CornerCut.Soft;
    }

    private bool IsCurved(BoxSide side, CssValueKeyword lineStyle)
    {
        if (!_outer.IsRounded)
        {
            return false;
        }

        var hasInnerDetail = lineStyle is CssValueKeyword.Groove or CssValueKeyword.Ridge or CssValueKeyword.Double;
        var radii = _inner.Radii;
        var isInnerEdgeCurved = side switch
        {
            BoxSide.Top => radii.TopLeft != Vector2.Zero || radii.TopRight != Vector2.Zero,
            BoxSide.Right => radii.TopRight != Vector2.Zero || radii.BottomRight != Vector2.Zero,
            BoxSide.Bottom => radii.BottomRight != Vector2.Zero || radii.BottomLeft != Vector2.Zero,
            BoxSide.Left => radii.BottomLeft != Vector2.Zero || radii.TopLeft != Vector2.Zero,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
        return hasInnerDetail || isInnerEdgeCurved || !_inner.HasRoundCurves;
    }

    private CornerCut FindCut(BoxSide side, BoxSide neighbor, BoxSides completeSides)
    {
        var neighborEdge = _edges[(int)neighbor];
        var willBeCovered = !completeSides.HasFlag(GetFlag(neighbor))
            && neighborEdge.LineStyle is not CssValueKeyword.Dotted and not CssValueKeyword.Dashed and not CssValueKeyword.Double;
        if (neighborEdge.UsedWidth == 0 || willBeCovered)
        {
            return CornerCut.None;
        }

        if (!HasSameColorAtCorner(side, neighbor))
        {
            return CornerCut.Soft;
        }

        // Equal sides can overlap, except if their details would not fit together.
        var lineStyle = _edges[(int)side].LineStyle;
        var needsCut = lineStyle != neighborEdge.LineStyle
            || lineStyle is CssValueKeyword.Double or CssValueKeyword.Groove or CssValueKeyword.Ridge
            || HasDifferentShades(lineStyle, side, neighbor);
        return needsCut
            ? CornerCut.Hard
            : CornerCut.None;
    }

    private bool HasSameColorAtCorner(BoxSide side, BoxSide neighbor)
    {
        var edge = _edges[(int)side];
        var neighborEdge = _edges[(int)neighbor];
        return neighborEdge.IsVisible && edge.Color == neighborEdge.Color && !HasDifferentShades(edge.LineStyle, side, neighbor);
    }

    // The sides at the top and the left have the same light, and those at the bottom and the right.
    private static bool HasDifferentShades(CssValueKeyword lineStyle, BoxSide side, BoxSide neighbor)
    {
        return lineStyle is CssValueKeyword.Inset or CssValueKeyword.Groove or CssValueKeyword.Ridge or CssValueKeyword.Outset
            && side is BoxSide.Top or BoxSide.Left != neighbor is BoxSide.Top or BoxSide.Left;
    }

    private void DrawCurvedSide(BoxSide side, PaintColor color, BorderEdge edge, int thickness)
    {
        var rect = _outer.Rect;
        switch (edge.LineStyle)
        {
            case CssValueKeyword.Dotted:
                DrawCurvedDashes(color, edge.Width, thickness, true);
                break;
            case CssValueKeyword.Dashed:
                DrawCurvedDashes(color, edge.Width, thickness, false);
                break;
            case CssValueKeyword.Double:
                _list.Save();
                _list.Clip(GetDoubleLineShape(false));
                _list.Fill(rect, color);
                _list.Restore();
                _list.Save();
                _list.ClipOut(GetDoubleLineShape(true));
                _list.Fill(rect, color);
                _list.Restore();
                break;
            case CssValueKeyword.Ridge:
            case CssValueKeyword.Groove:
                var outerStyle = edge.LineStyle is CssValueKeyword.Groove
                    ? CssValueKeyword.Inset
                    : CssValueKeyword.Outset;
                var isDark = BorderLines.IsDark(side, outerStyle);
                _list.Fill(rect, BorderLines.Shade(color, isDark));
                _list.Save();
                _list.Clip(GetCenterShape());
                _list.Fill(rect, BorderLines.Shade(color, !isDark));
                _list.Restore();
                break;
            case CssValueKeyword.Inset:
            case CssValueKeyword.Outset:
                _list.Fill(rect, BorderLines.Shade(color, BorderLines.IsDark(side, edge.LineStyle)));
                break;
            case CssValueKeyword.Solid:
                _list.Fill(rect, color);
                break;
            default:
                throw new InvalidOperationException("The border style is not visible.");
        }
    }

    private void DrawCurvedDashes(PaintColor color, int width, int thickness, bool isDotted)
    {
        // The line is wider than necessary, because the clipping cuts it. This makes the edges
        // smooth.
        const float ExtraWidth = 2.2f;
        var shape = GetCenterShape();
        var dashes = DashPattern.Create(width, isDotted, (int)MeasureOutline(shape), true);
        var lineWidth = DashPattern.HasRoundDots(width, isDotted)
            ? width
            : thickness * ExtraWidth;
        _list.DrawOutline(shape, lineWidth, dashes, color);
    }

    // The length of the line around a shape. The formula of Ramanujan is exact enough for the
    // corners.
    private static float MeasureOutline(RoundedRect shape)
    {
        if (shape.NeedsPath)
        {
            return new PathMeasure(shape.CreatePath()).Length;
        }

        var length = 2 * (shape.Rect.Width + shape.Rect.Height);
        foreach (var radius in (ReadOnlySpan<Vector2>)[shape.Radii.TopLeft, shape.Radii.TopRight, shape.Radii.BottomRight, shape.Radii.BottomLeft])
        {
            var sum = radius.X + radius.Y;
            var root = MathF.Sqrt(((3 * radius.X) + radius.Y) * (radius.X + (3 * radius.Y)));
            length += (MathF.PI * ((3 * sum) - root) / 4) - sum;
        }

        return length;
    }

    // Limits the next steps to one side and its half of the two corners. The points are in
    // clockwise order, from the outside of the first corner to its inside, then to the inside of
    // the second corner, and to its outside.
    private void ClipSide(BoxSide side, CornerCut firstCut, CornerCut secondCut)
    {
        if (_outer is { IsRounded: true, Curves: { IsRoundOrFuller: false } curves })
        {
            new CurvedSideClipper(_list, _outer, _inner, curves).Clip(side, firstCut is CornerCut.Soft, secondCut is CornerCut.Soft, NeedsCuts(side));
            return;
        }

        const float Extension = 0.1f;
        Vector2[] outerPoints = [_outer.Rect.TopLeft, _outer.Rect.TopRight, _outer.Rect.BottomRight, _outer.Rect.BottomLeft];
        Vector2[] innerPoints = [_inner.Rect.TopLeft, _inner.Rect.TopRight, _inner.Rect.BottomRight, _inner.Rect.BottomLeft];
        Vector2[] radii = [_inner.Radii.TopLeft, _inner.Radii.TopRight, _inner.Radii.BottomRight, _inner.Radii.BottomLeft];
        Vector2[] directions = [Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY];
        var first = (int)side;
        var second = (first + 1) % 4;
        var third = (first + 2) % 4;
        var fourth = (first + 3) % 4;
        var along = directions[first];
        var inward = directions[second];
        var outerStart = outerPoints[first];
        var innerStart = innerPoints[first];
        var innerEnd = innerPoints[second];
        var outerEnd = outerPoints[second];
        var depth = Vector2.Dot(innerStart - outerStart, inward);
        Vector2[]? pentagon = null;

        // For the bottom and the left side, the neighbors are in the opposite order.
        if (side is BoxSide.Top or BoxSide.Right)
        {
            MoveStart();
            MoveEnd();
        }
        else
        {
            (firstCut, secondCut) = (secondCut, firstCut);
            MoveEnd();
            MoveStart();
        }

        if (firstCut == secondCut)
        {
            var points = pentagon is not null && !_inner.IsRenderable
                ? pentagon
                : [outerStart, innerStart, innerEnd, outerEnd];
            _list.ClipPolygon(points, firstCut is CornerCut.Soft);
            return;
        }

        // The edges of the two cuts are different, so each one needs a clipping of its own.
        var extension = along * -Extension;
        var boundStart = outerStart + (inward * depth);
        var boundEnd = outerEnd + (inward * depth);
        if (firstCut is not CornerCut.None)
        {
            var corner = Intersect(outerStart, innerStart, boundStart, boundEnd, default);
            _list.ClipPolygon([outerStart + extension, corner + extension, boundEnd, outerEnd], firstCut is CornerCut.Soft);
        }

        if (secondCut is not CornerCut.None)
        {
            var corner = Intersect(innerEnd, outerEnd, boundStart, boundEnd, default);
            _list.ClipPolygon([outerStart, boundStart, corner - extension, outerEnd - extension], secondCut is CornerCut.Soft);
        }

        return;

        // If the inside of the corner is round, the point moves farther inside, so that the whole
        // half of the corner is visible.
        void MoveStart()
        {
            var radius = radii[first];
            if (radius == Vector2.Zero)
            {
                return;
            }

            innerStart = Intersect(outerStart, innerStart, innerStart + (radius * Vector2.Abs(along) * along), innerStart + (radius * Vector2.Abs(inward) * inward), innerStart);
            depth = MathF.Max(depth, Vector2.Dot(innerStart - outerStart, inward));
            if (Vector2.Dot(innerStart - innerPoints[third], inward) > 0)
            {
                innerStart = Intersect(outerStart, innerStart, innerPoints[fourth], innerPoints[third], innerStart);
            }

            if (Vector2.Dot(innerStart - innerPoints[third], along) > 0)
            {
                innerStart = Intersect(outerStart, innerStart, innerPoints[second], innerPoints[third], innerStart);
            }

            var distance = innerEnd - innerStart;
            if (Vector2.Dot(distance, inward) < 0 && Vector2.Dot(distance, along) > 0)
            {
                pentagon = [outerStart, innerStart, innerStart + (along * Vector2.Dot(distance, along)), innerEnd, outerEnd];
            }
        }

        void MoveEnd()
        {
            var radius = radii[second];
            if (radius == Vector2.Zero)
            {
                return;
            }

            innerEnd = Intersect(outerEnd, innerEnd, innerEnd - (radius * Vector2.Abs(along) * along), innerEnd + (radius * Vector2.Abs(inward) * inward), innerEnd);
            depth = MathF.Max(depth, Vector2.Dot(innerEnd - outerEnd, inward));
            if (Vector2.Dot(innerEnd - innerPoints[fourth], inward) > 0)
            {
                innerEnd = Intersect(outerEnd, innerEnd, innerPoints[fourth], innerPoints[third], innerEnd);
            }

            if (Vector2.Dot(innerEnd - innerPoints[fourth], along) < 0)
            {
                innerEnd = Intersect(outerEnd, innerEnd, innerPoints[first], innerPoints[fourth], innerEnd);
            }

            var distance = innerEnd - innerStart;
            if (Vector2.Dot(distance, inward) > 0 && Vector2.Dot(distance, along) > 0)
            {
                pentagon = [outerStart, innerStart, innerStart + (inward * Vector2.Dot(distance, inward)), innerEnd, outerEnd];
            }
        }
    }

    // Whether the corners between this side and its neighbors have to be cut diagonally.
    private bool NeedsCuts(BoxSide side)
    {
        return !_hasUniformColor || !_hasUniformStyle || _edges[(int)side].LineStyle is CssValueKeyword.Groove or CssValueKeyword.Ridge;
    }

    // The point where two lines cross, or the given point if they are parallel.
    private static Vector2 Intersect(Vector2 firstStart, Vector2 firstEnd, Vector2 secondStart, Vector2 secondEnd, Vector2 parallelResult)
    {
        var first = firstEnd - firstStart;
        var second = secondEnd - secondStart;
        var determinant = (first.X * second.Y) - (first.Y * second.X);
        if (determinant == 0)
        {
            return parallelResult;
        }

        var distance = secondStart - firstStart;
        var position = ((distance.X * second.Y) - (distance.Y * second.X)) / determinant;
        return firstStart + (first * position);
    }

    // If the round corners at the inside do not fit beside each other, the shape grows toward the
    // corner that is not round.
    private RoundedRect AdjustInnerShape(BoxSide side)
    {
        const float Tolerance = 0.1f;
        if (_inner.Curves is { IsRoundOrFuller: false })
        {
            return _inner;
        }

        var rect = _inner.Rect;
        var radii = _inner.Radii;
        var left = rect.Left;
        var top = rect.Top;
        var right = rect.Right;
        var bottom = rect.Bottom;
        if (side is BoxSide.Top or BoxSide.Bottom)
        {
            var isTop = side is BoxSide.Top;
            var leftRadius = isTop
                ? radii.TopLeft
                : radii.BottomLeft;
            var rightRadius = isTop
                ? radii.TopRight
                : radii.BottomRight;
            var overshoot = leftRadius.X + rightRadius.X - rect.Width;
            if (overshoot > Tolerance)
            {
                left -= leftRadius.X == 0
                    ? overshoot
                    : 0;
                right += leftRadius.X == 0
                    ? 0
                    : overshoot;
            }

            var height = MathF.Max(rect.Height, MathF.Max(leftRadius.Y, rightRadius.Y));
            return isTop
                ? Create(new PaintRect(left, top, right, top + height), new CornerRadii(leftRadius, rightRadius, default, default))
                : Create(new PaintRect(left, bottom - height, right, bottom), new CornerRadii(default, default, rightRadius, leftRadius));
        }

        var isLeft = side is BoxSide.Left;
        var topRadius = isLeft
            ? radii.TopLeft
            : radii.TopRight;
        var bottomRadius = isLeft
            ? radii.BottomLeft
            : radii.BottomRight;
        var verticalOvershoot = topRadius.Y + bottomRadius.Y - rect.Height;
        if (verticalOvershoot > Tolerance)
        {
            top -= topRadius.Y == 0
                ? verticalOvershoot
                : 0;
            bottom += topRadius.Y == 0
                ? 0
                : verticalOvershoot;
        }

        var width = MathF.Max(rect.Width, MathF.Max(topRadius.X, bottomRadius.X));
        return isLeft
            ? Create(new PaintRect(left, top, left + width, bottom), new CornerRadii(topRadius, default, default, bottomRadius))
            : Create(new PaintRect(right - width, top, right, bottom), new CornerRadii(default, topRadius, bottomRadius, default));

        // The shape does not follow the outside of the border anymore.
        RoundedRect Create(PaintRect shapeRect, CornerRadii shapeRadii)
        {
            return new RoundedRect(shapeRect, shapeRadii, _inner.Curves?.WithOrigin(shapeRect, shapeRadii));
        }
    }
}
