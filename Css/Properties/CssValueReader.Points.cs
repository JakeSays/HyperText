// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Points in a box, such as "left 10px top 20%".
internal sealed partial class CssValueReader
{
    // Reads a point as a pair of a horizontal and a vertical value.
    public CssPairValue? ReadPosition(bool hasUnitlessQuirk = false, bool allowsThreeValues = false)
    {
        return ReadPosition(hasUnitlessQuirk, allowsThreeValues, out var x, out var y) && x is not null && y is not null
            ? new CssPairValue(x, y, true)
            : null;
    }

    // Reads up to four values. An offset can follow the word for a side, and then the value
    // consists of both. The old form with three values, such as "left 10px center", is only
    // possible in backgrounds.
    private bool ReadPosition(bool hasUnitlessQuirk, bool allowsThreeValues, out CssValue? x, out CssValue? y)
    {
        x = null;
        y = null;
        var hasHorizontal = false;
        var hasVertical = false;
        if (ReadPart() is not { } first)
        {
            return false;
        }

        hasHorizontal |= first is not CssKeywordValue;
        var positionAfterFirst = _stream.Position;
        if (ReadPart() is not { } second)
        {
            SetSingle(first, out x, out y);
            return true;
        }

        var positionAfterSecond = _stream.Position;
        var third = CanContinue(first, second)
            ? ReadPart()
            : null;
        var fourth = third is CssKeywordValue { Keyword: not CssValueKeyword.Center } && !IsAtIdentifier()
            ? ReadPart()
            : null;
        if (fourth is null && (third is null || !allowsThreeValues))
        {
            // The words "top" and "bottom" must not have an offset if nothing else follows.
            if (hasVertical && second is not CssKeywordValue)
            {
                _stream.Restore(positionAfterFirst);
                SetSingle(first, out x, out y);
                return true;
            }

            if (third is not null)
            {
                _stream.Restore(positionAfterSecond);
            }

            SetPair(first, second, out x, out y);
            return true;
        }

        SetSides([first, second, third, fourth], out x, out y);
        return true;

        CssValue? ReadPart()
        {
            return ReadPositionPart(hasUnitlessQuirk, ref hasHorizontal, ref hasVertical);
        }
    }

    // Reads the old form with one or two values.
    private bool ReadSimplePosition(out CssValue? x, out CssValue? y)
    {
        x = null;
        y = null;
        var hasHorizontal = false;
        var hasVertical = false;
        if (ReadPositionPart(false, ref hasHorizontal, ref hasVertical) is not { } first)
        {
            return false;
        }

        hasHorizontal |= first is not CssKeywordValue;
        if (hasVertical && ReadLengthOrPercentage(CssNumberRange.All) is not null)
        {
            return false;
        }

        if (ReadPositionPart(false, ref hasHorizontal, ref hasVertical) is { } second)
        {
            SetPair(first, second, out x, out y);
        }
        else
        {
            SetSingle(first, out x, out y);
        }

        return true;
    }

    // The old properties for a single direction. A word becomes a percentage.
    private CssValue? ReadHorizontalOrigin()
    {
        return ReadOrigin(CssValueKeyword.Left, CssValueKeyword.Right);
    }

    private CssValue? ReadVerticalOrigin()
    {
        return ReadOrigin(CssValueKeyword.Top, CssValueKeyword.Bottom);
    }

    private CssValue? ReadOrigin(CssValueKeyword start, CssValueKeyword end)
    {
        return ReadKeyword(start, CssValueKeyword.Center, end) is { } keyword
            ? PositionValues.ConvertAxis(keyword)
            : ReadLengthOrPercentage(CssNumberRange.All, options: CssMathOptions.FreeSpace);
    }

    // Each direction is only possible once.
    private CssValue? ReadPositionPart(bool hasUnitlessQuirk, ref bool hasHorizontal, ref bool hasVertical)
    {
        if (!IsAtIdentifier())
        {
            return ReadLengthOrPercentage(CssNumberRange.All, hasUnitlessQuirk, CssMathOptions.FreeSpace);
        }

        switch (PeekKeyword())
        {
            case CssValueKeyword.Left or CssValueKeyword.Right when !hasHorizontal:
                hasHorizontal = true;
                break;
            case CssValueKeyword.Top or CssValueKeyword.Bottom when !hasVertical:
                hasVertical = true;
                break;
            case CssValueKeyword.Center:
                break;
            default:
                return null;
        }

        return CssKeywordValue.Create(FindKeyword(_stream.ReadAndSkipWhiteSpace().Text.Span).GetValueOrDefault());
    }

    private bool IsAtIdentifier()
    {
        return _stream.Peek().Kind is CssTokenKind.Identifier;
    }

    // Whether a third value is possible after a side with an offset, or after two sides.
    private bool CanContinue(CssValue first, CssValue second)
    {
        if (first is not CssKeywordValue firstSide)
        {
            return false;
        }

        var lastSide = second as CssKeywordValue ?? firstSide;
        return second is CssKeywordValue != IsAtIdentifier() && lastSide.Keyword is not CssValueKeyword.Center;
    }

    private static void SetSingle(CssValue value, out CssValue x, out CssValue y)
    {
        var center = CssKeywordValue.Create(CssValueKeyword.Center);
        var isVertical = IsVerticalSide(value);
        x = isVertical
            ? center
            : value;
        y = isVertical
            ? value
            : center;
    }

    private static void SetPair(CssValue first, CssValue second, out CssValue x, out CssValue y)
    {
        var isReversed = IsVerticalSide(first) || second is CssKeywordValue { Keyword: CssValueKeyword.Left or CssValueKeyword.Right };
        x = isReversed
            ? second
            : first;
        y = isReversed
            ? first
            : second;
    }

    // Combines each side with the offset that follows it.
    private static void SetSides(CssValue?[] values, out CssValue? x, out CssValue? y)
    {
        x = null;
        y = null;
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is not CssKeywordValue { Keyword: not CssValueKeyword.Center } side)
            {
                continue;
            }

            CssValue value = side;
            if (i + 1 < values.Length && values[i + 1] is { } offset and not CssKeywordValue)
            {
                value = new CssPairValue(side, offset, true);
            }

            if (IsVerticalSide(side))
            {
                y = value;
            }
            else
            {
                x = value;
            }
        }

        x ??= CssKeywordValue.Create(CssValueKeyword.Center);
        y ??= CssKeywordValue.Create(CssValueKeyword.Center);
    }

    private static bool IsVerticalSide(CssValue value)
    {
        return value is CssKeywordValue { Keyword: CssValueKeyword.Top or CssValueKeyword.Bottom };
    }
}
