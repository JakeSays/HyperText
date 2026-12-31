// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Images in the place of borders.
internal sealed partial class CssValueReader
{
    // Reads the source, the repetition, and the numbers "slice / width / outset" in any order.
    public CssBorderImageValue? ReadBorderImage(bool isAlwaysFilled)
    {
        CssValue? source = null;
        CssImageSliceValue? slice = null;
        CssSidesValue? width = null;
        CssSidesValue? outset = null;
        CssPairValue? repeat = null;
        while (true)
        {
            if (source is null && ReadImageOrNone() is { } newSource)
            {
                source = newSource;
            }
            else if (repeat is null && ReadBorderImageRepeat() is { } newRepeat)
            {
                repeat = newRepeat;
            }
            else if (slice is null && ReadBorderImageSlice(isAlwaysFilled) is { } newSlice)
            {
                slice = newSlice;
                if (!SkipSlash())
                {
                    continue;
                }

                // The width can be missing, but not the last value.
                width = ReadBorderImageWidth();
                if (SkipSlash())
                {
                    outset = ReadBorderImageOutset();
                    if (outset is null)
                    {
                        return null;
                    }
                }
                else if (width is null)
                {
                    return null;
                }
            }
            else
            {
                break;
            }
        }

        return source is null && repeat is null && slice is null
            ? null
            : new CssBorderImageValue(source, slice, width, outset, repeat);
    }

    // The old property has all parts in a single value.
    private CssBorderImageValue? ReadOldBorderImage()
    {
        return ReadBorderImage(true);
    }

    // The image of a box in a mirror at one of its sides. As in Chromium, a document cannot use the
    // word "none", although it is the initial value.
    private CssValue? ReadReflection()
    {
        if (_mode is CssValueMode.BuiltIn && ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        if (ReadKeyword(CssValueKeyword.Above, CssValueKeyword.Below, CssValueKeyword.Left, CssValueKeyword.Right) is not { } side)
        {
            return null;
        }

        return ReadAnyLengthOrPercentage() is { } distance
            ? CreateSpaceList(side, distance, ReadOldBorderImage())
            : CreateSpaceList(side, CssNumericValue.Create(0, CssUnit.Pixel));
    }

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
