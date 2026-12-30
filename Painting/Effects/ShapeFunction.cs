// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Effects;

// Turns the function "shape()" into a path. Its commands are those of an SVG path, but the coordinates can be percentages.
internal sealed class ShapeFunction
{
    private readonly ImmutableArray<SvgPathSegment>.Builder _segments = ImmutableArray.CreateBuilder<SvgPathSegment>();
    private readonly Vector2 _size;

    // The end of the last command, and the start of the current part
    private Vector2 _position;
    private Vector2 _start;

    private ShapeFunction(Vector2 size)
    {
        _size = size;
    }

    // The result relates to the corner of a box with this size.
    public static PaintPath CreatePath(CssShapeValue shape, Vector2 size)
    {
        var function = new ShapeFunction(size);
        function.Move(BasicShapes.FindPoint(shape.Start, size));
        foreach (var command in shape.Commands)
        {
            function.Add(command);
        }

        return PaintPath.Create(SvgPathNormalizer.Normalize(function._segments.DrainToImmutable()));
    }

    private void Move(Vector2 point)
    {
        _position = point;
        _start = point;
        AddSegment('M', point);
    }

    private void Add(CssShapeCommand command)
    {
        var letter = char.ToUpperInvariant(command.Letter);
        if (letter is 'Z')
        {
            _segments.Add(new SvgPathSegment('Z', []));
            _position = _start;
            return;
        }

        var start = _position;
        var end = FindEnd(command, letter);
        switch (letter)
        {
            case 'M':
                Move(end);
                return;
            case 'L':
            case 'H':
            case 'V':
                AddSegment('L', end);
                break;
            case 'C':
                AddSegment(letter, FindPoint(command.ControlPoints[0], start, end), FindPoint(command.ControlPoints[1], start, end), end);
                break;
            case 'Q':
            case 'S':
                AddSegment(letter, FindPoint(command.ControlPoints[0], start, end), end);
                break;
            case 'T':
                AddSegment(letter, end);
                break;
            case 'A':
                AddArc(command.Arc!, end);
                break;
            default:
                throw new ArgumentException($"The command '{command.Letter}' is not defined.", nameof(command));
        }

        _position = end;
    }

    private Vector2 FindEnd(CssShapeCommand command, char letter)
    {
        var origin = command.IsRelative
            ? _position
            : Vector2.Zero;
        return letter switch
        {
            'H' => new Vector2(origin.X + BasicShapes.Resolve(command.End!, _size.X), _position.Y),
            'V' => new Vector2(_position.X, origin.Y + BasicShapes.Resolve(command.End!, _size.Y)),
            _ => origin + BasicShapes.FindPoint((CssPairValue)command.End!, _size),
        };
    }

    private Vector2 FindPoint(CssShapePoint point, Vector2 start, Vector2 end)
    {
        var origin = point.Base switch
        {
            CssValueKeyword.Origin => Vector2.Zero,
            CssValueKeyword.Start => start,
            CssValueKeyword.End => end,
            _ => throw new ArgumentOutOfRangeException(nameof(point), point.Base, "The place is not defined."),
        };
        return origin + BasicShapes.FindPoint(point.Point, _size);
    }

    // A single radius relates to the diagonal of the box.
    private void AddArc(CssShapeArc arc, Vector2 end)
    {
        var diagonal = _size.Length() / MathF.Sqrt(2);
        var radius = arc.RadiusY is { } radiusY
            ? new Vector2(BasicShapes.Resolve(arc.RadiusX, _size.X), BasicShapes.Resolve(radiusY, _size.Y))
            : new Vector2(BasicShapes.Resolve(arc.RadiusX, diagonal));
        var angle = ((CssNumericValue)arc.Angle).Number;
        ImmutableArray<double> values = [radius.X, radius.Y, angle, Convert.ToDouble(arc.IsLarge), Convert.ToDouble(arc.IsClockwise), end.X, end.Y];
        _segments.Add(new SvgPathSegment('A', values));
    }

    private void AddSegment(char letter, params ReadOnlySpan<Vector2> points)
    {
        var values = ImmutableArray.CreateBuilder<double>(points.Length * 2);
        foreach (var point in points)
        {
            values.Add(point.X);
            values.Add(point.Y);
        }

        _segments.Add(new SvgPathSegment(letter, values.MoveToImmutable()));
    }
}
