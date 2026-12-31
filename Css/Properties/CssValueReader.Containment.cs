// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// How far an element is independent of the rest of the document, and the size of a page.
internal sealed partial class CssValueReader
{
    private CssValue? ReadContain()
    {
        if (ReadKeyword(CssValueKeyword.None, CssValueKeyword.Strict, CssValueKeyword.Content) is { } keyword)
        {
            return keyword;
        }

        const int MaximumWordCount = 4;
        CssKeywordValue? size = null;
        CssKeywordValue? layout = null;
        CssKeywordValue? style = null;
        CssKeywordValue? paint = null;
        for (var i = 0; i < MaximumWordCount; i++)
        {
            size ??= ReadKeyword(CssValueKeyword.Size, CssValueKeyword.InlineSize);
            layout ??= ReadKeyword(CssValueKeyword.Layout);
            style ??= ReadKeyword(CssValueKeyword.Style);
            paint ??= ReadKeyword(CssValueKeyword.Paint);
        }

        return CreateSpaceList(size, layout, style, paint);
    }

    // Which margins at the edges of the box disappear. Chromium does not support "!important" here.
    private CssValue? ReadMarginTrim()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var both = ReadKeyword(CssValueKeyword.Block);
        if (both is null)
        {
            var end = ReadKeyword(CssValueKeyword.BlockEnd);
            var start = ReadKeyword(CssValueKeyword.BlockStart);
            end ??= ReadKeyword(CssValueKeyword.BlockEnd);
            both = start is not null && end is not null
                ? CssKeywordValue.Create(CssValueKeyword.Block)
                : start ?? end;
        }

        return _stream.IsAtEnd
            ? both
            : null;
    }

    // How far the content is visible outside of the box, starting at one of its edges.
    private CssValue? ReadOverflowClipMargin()
    {
        if (_stream.Peek().Kind is not (CssTokenKind.Identifier or CssTokenKind.Dimension))
        {
            return null;
        }

        var box = ReadBackgroundBox();
        var length = ReadLength(CssNumberRange.All);
        box ??= ReadBackgroundBox();
        if (box is { Keyword: CssValueKeyword.PaddingBox })
        {
            return length ?? CssNumericValue.Create(0, CssUnit.Pixel);
        }

        return box is not null && IsZeroLength(length)
            ? box
            : CreateSpaceList(box, length);
    }

    // The size of a printed page: lengths, or the name of a paper size with its direction.
    private CssValue? ReadSize()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        if (ReadNonNegativeLength() is { } width)
        {
            return CreateSpaceList(width, ReadNonNegativeLength());
        }

        var paper = ReadPaperSize();
        var orientation = ReadKeyword(CssValueKeyword.Portrait, CssValueKeyword.Landscape);
        paper ??= ReadPaperSize();
        return paper is not null && orientation is { Keyword: CssValueKeyword.Portrait }
            ? paper
            : CreateSpaceList(paper, orientation);

        CssKeywordValue? ReadPaperSize()
        {
            return ReadKeyword(
                CssValueKeyword.A3,
                CssValueKeyword.A4,
                CssValueKeyword.A5,
                CssValueKeyword.B4,
                CssValueKeyword.B5,
                CssValueKeyword.JisB4,
                CssValueKeyword.JisB5,
                CssValueKeyword.Ledger,
                CssValueKeyword.Legal,
                CssValueKeyword.Letter);
        }
    }

    // The names of properties that a script will change soon. Any name is possible, except those
    // with another meaning.
    private CssValue? ReadWillChange()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto) ?? ReadCommaList(ReadSingleChange);

        CssValue? ReadSingleChange()
        {
            if (ReadKeyword(CssValueKeyword.Contents, CssValueKeyword.ScrollPosition) is { } keyword)
            {
                return keyword;
            }

            ref readonly var token = ref _stream.Peek();
            var isReserved = PeekKeyword() is CssValueKeyword.None or CssValueKeyword.All or CssValueKeyword.Auto
                || (token.Kind is CssTokenKind.Identifier && token.Text.Span.Equals("will-change", StringComparison.OrdinalIgnoreCase));
            return isReserved
                ? null
                : ReadIdentifier();
        }
    }

    // How much of the brightness of a screen an image can use.
    private CssValue? ReadDynamicRangeLimit()
    {
        return PeekFunction() is CssValueKeyword.DynamicRangeLimitMix
            ? ReadFunction(ReadArguments)
            : ReadKeyword(CssValueKeyword.Standard, CssValueKeyword.NoLimit, CssValueKeyword.Constrained);

        CssFunctionValue? ReadArguments()
        {
            var limits = ImmutableArray.CreateBuilder<CssValue>();
            var areAllZero = true;
            do
            {
                if (ReadDynamicRangeLimit() is not { } limit
                    || ReadPercentage(CssNumberRange.NonNegative) is not { } percentage
                    || percentage is CssNumericValue { Number: > FullPercentage })
                {
                    return null;
                }

                areAllZero &= IsZero(percentage);
                limits.Add(CreateList(limit, percentage));
            }
            while (SkipComma());

            return areAllZero
                ? null
                : new CssFunctionValue(CssValueKeyword.DynamicRangeLimitMix, limits.DrainToImmutable());
        }
    }
}
