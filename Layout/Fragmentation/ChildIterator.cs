// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Fragmentation;

// Goes over the children of a block. After a break, those that continue come first, and then those
// that did not start yet.
internal struct ChildIterator
{
    private readonly List<LayoutNode> _children;
    private readonly ImmutableArray<BreakToken> _tokens;
    private int _nextToken;
    private int _nextChild;

    public LayoutNode Current { get; private set; }

    // Where the current child continues, or null if it starts
    public BlockBreakToken? Token { get; private set; }

    public ChildIterator(LayoutContainer container, BlockBreakToken? token)
        : this(container, container.Children, token)
    {
    }

    // This is for a container that lays out its children in another order.
    public ChildIterator(LayoutContainer container, List<LayoutNode> children, BlockBreakToken? token)
    {
        _children = children;
        _tokens = token?.ChildTokens ?? [];
        Current = container;
        if (token is { HasSeenAllChildren: true })
        {
            _nextChild = _children.Count;
        }
        else if (_tokens is [.., BlockBreakToken last])
        {
            _nextChild = children.IndexOf(FindChild(container, last.Box)) + 1;
        }
    }

    public bool MoveNext()
    {
        if (_nextToken < _tokens.Length)
        {
            Token = (BlockBreakToken)_tokens[_nextToken];
            Current = Token.Box;
            _nextToken++;
            return true;
        }

        Token = null;
        if (_nextChild >= _children.Count)
        {
            return false;
        }

        Current = _children[_nextChild];
        _nextChild++;
        return true;
    }

    // Floating boxes can be in an inline element.
    private static LayoutNode FindChild(LayoutContainer container, LayoutBox box)
    {
        LayoutNode node = box;
        while (node.Parent is { } parent && parent != container)
        {
            node = parent;
        }

        return node;
    }
}
