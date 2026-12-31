// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;

namespace HyperText.Style.Anchors;

// The property "position-area": which of the nine areas in and around an anchor a box can use. The
// start is the left or the top side here.
internal readonly struct PositionArea
{
    public AreaSpan Vertical { get; }

    public AreaSpan Horizontal { get; }

    private PositionArea(AreaSpan vertical, AreaSpan horizontal)
    {
        Vertical = vertical;
        Horizontal = horizontal;
    }

    // Whether the value of the property contains an area.
    public static bool IsArea(CssValue value)
    {
        return value is not CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial };
    }

    // The start depends on the direction of the container, or on that of the box itself.
    public static PositionArea Create(CssValue value, CssWritingDirection container, CssWritingDirection self)
    {
        Split(value, out var first, out var second);
        var isFirstHorizontal = IsFirstHorizontal(first, second, container, self);
        var firstSpan = FindSpan(first, isFirstHorizontal, container, self);
        var secondSpan = FindSpan(second, !isFirstHorizontal, container, self);
        return isFirstHorizontal
            ? new PositionArea(secondSpan, firstSpan)
            : new PositionArea(firstSpan, secondSpan);
    }

    // Whether this is the area of a condition such as "fallback: top". In conditions, the word
    // "any" stands for everything in one direction, and a single word such as "top" does not limit
    // the other direction.
    public bool Matches(CssValue condition, CssWritingDirection container, CssWritingDirection self)
    {
        Split(condition, CssValueKeyword.Any, out var first, out var second);
        var isFirstHorizontal = IsFirstHorizontal(first, second, container, self);
        var firstSpan = isFirstHorizontal
            ? Horizontal
            : Vertical;
        var secondSpan = isFirstHorizontal
            ? Vertical
            : Horizontal;
        return (first is CssValueKeyword.Any || FindSpan(first, isFirstHorizontal, container, self) == firstSpan)
            && (second is CssValueKeyword.Any || FindSpan(second, !isFirstHorizontal, container, self) == secondSpan);
    }

    // The words for both directions. A single word can stand for both, or for one of them and all
    // of the other one.
    public static void Split(CssValue value, out CssValueKeyword first, out CssValueKeyword second)
    {
        Split(value, CssValueKeyword.SpanAll, out first, out second);
    }

    // The default is the second word if there is only one, and this belongs to a direction.
    private static void Split(CssValue value, CssValueKeyword defaultWord, out CssValueKeyword first, out CssValueKeyword second)
    {
        switch (value)
        {
            case CssPairValue { First: CssKeywordValue firstWord, Second: CssKeywordValue secondWord }:
                first = firstWord.Keyword;
                second = secondWord.Keyword;
                break;
            case CssKeywordValue word:
                first = word.Keyword;
                second = IsRepeated(first)
                    ? first
                    : defaultWord;
                break;
            default:
                throw new ArgumentException($"The value '{value}' is not an area.", nameof(value));
        }
    }

    // The shortest value for two words
    public static CssValue CreateValue(CssValueKeyword first, CssValueKeyword second)
    {
        if (first == second || (second is CssValueKeyword.SpanAll && !IsRepeated(first)))
        {
            return CssKeywordValue.Create(first);
        }

        return first is CssValueKeyword.SpanAll && !IsRepeated(second)
            ? CssKeywordValue.Create(second)
            : new CssPairValue(CssKeywordValue.Create(first), CssKeywordValue.Create(second));
    }

    // Whether a single word applies to both directions.
    private static bool IsRepeated(CssValueKeyword keyword)
    {
        return AreaWord.Find(keyword) is not { } word || word.IsHorizontal(default, default) is null;
    }

    private static bool IsFirstHorizontal(CssValueKeyword first, CssValueKeyword second, CssWritingDirection container, CssWritingDirection self)
    {
        var firstWord = AreaWord.Find(first);
        var secondWord = AreaWord.Find(second);
        if ((firstWord?.IsHorizontal(container, self) ?? !secondWord?.IsHorizontal(container, self)) is { } isHorizontal)
        {
            return isHorizontal;
        }

        // If both words lack a direction, the first one is for that across the lines.
        var isSelf = firstWord is { IsSelf: true } || secondWord is { IsSelf: true };
        var direction = isSelf
            ? self
            : container;
        return !direction.IsHorizontal;
    }

    private static AreaSpan FindSpan(CssValueKeyword keyword, bool isHorizontal, CssWritingDirection container, CssWritingDirection self)
    {
        if (AreaWord.Find(keyword) is not { } side)
        {
            return keyword is CssValueKeyword.Center
                ? AreaSpan.Center
                : AreaSpan.All;
        }

        var direction = side.IsSelf
            ? self
            : container;
        var isEnd = side.IsEnd != (!side.IsPhysicalSide && direction.IsReversed(isHorizontal));
        if (side.IsSpan)
        {
            return isEnd
                ? AreaSpan.CenterToEnd
                : AreaSpan.StartToCenter;
        }

        return isEnd
            ? AreaSpan.End
            : AreaSpan.Start;
    }
}
