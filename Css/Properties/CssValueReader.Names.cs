// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The identifiers of rules and of parts of an animation.
internal sealed partial class CssValueReader
{
    // Two of these systems do not work with a single symbol.
    private const int MinimumDigitCount = 2;

    // The words of a condition cannot be the name of a container.
    public string? ReadContainerName()
    {
        ref readonly var token = ref _stream.Peek();
        var isReserved = token.Kind is CssTokenKind.Identifier && IsConditionWord(token.Text.Span);
        return isReserved
            ? null
            : ReadIdentifier()?.Name;
    }

    private CssValue? ReadContainerNames()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var names = ImmutableArray.CreateBuilder<CssValue>();
        while (ReadContainerName() is { } name)
        {
            names.Add(new CssIdentifierValue(name));
        }

        return CreateSpaceList([.. names]);
    }

    // The words can be in any order in the source, but not in the value.
    private CssValue? ReadContainerType()
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        CssKeywordValue? size = null;
        CssKeywordValue? scrollState = null;
        CssKeywordValue? anchored = null;
        const int MaximumWordCount = 3;
        for (var i = 0; i < MaximumWordCount; i++)
        {
            size ??= ReadKeyword(CssValueKeyword.Size, CssValueKeyword.InlineSize);
            scrollState ??= ReadKeyword(CssValueKeyword.ScrollState);
            anchored ??= ReadKeyword(CssValueKeyword.Anchored);
        }

        return CreateSpaceList(size, scrollState, anchored);
    }

    private CssValue? ReadPageName()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto) ?? ReadIdentifier();
    }

    // The part of the scrolling that an animation belongs to.
    public CssKeywordValue? ReadTimelineRangeName()
    {
        return ReadKeyword(
            CssValueKeyword.Contain,
            CssValueKeyword.Cover,
            CssValueKeyword.Entry,
            CssValueKeyword.EntryCrossing,
            CssValueKeyword.Exit,
            CssValueKeyword.ExitCrossing,
            CssValueKeyword.Scroll);
    }

    public CssIdentifierValue? ReadCounterStyleName()
    {
        return PeekKeyword() is not CssValueKeyword.None && ReadIdentifier() is { } name
            ? new CssIdentifierValue(CssCounterStyles.NormalizeName(name.Name))
            : null;
    }

    // Reads a counter style that does not belong to a rule: symbols(cyclic "*" "+").
    public CssFunctionValue? ReadCounterSymbols()
    {
        return PeekFunction() is CssValueKeyword.Symbols
            ? ReadFunction(ReadArguments)
            : null;

        CssFunctionValue? ReadArguments()
        {
            var arguments = ImmutableArray.CreateBuilder<CssValue>();
            var system = ReadKeyword(
                CssValueKeyword.Cyclic,
                CssValueKeyword.Numeric,
                CssValueKeyword.Alphabetic,
                CssValueKeyword.Symbolic,
                CssValueKeyword.Fixed);

            // The text does not contain the default.
            if (system is not (null or { Keyword: CssValueKeyword.Symbolic }))
            {
                arguments.Add(system);
            }

            var symbolCount = 0;
            while (ReadString() is { } symbol)
            {
                arguments.Add(symbol);
                symbolCount++;
            }

            var minimumCount = system is { Keyword: CssValueKeyword.Alphabetic or CssValueKeyword.Numeric }
                ? MinimumDigitCount
                : 1;
            return symbolCount < minimumCount
                ? null
                : new CssFunctionValue(CssValueKeyword.Symbols, arguments.DrainToImmutable(), CssListSeparator.Space);
        }
    }

    private static bool IsConditionWord(ReadOnlySpan<char> word)
    {
        return word.Equals("none", StringComparison.OrdinalIgnoreCase)
            || word.Equals("not", StringComparison.OrdinalIgnoreCase)
            || word.Equals("and", StringComparison.OrdinalIgnoreCase)
            || word.Equals("or", StringComparison.OrdinalIgnoreCase);
    }
}
