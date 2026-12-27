// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using Std.Html.Css.Values;

namespace Std.Html.Css.Properties;

// Images in the place of borders.
internal sealed partial class CssValueReader
{
    private CssValue? ReadBorderImageSlice()
    {
        return ReadBorderImageSlice(false);
    }

    // The word "fill" can be in front of the numbers or after them.
    public CssImageSliceValue? ReadBorderImageSlice(bool isAlwaysFilled)
    {
        var start = _stream.Position;
        var isFilled = SkipKeyword(CssValueKeyword.Fill);
        var offsets = ReadSides(() => ReadPercentage(CssNumberRange.NonNegative) ?? ReadNumber(CssNumberRange.NonNegative));
        if (offsets is null)
        {
            _stream.Restore(start);
            return null;
        }

        if (SkipKeyword(CssValueKeyword.Fill))
        {
            if (isFilled)
            {
                _stream.Restore(start);
                return null;
            }

            isFilled = true;
        }

        return new CssImageSliceValue(offsets, isFilled || isAlwaysFilled);
    }

    public CssSidesValue? ReadBorderImageWidth()
    {
        return ReadSides(() => ReadNumber(CssNumberRange.NonNegative)
            ?? ReadLengthOrPercentage(CssNumberRange.NonNegative)
            ?? ReadKeyword(CssValueKeyword.Auto));
    }

    public CssSidesValue? ReadBorderImageOutset()
    {
        return ReadSides(() => ReadNumber(CssNumberRange.NonNegative) ?? ReadLength(CssNumberRange.NonNegative));
    }

    public CssPairValue? ReadBorderImageRepeat()
    {
        if (ReadRepetition() is not { } horizontal)
        {
            return null;
        }

        var vertical = ReadRepetition() ?? horizontal;
        return new CssPairValue(horizontal, vertical);

        CssKeywordValue? ReadRepetition()
        {
            return ReadKeyword(CssValueKeyword.Stretch, CssValueKeyword.Repeat, CssValueKeyword.Space, CssValueKeyword.Round);
        }
    }

    // Reads up to four values for the sides.
    private static CssSidesValue? ReadSides(Func<CssValue?> readSide)
    {
        const int SideCount = 4;
        var sides = ImmutableArray.CreateBuilder<CssValue>(SideCount);
        while (sides.Count < SideCount && readSide() is { } side)
        {
            sides.Add(side);
        }

        return sides.Count == 0
            ? null
            : new CssSidesValue(sides.DrainToImmutable());
    }
}
