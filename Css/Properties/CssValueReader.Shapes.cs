// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Shapes;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom.Svg;

namespace HyperText.Css.Properties;

// Shapes such as "circle(50%)".
internal sealed partial class CssValueReader
{
    private const int CornerCount = 4;

    // The attribute with the same name only contains the text of the path.
    private CssValue? ReadD()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        return PeekFunction() is CssValueKeyword.Path
            ? ReadFunction(ReadPathOrNone)
            : null;

        CssValue? ReadPathOrNone()
        {
            if (ReadPathText() is not { } segments)
            {
                return null;
            }

            return segments.IsEmpty
                ? CssKeywordValue.Create(CssValueKeyword.None)
                : new CssPathValue(segments);
        }
    }

    private CssValue? ReadClipPath()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadUrl() is { } address)
        {
            return address;
        }

        var box = ReadGeometryBox();
        var shape = ReadBasicShape();
        if (shape is not null)
        {
            box ??= ReadGeometryBox();

            // The border is the usual box for a shape.
            return box is null or { Keyword: CssValueKeyword.BorderBox }
                ? CreateSpaceList(shape)
                : CreateSpaceList(shape, box);
        }

        return box is null
            ? null
            : CreateSpaceList(box);
    }

    // The shape that text flows around
    private CssValue? ReadShapeOutside()
    {
        if (ReadImageOrNone() is { } image)
        {
            return image;
        }

        var box = ReadShapeBox();
        var shape = ReadBasicShape();
        box ??= ReadShapeBox();
        return shape is not null && box is { Keyword: CssValueKeyword.MarginBox }
            ? shape
            : CreateSpaceList(shape, box);

        CssKeywordValue? ReadShapeBox()
        {
            return ReadKeyword(CssValueKeyword.ContentBox, CssValueKeyword.PaddingBox, CssValueKeyword.BorderBox, CssValueKeyword.MarginBox);
        }
    }

    // The outer and the inner edge of a border. If they are equal, one of them is enough.
    private CssValue? ReadBorderShape()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadShapeWithBox() is not { } outer)
        {
            return null;
        }

        var inner = ReadShapeWithBox();
        var areEqual = outer is CssPairValue && inner is CssPairValue && CssValue.AreEqual(outer, inner);
        return areEqual
            ? outer
            : CreateSpaceList(outer, inner);

        CssValue? ReadShapeWithBox()
        {
            if (ReadBasicShape() is not { } shape)
            {
                return null;
            }

            return (ReadKeyword(CssValueKeyword.HalfBorderBox) ?? ReadGeometryBox()) is { } box
                ? new CssPairValue(shape, box, true)
                : shape;
        }
    }

    // The visible part of an image
    private CssValue? ReadObjectViewBox()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        return PeekFunction() is CssValueKeyword.Inset or CssValueKeyword.Rect or CssValueKeyword.Xywh
            ? ReadBasicShape()
            : null;
    }

    // The form of a corner between its radii
    private CssValue? ReadCornerShape()
    {
        return PeekFunction() is CssValueKeyword.Superellipse
            ? ReadFunction(ReadCurvature)
            : ReadKeyword(
                CssValueKeyword.Bevel,
                CssValueKeyword.Notch,
                CssValueKeyword.Round,
                CssValueKeyword.Scoop,
                CssValueKeyword.Squircle,
                CssValueKeyword.Square);

        CssFunctionValue? ReadCurvature()
        {
            return (ReadInfinity() ?? ReadNumber(CssNumberRange.All)) is { } curvature
                ? new CssFunctionValue(CssValueKeyword.Superellipse, [curvature])
                : null;
        }

        CssNumericValue? ReadInfinity()
        {
            if (SkipKeyword(CssValueKeyword.Infinity))
            {
                return CssNumericValue.Create(double.PositiveInfinity, CssUnit.Number);
            }

            return SkipKeyword(CssValueKeyword.NegativeInfinity)
                ? CssNumericValue.Create(double.NegativeInfinity, CssUnit.Number)
                : null;
        }
    }

    private CssKeywordValue? ReadGeometryBox()
    {
        return ReadKeyword(CssValueKeyword.MarginBox) ?? ReadCoordinateBox();
    }

    // The boxes that also exist in SVG
    private CssKeywordValue? ReadCoordinateBox()
    {
        return ReadKeyword(
            CssValueKeyword.BorderBox,
            CssValueKeyword.PaddingBox,
            CssValueKeyword.ContentBox,
            CssValueKeyword.FillBox,
            CssValueKeyword.StrokeBox,
            CssValueKeyword.ViewBox);
    }

    private CssValue? ReadBasicShape()
    {
        return PeekFunction() switch
        {
            CssValueKeyword.Circle => ReadFunction(ReadCircle),
            CssValueKeyword.Ellipse => ReadFunction(ReadEllipse),
            CssValueKeyword.Polygon => ReadFunction(ReadPolygon),
            CssValueKeyword.Inset => ReadFunction(ReadInset),
            CssValueKeyword.Rect => ReadFunction(ReadEdgeRect),
            CssValueKeyword.Xywh => ReadFunction(ReadSizedRect),
            CssValueKeyword.Path => ReadFunction(ReadPath),
            CssValueKeyword.Shape => ReadFunction(ReadShape),
            _ => null,
        };
    }

    private CssValue? ReadShapeRadius()
    {
        return ReadKeyword(CssValueKeyword.ClosestSide, CssValueKeyword.FarthestSide) ?? ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    private CssEllipseValue? ReadCircle()
    {
        var radius = ReadShapeRadius();
        return ReadShapeCenter(out var center)
            ? CssEllipseValue.CreateCircle(radius, center)
            : null;
    }

    private CssEllipseValue? ReadEllipse()
    {
        var radiusX = ReadShapeRadius();
        var radiusY = radiusX is null
            ? null
            : ReadShapeRadius();
        return radiusX is null == radiusY is null && ReadShapeCenter(out var center)
            ? CssEllipseValue.CreateEllipse(radiusX, radiusY, center)
            : null;
    }

    // Returns false if the word "at" does not have a place after it.
    private bool ReadShapeCenter(out CssPairValue? center)
    {
        center = null;
        if (!SkipKeyword(CssValueKeyword.At))
        {
            return true;
        }

        center = ReadPosition();
        return center is not null;
    }

    private bool ReadFillRule(out bool isEvenOdd)
    {
        var rule = ReadKeyword(CssValueKeyword.Evenodd, CssValueKeyword.Nonzero);
        isEvenOdd = rule is { Keyword: CssValueKeyword.Evenodd };
        return rule is not null;
    }

    private CssPolygonValue? ReadPolygon()
    {
        var hasPrefix = ReadFillRule(out var isEvenOdd);
        CssValue? radius = null;
        if (SkipKeyword(CssValueKeyword.Round))
        {
            radius = ReadLength(CssNumberRange.NonNegative);
            if (radius is null)
            {
                return null;
            }

            hasPrefix = true;
        }

        if (hasPrefix && !SkipComma())
        {
            return null;
        }

        var points = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (ReadCoordinatePair() is not { } point)
            {
                return null;
            }

            points.Add(point);
        }
        while (SkipComma());

        return new CssPolygonValue(points.DrainToImmutable(), radius, isEvenOdd);
    }

    private CssPairValue? ReadCoordinatePair()
    {
        return ReadLengthOrPercentage(CssNumberRange.All) is { } x && ReadLengthOrPercentage(CssNumberRange.All) is { } y
            ? new CssPairValue(x, y, true)
            : null;
    }

    private CssInsetValue? ReadInset()
    {
        var distances = ReadUpToFour(CssNumberRange.All);
        return !distances.IsEmpty && ReadShapeCorners(out var corners)
            ? new CssInsetValue(new CssSidesValue(distances), corners)
            : null;
    }

    private CssEdgeRectValue? ReadEdgeRect()
    {
        return ReadEdge() is { } top
            && ReadEdge() is { } right
            && ReadEdge() is { } bottom
            && ReadEdge() is { } left
            && ReadShapeCorners(out var corners)
            ? new CssEdgeRectValue(top, right, bottom, left, corners)
            : null;

        CssValue? ReadEdge()
        {
            return ReadLengthOrPercentage(CssNumberRange.All) ?? ReadKeyword(CssValueKeyword.Auto);
        }
    }

    private CssSizedRectValue? ReadSizedRect()
    {
        return ReadLengthOrPercentage(CssNumberRange.All) is { } x
            && ReadLengthOrPercentage(CssNumberRange.All) is { } y
            && ReadLengthOrPercentage(CssNumberRange.NonNegative) is { } width
            && ReadLengthOrPercentage(CssNumberRange.NonNegative) is { } height
            && ReadShapeCorners(out var corners)
            ? new CssSizedRectValue(x, y, width, height, corners)
            : null;
    }

    // Returns false if the word "round" does not have radii after it.
    private bool ReadShapeCorners(out CssShapeCorners? corners)
    {
        corners = null;
        if (!SkipKeyword(CssValueKeyword.Round))
        {
            return true;
        }

        var horizontal = ReadUpToFour(CssNumberRange.NonNegative);
        var vertical = SkipSlash()
            ? ReadUpToFour(CssNumberRange.NonNegative)
            : horizontal;
        if (horizontal.IsEmpty || vertical.IsEmpty)
        {
            return false;
        }

        corners = CssShapeCorners.Create(horizontal, vertical);
        return true;
    }

    private ImmutableArray<CssValue> ReadUpToFour(CssNumberRange range)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(CornerCount);
        while (values.Count < CornerCount && ReadLengthOrPercentage(range) is { } value)
        {
            values.Add(value);
        }

        return values.DrainToImmutable();
    }

    private CssPathValue? ReadPath()
    {
        if (ReadFillRule(out var isEvenOdd) && !SkipComma())
        {
            return null;
        }

        return ReadPathText() is { IsEmpty: false } segments
            ? new CssPathValue(segments, isEvenOdd)
            : null;
    }

    // A path with an error is not valid at all, unlike in an attribute.
    private ImmutableArray<SvgPathSegment>? ReadPathText()
    {
        return ReadString() is { } text && SvgPathSegment.ParseList(text.Text, out var segments)
            ? segments
            : null;
    }

    private CssShapeValue? ReadShape()
    {
        ReadFillRule(out var isEvenOdd);
        if (!SkipKeyword(CssValueKeyword.From) || ReadPosition() is not { } start || !SkipComma())
        {
            return null;
        }

        var commands = ImmutableArray.CreateBuilder<CssShapeCommand>();
        while (!_stream.IsAtEnd)
        {
            if (ReadShapeCommand() is not { } command || (!_stream.IsAtEnd && !SkipComma()))
            {
                return null;
            }

            commands.Add(command);
        }

        return commands.Count == 0
            ? null
            : new CssShapeValue(start, commands.DrainToImmutable(), isEvenOdd);
    }

    private CssShapeCommand? ReadShapeCommand()
    {
        if (PeekKeyword() is not { } keyword)
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        if (keyword is CssValueKeyword.Close)
        {
            return CssShapeCommand.Close;
        }

        if (ReadKeyword(CssValueKeyword.To, CssValueKeyword.By) is not { Keyword: var baseKeyword })
        {
            return null;
        }

        var isRelative = baseKeyword is CssValueKeyword.By;
        return keyword switch
        {
            CssValueKeyword.Move => ReadSimpleCommand('M', isRelative),
            CssValueKeyword.Line => ReadSimpleCommand('L', isRelative),
            CssValueKeyword.Hline => ReadStraightLine('H', isRelative),
            CssValueKeyword.Vline => ReadStraightLine('V', isRelative),
            CssValueKeyword.Curve => ReadCurve(isRelative),
            CssValueKeyword.Smooth => ReadSmoothCurve(isRelative),
            CssValueKeyword.Arc => ReadArc(isRelative),
            _ => null,
        };
    }

    private static char GetLetter(char letter, bool isRelative)
    {
        return isRelative
            ? char.ToLowerInvariant(letter)
            : letter;
    }

    private CssPairValue? ReadCommandEnd(bool isRelative)
    {
        return isRelative
            ? ReadCoordinatePair()
            : ReadPosition();
    }

    private CssShapeCommand? ReadSimpleCommand(char letter, bool isRelative)
    {
        return ReadCommandEnd(isRelative) is { } end
            ? new CssShapeCommand(GetLetter(letter, isRelative), end)
            : null;
    }

    private CssShapeCommand? ReadStraightLine(char letter, bool isRelative)
    {
        var end = ReadLengthOrPercentage(CssNumberRange.All);
        if (end is null && !isRelative)
        {
            end = letter is 'H'
                ? ReadKeyword(CssValueKeyword.XStart, CssValueKeyword.XEnd, CssValueKeyword.Left, CssValueKeyword.Center, CssValueKeyword.Right)
                : ReadKeyword(CssValueKeyword.YStart, CssValueKeyword.YEnd, CssValueKeyword.Top, CssValueKeyword.Center, CssValueKeyword.Bottom);
        }

        return end is null
            ? null
            : new CssShapeCommand(GetLetter(letter, isRelative), end);
    }

    private CssShapeCommand? ReadCurve(bool isRelative)
    {
        if (ReadCommandEnd(isRelative) is not { } end || !SkipKeyword(CssValueKeyword.With) || ReadShapePoint(isRelative) is not { } first)
        {
            return null;
        }

        if (!SkipSlash())
        {
            return new CssShapeCommand(GetLetter('Q', isRelative), end, [first]);
        }

        return ReadShapePoint(isRelative) is { } second
            ? new CssShapeCommand(GetLetter('C', isRelative), end, [first, second])
            : null;
    }

    private CssShapeCommand? ReadSmoothCurve(bool isRelative)
    {
        if (ReadCommandEnd(isRelative) is not { } end)
        {
            return null;
        }

        if (!SkipKeyword(CssValueKeyword.With))
        {
            return new CssShapeCommand(GetLetter('T', isRelative), end);
        }

        return ReadShapePoint(isRelative) is { } point
            ? new CssShapeCommand(GetLetter('S', isRelative), end, [point])
            : null;
    }

    private CssShapePoint? ReadShapePoint(bool isRelative)
    {
        var usualBase = isRelative
            ? CssValueKeyword.Start
            : CssValueKeyword.Origin;
        if (ReadCommandEnd(isRelative) is not { } point)
        {
            return null;
        }

        // A word such as "left" only has a meaning in the box.
        var hasWord = !isRelative && (point.First is CssKeywordValue || point.Second is CssKeywordValue);
        if (hasWord || !SkipKeyword(CssValueKeyword.From))
        {
            return new CssShapePoint(point, usualBase);
        }

        return ReadKeyword(CssValueKeyword.Start, CssValueKeyword.End, CssValueKeyword.Origin) is { } baseKeyword
            ? new CssShapePoint(point, baseKeyword.Keyword)
            : null;
    }

    // The parts after the end can have any order.
    private CssShapeCommand? ReadArc(bool isRelative)
    {
        if (ReadCommandEnd(isRelative) is not { } end)
        {
            return null;
        }

        CssValue? radiusX = null;
        CssValue? radiusY = null;
        CssValue? angle = null;
        CssKeywordValue? direction = null;
        CssKeywordValue? size = null;
        while (!_stream.IsAtEnd && _stream.Peek().Kind is not CssTokenKind.Comma)
        {
            if (radiusX is null && SkipKeyword(CssValueKeyword.Of))
            {
                radiusX = ReadLengthOrPercentage(CssNumberRange.All);
                radiusY = ReadLengthOrPercentage(CssNumberRange.All);
                if (radiusX is null)
                {
                    return null;
                }
            }
            else if (direction is null && ReadKeyword(CssValueKeyword.Cw, CssValueKeyword.Ccw) is { } newDirection)
            {
                direction = newDirection;
            }
            else if (size is null && ReadKeyword(CssValueKeyword.Large, CssValueKeyword.Small) is { } newSize)
            {
                size = newSize;
            }
            else if (angle is null && SkipKeyword(CssValueKeyword.Rotate) && ReadAngle() is { } newAngle)
            {
                angle = newAngle;
            }
            else
            {
                return null;
            }
        }

        if (radiusX is null)
        {
            return null;
        }

        var arc = new CssShapeArc(
            radiusX,
            radiusY,
            angle ?? CssNumericValue.Create(0, CssUnit.Degree),
            size is { Keyword: CssValueKeyword.Large },
            direction is { Keyword: CssValueKeyword.Cw });
        return new CssShapeCommand(GetLetter('A', isRelative), end, null, arc);
    }
}
