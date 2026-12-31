// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Boxes that scroll, and touch screens.
internal sealed partial class CssValueReader
{
    private CssValue? ReadScrollMarkerGroup()
    {
        var position = ReadKeyword(CssValueKeyword.None, CssValueKeyword.After, CssValueKeyword.Before);
        if (position is null or { Keyword: CssValueKeyword.None } || _stream.IsAtEnd)
        {
            return position;
        }

        return ReadKeyword(CssValueKeyword.Tabs, CssValueKeyword.Links) is { } mode
            ? new CssPairValue(position, mode, true)
            : null;
    }

    private CssPairValue? ReadScrollSnapAlign()
    {
        if (ReadPlace() is not { } block)
        {
            return null;
        }

        var inline = ReadPlace() ?? block;
        return new CssPairValue(block, inline);

        CssKeywordValue? ReadPlace()
        {
            return ReadKeyword(CssValueKeyword.None, CssValueKeyword.Start, CssValueKeyword.End, CssValueKeyword.Center);
        }
    }

    // The word "proximity" is the default, so the text does not contain it.
    private CssValue? ReadScrollSnapType()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var axis = ReadKeyword(
            CssValueKeyword.X,
            CssValueKeyword.Y,
            CssValueKeyword.Block,
            CssValueKeyword.Inline,
            CssValueKeyword.Both,
            CssValueKeyword.Pair);
        if (axis is null || SkipKeyword(CssValueKeyword.Proximity))
        {
            return axis;
        }

        return CreateSpaceList(axis, ReadKeyword(CssValueKeyword.Mandatory));
    }

    // The colors of the part that moves and of the part behind it
    private CssValue? ReadScrollbarColor()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        return ReadColor() is { } thumb && ReadColor() is { } track
            ? CreateList(thumb, track)
            : null;
    }

    private CssValue? ReadScrollbarGutter()
    {
        if (ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        var edges = ReadKeyword(CssValueKeyword.BothEdges);
        var stable = ReadKeyword(CssValueKeyword.Stable);
        edges ??= ReadKeyword(CssValueKeyword.BothEdges);
        return stable is null
            ? null
            : CreateSpaceList(stable, edges);
    }

    // What the browser does with the movement of a finger. The words can be in any order in the
    // source, but not in the value.
    private CssValue? ReadTouchAction()
    {
        if (ReadKeyword(CssValueKeyword.Auto, CssValueKeyword.None, CssValueKeyword.Manipulation) is { } keyword)
        {
            return keyword;
        }

        const int MaximumWordCount = 3;
        CssKeywordValue? horizontal = null;
        CssKeywordValue? vertical = null;
        CssKeywordValue? zoom = null;
        for (var i = 0; i < MaximumWordCount; i++)
        {
            horizontal ??= ReadKeyword(CssValueKeyword.PanX, CssValueKeyword.PanLeft, CssValueKeyword.PanRight);
            vertical ??= ReadKeyword(CssValueKeyword.PanY, CssValueKeyword.PanUp, CssValueKeyword.PanDown);
            zoom ??= ReadKeyword(CssValueKeyword.PinchZoom);
        }

        return CreateSpaceList(horizontal, vertical, zoom);
    }
}
