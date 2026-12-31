// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;

namespace HyperText.Layout.Columns;

// Goes over the parts of an element with columns: content in columns, and the elements with
// "column-span: all" between them.
internal sealed class ColumnPartIterator
{
    private readonly LayoutBox _content;

    // What the previous page left over, if the columns continue from there
    private ImmutableArray<BreakToken> _tokens;
    private int _tokenIndex;
    private LayoutBox? _nextSpanner;
    private BlockBreakToken? _nextColumnToken;

    // The element with "column-span: all", or null if columns follow
    public LayoutBox? Spanner { get; private set; }

    // Where the part continues, or null if it starts
    public BlockBreakToken? Token { get; private set; }

    public bool IsFinished { get; private set; }

    public ColumnPartIterator(LayoutBox content, BlockBreakToken? token)
    {
        _content = content;
        _tokens = token?.ChildTokens ?? [];
        Update();
        IsFinished = token is { IsBreakInside: true, HasSeenAllChildren: true } && Token is null;
    }

    public void MoveNext()
    {
        if (IsFinished)
        {
            return;
        }

        SelectNext();
        if (!IsFinished)
        {
            Update();
        }
    }

    // Goes on with this element. The token contains the place where the columns continue after it,
    // if there is more content.
    public void MoveToSpanner(LayoutBox spanner, BlockBreakToken? nextColumnToken)
    {
        Restart(spanner, nextColumnToken);
    }

    public void MoveToColumns(BlockBreakToken token)
    {
        Restart(null, token);
    }

    // Elements with "column-span: all" that directly follow each other do not have columns between
    // them.
    private static LayoutBox? FindNextSpanner(LayoutBox spanner)
    {
        var siblings = spanner.Parent!.Children;
        for (var i = siblings.IndexOf(spanner) + 1; i < siblings.Count; i++)
        {
            if (siblings[i] is LayoutBox box)
            {
                return box.IsSpanner
                    ? box
                    : null;
            }
        }

        return null;
    }

    private void Restart(LayoutBox? spanner, BlockBreakToken? nextColumnToken)
    {
        _tokens = [];
        _tokenIndex = 0;
        _nextSpanner = spanner;
        _nextColumnToken = nextColumnToken;
        IsFinished = false;
        Update();
    }

    private void Update()
    {
        if (_tokenIndex < _tokens.Length)
        {
            Token = (BlockBreakToken)_tokens[_tokenIndex];
            Spanner = Token.Box == _content
                ? null
                : Token.Box;
            return;
        }

        Spanner = _nextSpanner;
        Token = _nextSpanner is null
            ? _nextColumnToken
            : null;
    }

    private void SelectNext()
    {
        if (_tokenIndex < _tokens.Length)
        {
            _tokenIndex++;
            if (_tokenIndex < _tokens.Length)
            {
                return;
            }
        }

        if (_nextSpanner is not null)
        {
            _nextSpanner = FindNextSpanner(_nextSpanner);
            if (_nextSpanner is not null || _nextColumnToken is not null)
            {
                return;
            }
        }

        IsFinished = true;
    }
}
