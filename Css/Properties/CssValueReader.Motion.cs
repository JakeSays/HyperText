// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Math;
using HyperText.Css.Shapes;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The movement of an element along a path, and the properties for a single transform.
internal sealed partial class CssValueReader
{
    public CssValue? ReadAnyLengthOrPercentage()
    {
        return ReadLengthOrPercentage(CssNumberRange.All);
    }

    private CssValue? ReadNonNegativeLengthOrPercentage()
    {
        return ReadLengthOrPercentage(CssNumberRange.NonNegative);
    }

    // The point of the element that is on the path
    private CssValue? ReadOffsetAnchor()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto) ?? ReadPosition();
    }

    private CssValue? ReadOffsetPosition()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.Normal) ?? ReadPosition();
    }

    // A ray, a shape, or a URI of a shape, together with the box that it belongs to.
    private CssValue? ReadOffsetPath()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var box = ReadCoordinateBox();
        var path = PeekFunction() switch
        {
            CssValueKeyword.Ray => ReadFunction(ReadRay),
            CssValueKeyword.Path => ReadFunction(ReadPathWithoutRule),
            _ => ReadBasicShape() ?? ReadUrl(),
        };
        box ??= ReadCoordinateBox();
        return path is not null && box is { Keyword: CssValueKeyword.BorderBox }
            ? path
            : CreateSpaceList(path, box);

        CssPathValue? ReadPathWithoutRule()
        {
            return ReadPathText() is { IsEmpty: false } segments
                ? new CssPathValue(segments)
                : null;
        }
    }

    // Reads "ray(45deg closest-side contain at 10px 20px)", where the parts can be in any order.
    private CssFunctionValue? ReadRay()
    {
        CssValue? angle = null;
        CssKeywordValue? size = null;
        CssKeywordValue? contain = null;
        CssPairValue? position = null;
        while (!_stream.IsAtEnd)
        {
            if (angle is null && ReadAngle() is { } newAngle)
            {
                angle = newAngle;
            }
            else if (size is null && ReadRaySize() is { } newSize)
            {
                size = newSize;
            }
            else if (contain is null && ReadKeyword(CssValueKeyword.Contain) is { } newContain)
            {
                contain = newContain;
            }
            else if (position is null && SkipKeyword(CssValueKeyword.At) && ReadPosition() is { } newPosition)
            {
                position = newPosition;
            }
            else
            {
                return null;
            }
        }

        if (angle is null)
        {
            return null;
        }

        var visibleSize = size is { Keyword: CssValueKeyword.ClosestSide }
            ? null
            : size;
        return position is null
            ? CreateFunction(CssValueKeyword.Ray, angle, visibleSize, contain)
            : CreateFunction(CssValueKeyword.Ray, angle, visibleSize, contain, CssKeywordValue.Create(CssValueKeyword.At), position);

        CssKeywordValue? ReadRaySize()
        {
            return ReadKeyword(
                CssValueKeyword.ClosestSide,
                CssValueKeyword.ClosestCorner,
                CssValueKeyword.FarthestSide,
                CssValueKeyword.FarthestCorner,
                CssValueKeyword.Sides);
        }
    }

    // The angle of the element relative to the path
    private CssValue? ReadOffsetRotate()
    {
        var angle = ReadAngle();
        var keyword = ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.Reverse);
        angle ??= ReadAngle();
        return CreateSpaceList(keyword, angle);
    }

    private CssValue? ReadTranslate()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadAnyLengthOrPercentage() is not { } x)
        {
            return null;
        }

        var y = ReadAnyLengthOrPercentage();
        var z = y is null
            ? null
            : ReadAnyLength();
        if (IsZeroLength(z))
        {
            z = null;
        }

        return z is null && IsZeroLength(y)
            ? CreateList(x)
            : CreateList(x, y, z);
    }

    // A single number is for both directions. The third one is the depth.
    private CssValue? ReadScale()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadNumberOrPercentage(CssNumberRange.All) is not { } x)
        {
            return null;
        }

        var y = ReadNumberOrPercentage(CssNumberRange.All);
        var z = y is null
            ? null
            : ReadNumberOrPercentage(CssNumberRange.All);
        if (z is CssNumericValue { Number: 1 })
        {
            z = null;
        }

        var hasEqualSides = x is CssNumericValue first && y is CssNumericValue second && first.Number.Equals(second.Number);
        return z is null && hasEqualSides
            ? CreateList(x)
            : CreateList(x, y, z);
    }

    // Reads an angle, together with the axis if the element does not only turn on the page.
    private CssValue? ReadRotate()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        // Chromium ignores an axis with less than three numbers after the angle.
        var angle = ReadAngle();
        if (!ReadAxis(out var axis, out var isReversed) && angle is null)
        {
            return null;
        }

        angle ??= ReadAngle();
        if (angle is null)
        {
            return null;
        }

        if (isReversed)
        {
            angle = Negate(angle);
        }

        return CreateList([.. axis, angle]);
    }

    // Reads a word such as "x", or three numbers. The axis is empty for the usual one, and reversed
    // if it points in the opposite direction of a word. The result is false if the axis is
    // incomplete.
    private bool ReadAxis(out ImmutableArray<CssValue> axis, out bool isReversed)
    {
        const int CoordinateCount = 3;
        axis = [];
        isReversed = false;
        if (ReadKeyword(CssValueKeyword.X, CssValueKeyword.Y, CssValueKeyword.Z) is { } keyword)
        {
            axis = CreateAxis(keyword);
            return true;
        }

        var coordinates = ImmutableArray.CreateBuilder<CssValue>(CoordinateCount);
        while (coordinates.Count < CoordinateCount && ReadNumber(CssNumberRange.All) is { } coordinate)
        {
            coordinates.Add(coordinate);
        }

        if (coordinates.Count < CoordinateCount)
        {
            return false;
        }

        axis = coordinates.DrainToImmutable();

        if (axis is not [CssNumericValue { Number: var x }, CssNumericValue { Number: var y }, CssNumericValue { Number: var z }])
        {
            return true;
        }

        CssValueKeyword? name = (x != 0, y != 0, z != 0) switch
        {
            (true, false, false) => CssValueKeyword.X,
            (false, true, false) => CssValueKeyword.Y,
            (false, false, true) => CssValueKeyword.Z,
            _ => null,
        };
        if (name is not null)
        {
            isReversed = x + y + z < 0;
            axis = CreateAxis(CssKeywordValue.Create(name.Value));
        }

        return true;

        static ImmutableArray<CssValue> CreateAxis(CssKeywordValue name)
        {
            return name.Keyword is CssValueKeyword.Z
                ? []
                : [name];
        }
    }

    private static CssValue Negate(CssValue angle)
    {
        switch (angle)
        {
            case CssNumericValue number:
                return CssNumericValue.Create(-number.Number, number.Unit);
            case CssMathValue calculation:
                var factor = CssMathNumber.Create(-1, CssUnit.Number);
                return CssMathBuilder.CreateArithmetic(calculation.Node, factor, CssMathOperator.Multiply) switch
                {
                    CssMathNumber number => CssNumericValue.Create(number.Number, number.Unit),
                    { } result => new CssMathValue(result, CssNumberRange.All),
                    null => angle,
                };
            default:
                return angle;
        }
    }

    // Whether the value is a length of zero in any unit. A percentage of zero is something else.
    private static bool IsZeroLength(CssValue? value)
    {
        return value switch
        {
            CssNumericValue number => number is { Number: 0, IsPercentage: false },
            CssMathValue calculation => calculation.Category is CssMathCategory.Length && calculation.FindKnownNumber() == 0,
            _ => false,
        };
    }

    // The value always is a list, even with a single part.
    private static CssListValue CreateList(params ReadOnlySpan<CssValue?> parts)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>(parts.Length);
        foreach (var part in parts)
        {
            if (part is not null)
            {
                values.Add(part);
            }
        }

        return new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
    }
}
