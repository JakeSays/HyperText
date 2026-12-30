// Copyright (C) 1999 Antti Koivisto (koivisto@kde.org)
// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using System.Text;
using HyperText.Css;
using HyperText.Css.Shapes;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Addresses;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Boxes;
using HyperText.Painting.Effects;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Layers;

// The path of the property "offset-path", and the place of an element on it
internal sealed class MotionPath
{
    private const float QuarterTurn = 90;
    private const float HalfTurn = 180;

    private readonly ComputedStyle _style;
    private readonly CssValue _shape;
    private readonly CssValueKeyword _referenceBox;

    // The element with the path, or null for a pseudo-element
    private readonly Element? _element;

    // The box around the element that shapes relate to, or null for an element of an SVG image
    private readonly BoxFragment? _container;

    // The place of the element in this box
    private readonly PhysicalOffset _offset;

    // The width or the height of the element
    private readonly float _largestSide;

    private MotionPath(ComputedStyle style, Element? element, BoxFragment? container, PhysicalOffset offset, PhysicalSize size)
    {
        _style = style;
        _element = element;
        _container = container;
        _offset = offset;
        _largestSide = LayoutUnit.Max(size.Width, size.Height).ToSingle();
        switch (style.Rare.OffsetPath)
        {
            case CssListValue { Values: [var shape, CssKeywordValue box] }:
                _shape = shape;
                _referenceBox = box.Keyword;
                break;
            case CssListValue { Values: [CssKeywordValue box] }:
                _shape = box;
                _referenceBox = box.Keyword;
                break;
            case CssKeywordValue box:
                _shape = box;
                _referenceBox = box.Keyword;
                break;
            case var shape:
                _shape = shape;
                _referenceBox = CssValueKeyword.BorderBox;
                break;
        }
    }

    // Returns null if the element does not follow a path.
    public static MotionPath? Create(BoxFragment box)
    {
        var style = box.Style;
        if (!StackingRules.HasMotion(style))
        {
            return null;
        }

        var container = FindContainer(box, out var offset);
        return new MotionPath(style, box.Node.Source as Element, container, offset, box.Size);
    }

    // The same for an element of an SVG image, whose paths start at the corner of the image
    public static MotionPath? Create(SvgElement element, ComputedStyle style)
    {
        return StackingRules.HasMotion(style)
            ? new MotionPath(style, element, null, default, default)
            : null;
    }

    // From the usual place of the element to that on the path. The corner is that of the element with its border, the rectangle is that of
    // "transform-box", and the origin that of "transform-origin". All of them have the same coordinates.
    public Matrix4x4 CreateMatrix(Vector2 corner, PaintRect rect, Vector2 origin)
    {
        var point = FindPoint(out var angle) + corner;
        var rotation = CssNumericValue.Create(FindRotation(angle), CssUnit.Degree);
        var matrix = TransformFunctions.CreateRotation(rotation) * Matrix4x4.CreateTranslation(new Vector3(point - origin, 0));
        return _style.Rare.OffsetAnchor is CssPairValue anchor
            ? Matrix4x4.CreateTranslation(new Vector3(origin - rect.TopLeft - BasicShapes.FindPoint(anchor, rect.Size), 0)) * matrix
            : matrix;
    }

    // The parent of a box in the layout is the box that Chromium calls its container.
    private static BoxFragment? FindContainer(BoxFragment box, out PhysicalOffset offset)
    {
        for (var node = box.Node.Parent; node is not null; node = node.Parent)
        {
            if (node is not LayoutBox container)
            {
                continue;
            }

            foreach (var part in container.GetParts())
            {
                if (FindChild(part.Box, box) is { } place)
                {
                    offset = place;
                    return part.Box;
                }
            }

            if (container.LastResult?.Box is { } fragment && FindChild(fragment, box) is { } onlyPlace)
            {
                offset = onlyPlace;
                return fragment;
            }
        }

        offset = default;
        return null;
    }

    private static PhysicalOffset? FindChild(BoxFragment container, BoxFragment box)
    {
        foreach (var child in container.Children)
        {
            if (child.Fragment == box)
            {
                return child.Offset;
            }
        }

        return null;
    }

    private static float FindRayLength(CssValueKeyword kind, float angle, Vector2 start, Vector2 size)
    {
        var toStart = Vector2.Abs(start);
        var toEnd = Vector2.Abs(start - size);
        switch (kind)
        {
            case CssValueKeyword.ClosestSide:
                return float.Min(float.Min(toStart.X, toEnd.X), float.Min(toStart.Y, toEnd.Y));
            case CssValueKeyword.FarthestSide:
                return float.Max(float.Max(toStart.X, toEnd.X), float.Max(toStart.Y, toEnd.Y));
            case CssValueKeyword.ClosestCorner:
                return Vector2.Min(toStart, toEnd).Length();
            case CssValueKeyword.FarthestCorner:
                return Vector2.Max(toStart, toEnd).Length();
            case CssValueKeyword.Sides:
                return FindDistanceToSide(angle, start, size);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The word is not the length of a ray.");
        }
    }

    // The length until the ray crosses a side of the box, or zero if it starts outside
    private static float FindDistanceToSide(float angle, Vector2 start, Vector2 size)
    {
        if (start.X < 0 || start.Y < 0 || start.X > size.X || start.Y > size.Y)
        {
            return 0;
        }

        var (sine, cosine) = MathF.SinCos(float.DegreesToRadians(angle));
        var vertical = cosine >= 0
            ? start.Y
            : size.Y - start.Y;
        var horizontal = sine >= 0
            ? size.X - start.X
            : start.X;
        cosine = MathF.Abs(cosine);
        sine = MathF.Abs(sine);
        return vertical * sine > horizontal * cosine
            ? horizontal / sine
            : vertical / cosine;
    }

    // Finds the shape of an SVG element. The path is empty if there is none.
    private PaintPath FindTargetPath(CssUrlValue url)
    {
        if (_element is null || !url.IsLocal)
        {
            return PaintPath.Empty;
        }

        var id = url.Address[1..];
        var target = _element.FindReferencedElement(id)
            ?? _element.FindReferencedElement(Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(id))));
        if (target is not SvgElement element || element.RenderingData is not ElementStyle data || _container is null)
        {
            return target is SvgPathElement && target.RenderingData is ElementStyle { Style.Geometry.D: CssPathValue path }
                ? BasicShapes.Create(path, default, _style.EffectiveZoom)
                : PaintPath.Empty;
        }

        var viewBox = (element.ViewportElement as SvgRootElement)?.ViewBox;
        var viewport = SvgScene.FindContentViewport(viewBox, default);
        var shape = SvgShapeFactory.Create(element, data.Style, viewport, null, _container.Node.Tree.Engine);
        return shape?.Path?.Transform(Matrix3x2.CreateScale(_style.EffectiveZoom)) ?? PaintPath.Empty;
    }

    // The place relative to the corner of the element, and the direction of the path there
    private Vector2 FindPoint(out float angle)
    {
        switch (_shape)
        {
            case CssPathValue path:
                return FindPoint(BasicShapes.Create(path, default, _style.EffectiveZoom), false, out angle);
            case CssUrlValue url:
                return FindPoint(FindTargetPath(url), false, out angle);
        }

        // All other shapes relate to the container.
        var rect = _container is null
            ? default
            : FindReferenceRect(_container);
        var size = new Vector2(rect.Size.Width.ToSingle(), rect.Size.Height.ToSingle());
        var offset = _offset - rect.Offset;
        var corner = new Vector2(offset.Left.ToSingle(), offset.Top.ToSingle());
        var point = _shape is CssFunctionValue { Name: CssValueKeyword.Ray } ray
            ? FindPointOnRay(ray, corner, size, out angle)
            : FindPoint(CreatePath(corner, size), true, out angle);
        return point - corner;
    }

    private Vector2 FindPoint(PaintPath path, bool isClosed, out float angle)
    {
        using var measure = new PathMeasure(path);
        var length = measure.Length;
        var distance = FindDistance(length);
        if ((isClosed || path.Commands is [.., PathCommand.Close]) && length > 0)
        {
            distance %= length;
            if (distance < 0)
            {
                distance += length;
            }
        }

        return measure.GetPoint(float.Clamp(distance, 0, length), out angle);
    }

    private float FindDistance(float length)
    {
        return StyleLength.Create(_style.Rare.OffsetDistance).ToSingle(length);
    }

    private PaintPath CreatePath(Vector2 corner, Vector2 size)
    {
        var rect = PaintRect.FromSize(0, 0, size.X, size.Y);
        switch (_shape)
        {
            case CssKeywordValue:
                // The path is the border of the container, but at the edge of the chosen box.
                if (_container is null)
                {
                    return PaintPath.Empty;
                }

                var place = new PhysicalRect(default, new PhysicalSize(LayoutUnit.FromPixels(size.X), LayoutUnit.FromPixels(size.Y)));
                var border = BorderShapes.GetExactBorder(_container.Style, place);
                return border.HasRoundCurves
                    ? border.CreatePath()
                    : CornerPaths.CreateMotionPath(border);
            case CssEllipseValue { Center: null } ellipse:
                return BasicShapes.CreateEllipse(ellipse, FindStart(corner, size), rect);
            default:
                return BasicShapes.Create(_shape, rect, _style.EffectiveZoom);
        }
    }

    // The place from the property "offset-position"
    private Vector2 FindStart(Vector2 corner, Vector2 size)
    {
        return _style.Rare.OffsetPosition switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Auto } => corner,
            CssPairValue position => BasicShapes.FindPoint(position, size),
            _ => size / 2,
        };
    }

    private Vector2 FindPointOnRay(CssFunctionValue ray, Vector2 corner, Vector2 size, out float angle)
    {
        var rayAngle = 0f;
        var rayLength = CssValueKeyword.ClosestSide;
        var staysInside = false;
        CssPairValue? position = null;
        foreach (var argument in ray.Arguments)
        {
            switch (argument)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Contain }:
                    staysInside = true;
                    break;
                case CssKeywordValue { Keyword: CssValueKeyword.At }:
                    break;
                case CssKeywordValue word:
                    rayLength = word.Keyword;
                    break;
                case CssPairValue pair:
                    position = pair;
                    break;
                default:
                    rayAngle = (float)TransformFunctions.ToDegrees(argument);
                    break;
            }
        }

        var start = position is null
            ? FindStart(corner, size)
            : BasicShapes.FindPoint(position, size);
        var length = FindRayLength(rayLength, rayAngle, start, size);
        if (staysInside)
        {
            length = float.Max(length - (_largestSide / 2), 0);
        }

        // The angle zero points upward.
        angle = rayAngle - QuarterTurn;
        var (sine, cosine) = MathF.SinCos(float.DegreesToRadians(angle));
        return start + (new Vector2(cosine, sine) * FindDistance(length));
    }

    private PhysicalRect FindReferenceRect(BoxFragment container)
    {
        var rect = new PhysicalRect(default, container.Size);
        switch (_referenceBox)
        {
            case CssValueKeyword.FillBox:
            case CssValueKeyword.ContentBox:
                return rect.Shrink(container.Borders + container.Padding);
            case CssValueKeyword.PaddingBox:
                return rect.Shrink(container.Borders);
            case CssValueKeyword.ViewBox:
            case CssValueKeyword.StrokeBox:
            case CssValueKeyword.BorderBox:
                return rect;
            default:
                throw new InvalidOperationException("The property \"offset-path\" does not support this box.");
        }
    }

    // The rotation of the element from the property "offset-rotate"
    private double FindRotation(float pathAngle)
    {
        var angle = 0.0;
        var followsPath = false;
        var value = _style.Rare.OffsetRotate;
        var items = value is CssListValue list
            ? list.Values
            : [value];
        foreach (var item in items)
        {
            switch (item)
            {
                case CssKeywordValue { Keyword: CssValueKeyword.Reverse }:
                    followsPath = true;
                    angle += HalfTurn;
                    break;
                case CssKeywordValue:
                    followsPath = true;
                    break;
                default:
                    angle += TransformFunctions.ToDegrees(item);
                    break;
            }
        }

        return followsPath
            ? angle + pathAngle
            : angle;
    }
}
