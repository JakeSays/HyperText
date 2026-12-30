// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The properties of SVG shapes. Their lengths do not need a unit, as in the attributes with the same names.
internal sealed partial class CssValueReader
{
    private CssValue? ReadSvgLength()
    {
        return ReadSvgLength(CssNumberRange.All);
    }

    private CssValue? ReadNonNegativeSvgLength()
    {
        return ReadSvgLength(CssNumberRange.NonNegative);
    }

    private CssValue? ReadSvgRadius()
    {
        return ReadKeyword(CssValueKeyword.Auto) ?? ReadSvgLength(CssNumberRange.NonNegative);
    }

    private CssValue? ReadBaselineShift()
    {
        return ReadKeyword(CssValueKeyword.Baseline, CssValueKeyword.Sub, CssValueKeyword.Super) ?? ReadSvgLength(CssNumberRange.All);
    }

    private CssValue? ReadSvgLength(CssNumberRange range)
    {
        var mode = _mode;
        _mode = CssValueMode.SvgAttribute;
        var length = ReadLengthOrPercentage(range);
        _mode = mode;
        return length;
    }

    // An address can have a color for the case that the element does not exist.
    private CssValue? ReadSvgPaint()
    {
        if (ReadKeyword(CssValueKeyword.None, CssValueKeyword.ContextFill, CssValueKeyword.ContextStroke) is { } keyword)
        {
            return keyword;
        }

        return ReadUrl() is { } address
            ? CreateSpaceList(address, ReadKeyword(CssValueKeyword.None) ?? ReadColor())
            : ReadColor();
    }

    // The commas between the lengths are optional.
    private CssValue? ReadStrokeDasharray()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var dashes = ImmutableArray.CreateBuilder<CssValue>();
        var needsNext = true;
        while (ReadSvgLength(CssNumberRange.NonNegative) is { } dash)
        {
            dashes.Add(dash);
            needsNext = SkipComma();
        }

        return needsNext
            ? null
            : new CssListValue(CssListSeparator.Comma, dashes.DrainToImmutable());
    }

    private CssValue? ReadMarker()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.None) ?? ReadUrl();
    }

    // The value leaves out the words at the end that follow from the others.
    private CssValue? ReadPaintOrder()
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        var order = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadKeyword(CssValueKeyword.Fill, CssValueKeyword.Stroke, CssValueKeyword.Markers) is { } part)
        {
            if (order.Contains(part))
            {
                return null;
            }

            order.Add(part);
        }

        if (order.Count == 0)
        {
            return null;
        }

        // The usual order is fill, stroke and markers.
        var usualNext = order[0] is CssKeywordValue { Keyword: CssValueKeyword.Fill }
            ? CssValueKeyword.Stroke
            : CssValueKeyword.Fill;
        order.Count = order.Count > 1 && order[1] is CssKeywordValue second && second.Keyword != usualNext
            ? 2
            : 1;
        return CreateSpaceList([.. order]);
    }
}
