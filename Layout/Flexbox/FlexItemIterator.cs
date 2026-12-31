// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;

namespace HyperText.Layout.Flexbox;

// Goes over the items of a flexbox on a page. Those that continue come first, and then those that
// did not start yet.
internal sealed class FlexItemIterator
{
    private readonly List<FlexPartLine> _lines;
    private readonly bool _isColumn;
    private readonly bool _hasSeenAllItems;

    // The next item of each column after those that continue
    private readonly List<int> _nextItems = [];
    private ImmutableArray<BreakToken> _tokens;
    private int _nextToken;
    private int _nextLine;
    private int _nextItem;
    private FlexPartItem? _next;

    public FlexPartItem Current { get; private set; } = null!;

    // Where the current item continues, or null if it starts
    public BlockBreakToken? Token { get; private set; }

    public int LineIndex { get; private set; }

    public int ItemIndex { get; private set; }

    public bool HasMoreTokens => !_tokens.IsDefault;

    public FlexItemIterator(List<FlexPartLine> lines, BlockBreakToken? token, bool isColumn)
    {
        _lines = lines;
        _isColumn = isColumn;
        if (lines.Count > 0)
        {
            _next = lines[0].Items[0];
            _nextItem = 1;
        }

        if (token is null)
        {
            return;
        }

        _hasSeenAllItems = token.HasSeenAllChildren;
        if (!token.ChildTokens.IsEmpty || _hasSeenAllItems)
        {
            // The next item only follows from the last token.
            _next = null;
            _nextItem = 0;
        }

        if (!token.ChildTokens.IsEmpty)
        {
            _tokens = token.ChildTokens;
        }
    }

    // The argument is true if the last page ended before a whole line, which the token of its first
    // item stands for.
    public bool MoveNext(bool brokeBeforeRow)
    {
        Token = null;
        if (!HasMoreTokens)
        {
            if (_next is null)
            {
                return false;
            }

            SetCurrent(_next);
            _next = FindNext(null);
            return true;
        }

        if (_nextToken >= _tokens.Length)
        {
            return false;
        }

        var token = (BlockBreakToken)_tokens[_nextToken];
        _nextToken++;
        var item = FindNext(token.Box) ?? throw new InvalidOperationException("The item does not belong to the flexbox.");
        if (_isColumn)
        {
            while (_nextItems.Count <= _nextLine)
            {
                _nextItems.Add(0);
            }

            _nextItems[_nextLine] = _nextItem;
        }

        SetCurrent(item);
        Token = token;
        if (_nextToken == _tokens.Length)
        {
            FinishTokens(brokeBeforeRow);
        }

        return true;
    }

    public void MoveToNextLine()
    {
        if (_nextItem == 0)
        {
            return;
        }

        _nextLine++;
        FindFirstItem();
        if (!HasMoreTokens)
        {
            _next = FindNext(null);
        }
    }

    public bool HasNextItemInLine(int line)
    {
        return line == _nextLine && _next is not null;
    }

    private void SetCurrent(FlexPartItem item)
    {
        Current = item;
        ItemIndex = _nextItem - 1;
        LineIndex = _nextLine;
    }

    private void FinishTokens(bool brokeBeforeRow)
    {
        if (!_isColumn && (ItemIndex != 0 || Token is not { IsBreakBefore: true } || !brokeBeforeRow))
        {
            // All items of a line have started on the same page. Those that do not have a token are
            // complete.
            _tokens = default;
            MoveToNextLine();
            return;
        }

        if (_hasSeenAllItems)
        {
            return;
        }

        if (_isColumn)
        {
            _nextLine = 0;
            _nextItem = _nextItems[0];
        }

        _next = FindNext(null);
        _tokens = default;
    }

    // Finds the next item that did not start yet, or the one with this box.
    private FlexPartItem? FindNext(LayoutBox? box)
    {
        var hasStartedAgain = false;
        while (true)
        {
            while (_nextLine < _lines.Count)
            {
                var line = _lines[_nextLine];
                if (!line.HasSeenAllItems || box is not null)
                {
                    while (_nextItem < line.Items.Count)
                    {
                        var item = line.Items[_nextItem];
                        _nextItem++;
                        if (box is null || item.Box == box)
                        {
                            return item;
                        }
                    }
                }

                // The later columns do not have a token, so they are complete.
                if (_isColumn && box is null && _nextLine == _nextItems.Count - 1)
                {
                    break;
                }

                _nextLine++;
                FindFirstItem();
            }

            if (box is null || _nextItems.Count == 0 || hasStartedAgain)
            {
                return null;
            }

            // The token can belong to an earlier column than the one before.
            hasStartedAgain = true;
            _nextLine = 0;
            _nextItem = _nextItems[0];
        }
    }

    private void FindFirstItem()
    {
        _nextItem = _nextLine < _nextItems.Count
            ? _nextItems[_nextLine]
            : 0;
    }
}
