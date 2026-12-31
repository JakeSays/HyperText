// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The places of an element relative to its anchor.
internal sealed partial class CssValueReader
{
    // Reads what "@container anchored(fallback: …)" compares with.
    public CssValue? ReadPositionFallback()
    {
        return (CssValue?)ReadPositionTactic() ?? ReadPositionArea(true);
    }

    // The anchor that belongs to the element
    private CssValue? ReadPositionAnchor()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.None, CssValueKeyword.Normal) ?? ReadDashedName();
    }

    private CssValue? ReadPositionArea()
    {
        return ReadKeyword(CssValueKeyword.None) ?? ReadPositionArea(false);
    }

    private CssValue? ReadPositionTryFallbacks()
    {
        return ReadKeyword(CssValueKeyword.None) ?? (CssValue?)ReadCommaList(() => ReadPositionTactic() ?? ReadPositionArea(false));
    }

    // When the element is invisible. The words can be in any order in the source, but not in the
    // value.
    private CssValue? ReadPositionVisibility()
    {
        if (ReadKeyword(CssValueKeyword.Always) is { } always)
        {
            return always;
        }

        const int MaximumWordCount = 3;
        CssKeywordValue? validAnchor = null;
        CssKeywordValue? visibleAnchor = null;
        CssKeywordValue? overflow = null;
        for (var i = 0; i < MaximumWordCount; i++)
        {
            validAnchor ??= ReadKeyword(CssValueKeyword.AnchorValid);
            visibleAnchor ??= ReadVisibleAnchor();
            overflow ??= ReadKeyword(CssValueKeyword.NoOverflow);
        }

        return CreateSpaceList(validAnchor, visibleAnchor, overflow);

        // The plural is the old form.
        CssKeywordValue? ReadVisibleAnchor()
        {
            return SkipKeyword(CssValueKeyword.AnchorsVisible)
                ? CssKeywordValue.Create(CssValueKeyword.AnchorVisible)
                : ReadKeyword(CssValueKeyword.AnchorVisible);
        }
    }

    // The name of an "@position-try" rule, the ways to turn the position around, or both.
    private CssListValue? ReadPositionTactic()
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        var name = ReadDashedIdentifier();
        var flipStart = values.Count;
        while (ReadKeyword(CssValueKeyword.FlipBlock, CssValueKeyword.FlipInline, CssValueKeyword.FlipStart, CssValueKeyword.FlipX, CssValueKeyword.FlipY) is { } flip)
        {
            if (values.Contains(flip))
            {
                // Each word is only possible once.
                return null;
            }

            values.Add(flip);
        }

        if (values.Count > flipStart)
        {
            name ??= ReadDashedIdentifier();
        }

        if (name is not null)
        {
            // The text always starts with the name.
            values.Insert(0, new CssIdentifierValue(name));
        }

        return values.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Space, values.DrainToImmutable());
    }

    // One or two words such as "top left". The word "any" is only possible in a condition.
    private CssValue? ReadPositionArea(bool allowsAny)
    {
        var first = PeekAreaKind(allowsAny);
        if (first is AreaKind.None)
        {
            return null;
        }

        var start = _stream.Position;
        var firstKeyword = PeekKeyword().GetValueOrDefault();
        _stream.ReadAndSkipWhiteSpace();
        var second = PeekAreaKind(allowsAny);
        if (second is AreaKind.None)
        {
            return CssKeywordValue.Create(firstKeyword);
        }

        var secondKeyword = PeekKeyword().GetValueOrDefault();
        _stream.ReadAndSkipWhiteSpace();
        if (first is AreaKind.Vertical or AreaKind.Inline or AreaKind.SelfInline
            || second is AreaKind.Horizontal or AreaKind.Block or AreaKind.SelfBlock)
        {
            (first, second) = (second, first);
            (firstKeyword, secondKeyword) = (secondKeyword, firstKeyword);
        }

        if (!AreCompatible(first, second))
        {
            _stream.Restore(start);
            return null;
        }

        if (firstKeyword == secondKeyword)
        {
            return CssKeywordValue.Create(firstKeyword);
        }

        // A single word has a default for the other direction, so that the text can be shorter.
        var defaultKeyword = allowsAny
            ? CssValueKeyword.Any
            : CssValueKeyword.SpanAll;
        if (firstKeyword == defaultKeyword && !IsRepeatedArea(second))
        {
            return CssKeywordValue.Create(secondKeyword);
        }

        return secondKeyword == defaultKeyword && !IsRepeatedArea(first)
            ? CssKeywordValue.Create(firstKeyword)
            : new CssPairValue(CssKeywordValue.Create(firstKeyword), CssKeywordValue.Create(secondKeyword));
    }

    private static bool AreCompatible(AreaKind first, AreaKind second)
    {
        if (first is AreaKind.General || second is AreaKind.General)
        {
            return true;
        }

        return first switch
        {
            AreaKind.Horizontal => second is AreaKind.Vertical,
            AreaKind.Block => second is AreaKind.Inline,
            AreaKind.SelfBlock => second is AreaKind.SelfInline,
            AreaKind.StartEnd => second is AreaKind.StartEnd,
            AreaKind.SelfStartEnd => second is AreaKind.SelfStartEnd,
            AreaKind.None or AreaKind.General or AreaKind.Vertical or AreaKind.Inline or AreaKind.SelfInline => false,
            _ => throw new ArgumentOutOfRangeException(nameof(first), first, "The kind of area is not defined."),
        };
    }

    // Whether a single word applies to both directions.
    private static bool IsRepeatedArea(AreaKind kind)
    {
        return kind is AreaKind.General or AreaKind.StartEnd or AreaKind.SelfStartEnd;
    }

    private AreaKind PeekAreaKind(bool allowsAny)
    {
        switch (PeekKeyword())
        {
            case CssValueKeyword.Any:
                return allowsAny
                    ? AreaKind.General
                    : AreaKind.None;
            case CssValueKeyword.SpanAll:
            case CssValueKeyword.Center:
                return AreaKind.General;
            case CssValueKeyword.Left:
            case CssValueKeyword.Right:
            case CssValueKeyword.SpanLeft:
            case CssValueKeyword.SpanRight:
            case CssValueKeyword.XStart:
            case CssValueKeyword.XEnd:
            case CssValueKeyword.SpanXStart:
            case CssValueKeyword.SpanXEnd:
            case CssValueKeyword.SelfXStart:
            case CssValueKeyword.SelfXEnd:
            case CssValueKeyword.SpanSelfXStart:
            case CssValueKeyword.SpanSelfXEnd:
                return AreaKind.Horizontal;
            case CssValueKeyword.Top:
            case CssValueKeyword.Bottom:
            case CssValueKeyword.SpanTop:
            case CssValueKeyword.SpanBottom:
            case CssValueKeyword.YStart:
            case CssValueKeyword.YEnd:
            case CssValueKeyword.SpanYStart:
            case CssValueKeyword.SpanYEnd:
            case CssValueKeyword.SelfYStart:
            case CssValueKeyword.SelfYEnd:
            case CssValueKeyword.SpanSelfYStart:
            case CssValueKeyword.SpanSelfYEnd:
                return AreaKind.Vertical;
            case CssValueKeyword.BlockStart:
            case CssValueKeyword.BlockEnd:
            case CssValueKeyword.SpanBlockStart:
            case CssValueKeyword.SpanBlockEnd:
                return AreaKind.Block;
            case CssValueKeyword.InlineStart:
            case CssValueKeyword.InlineEnd:
            case CssValueKeyword.SpanInlineStart:
            case CssValueKeyword.SpanInlineEnd:
                return AreaKind.Inline;
            case CssValueKeyword.SelfBlockStart:
            case CssValueKeyword.SelfBlockEnd:
            case CssValueKeyword.SpanSelfBlockStart:
            case CssValueKeyword.SpanSelfBlockEnd:
                return AreaKind.SelfBlock;
            case CssValueKeyword.SelfInlineStart:
            case CssValueKeyword.SelfInlineEnd:
            case CssValueKeyword.SpanSelfInlineStart:
            case CssValueKeyword.SpanSelfInlineEnd:
                return AreaKind.SelfInline;
            case CssValueKeyword.Start:
            case CssValueKeyword.End:
            case CssValueKeyword.SpanStart:
            case CssValueKeyword.SpanEnd:
                return AreaKind.StartEnd;
            case CssValueKeyword.SelfStart:
            case CssValueKeyword.SelfEnd:
            case CssValueKeyword.SpanSelfStart:
            case CssValueKeyword.SpanSelfEnd:
                return AreaKind.SelfStartEnd;
            default:
                // All other words do not describe an area.
                return AreaKind.None;
        }
    }

    // The words of an area belong to a direction. Two of them have to be for different directions
    // of the same system.
    private enum AreaKind : byte
    {
        None,
        General,
        Horizontal,
        Vertical,
        Inline,
        Block,
        SelfInline,
        SelfBlock,
        StartEnd,
        SelfStartEnd,
    }
}
