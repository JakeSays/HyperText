// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The alignment of the parts of flexible boxes, grids and blocks.
internal sealed partial class CssValueReader
{
    private CssValue? ReadAlignContent()
    {
        return ReadContentAlignment(false);
    }

    private CssValue? ReadJustifyContent()
    {
        // A baseline is only possible in the other direction.
        return IsAtBaseline()
            ? null
            : ReadContentAlignment(true);
    }

    private CssValue? ReadAlignItems()
    {
        return PeekKeyword() is CssValueKeyword.Auto
            ? null
            : ReadSelfAlignment(false, false);
    }

    // The word "legacy" is for old elements such as "<center>".
    private CssValue? ReadJustifyItems()
    {
        if (PeekKeyword() is CssValueKeyword.Auto)
        {
            return null;
        }

        var start = _stream.Position;
        var legacy = ReadKeyword(CssValueKeyword.Legacy);
        var side = ReadKeyword(CssValueKeyword.Center, CssValueKeyword.Left, CssValueKeyword.Right);
        legacy ??= ReadKeyword(CssValueKeyword.Legacy);
        if (legacy is null)
        {
            _stream.Restore(start);
            return ReadSelfAlignment(true, false);
        }

        return side is null
            ? legacy
            : new CssPairValue(legacy, side);
    }

    private CssValue? ReadAlignSelf()
    {
        return ReadSelfAlignment(false, true);
    }

    private CssValue? ReadJustifySelf()
    {
        return ReadSelfAlignment(true, true);
    }

    public bool IsAtBaseline()
    {
        return PeekKeyword() is CssValueKeyword.First or CssValueKeyword.Last or CssValueKeyword.Baseline;
    }

    private CssValue? ReadSelfAlignment(bool allowsSides, bool allowsAnchor)
    {
        if (ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.Normal, CssValueKeyword.Stretch) is { } simple)
        {
            return simple;
        }

        var preference = ReadKeyword(CssValueKeyword.First, CssValueKeyword.Last);
        if (ReadKeyword(CssValueKeyword.Baseline) is { } baseline)
        {
            return preference is { Keyword: CssValueKeyword.Last }
                ? new CssPairValue(preference, baseline)
                : baseline;
        }

        var overflow = ReadKeyword(CssValueKeyword.Unsafe, CssValueKeyword.Safe);
        var isValid = PeekKeyword() is { } keyword
            && (IsPosition(keyword, allowsSides)
                || keyword is CssValueKeyword.SelfStart or CssValueKeyword.SelfEnd
                || (allowsAnchor && keyword is CssValueKeyword.AnchorCenter));
        return isValid
            ? ReadPositionKeyword(overflow)
            : null;
    }

    private CssValue? ReadContentAlignment(bool allowsSides)
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        var start = _stream.Position;
        var simple = ReadKeyword(
            CssValueKeyword.SpaceBetween,
            CssValueKeyword.SpaceAround,
            CssValueKeyword.SpaceEvenly,
            CssValueKeyword.Stretch);
        if (simple is null)
        {
            // Chromium ignores the word in front of a position.
            SkipKeyword(CssValueKeyword.First);
            simple = ReadKeyword(CssValueKeyword.Baseline);
        }

        if (simple is not null)
        {
            return simple;
        }

        var overflow = ReadKeyword(CssValueKeyword.Unsafe, CssValueKeyword.Safe);
        if (PeekKeyword() is { } keyword && IsPosition(keyword, allowsSides))
        {
            return ReadPositionKeyword(overflow);
        }

        _stream.Restore(start);
        return null;
    }

    private CssValue ReadPositionKeyword(CssKeywordValue? overflow)
    {
        var position = CssKeywordValue.Create(PeekKeyword().GetValueOrDefault());
        _stream.ReadAndSkipWhiteSpace();
        return overflow is null
            ? position
            : new CssPairValue(overflow, position);
    }

    private static bool IsPosition(CssValueKeyword keyword, bool allowsSides)
    {
        return keyword switch
        {
            CssValueKeyword.Start or
            CssValueKeyword.End or
            CssValueKeyword.Center or
            CssValueKeyword.FlowStart or
            CssValueKeyword.FlowEnd or
            CssValueKeyword.FlexStart or
            CssValueKeyword.FlexEnd => true,
            CssValueKeyword.Left or CssValueKeyword.Right => allowsSides,
            _ => false,
        };
    }
}
