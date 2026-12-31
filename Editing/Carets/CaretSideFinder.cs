// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;

namespace HyperText.Editing.Carets;

// Finds the place of the caret where texts with different directions meet. The paragraph goes on at
// the end of a text, even if the text has the other direction. Otherwise, the caret would jump to
// the other side of the text with every space, which follows the paragraph.
internal sealed class CaretSideFinder
{
    // The texts and boxes of the line from the left to the right
    private readonly List<LineItem> _leaves = [];

    private readonly bool _isRightToLeft;

    public CaretSideFinder(BoxFragment box, int lineIndex, int itemIndex)
    {
        _isRightToLeft = box.Style.Direction.IsRightToLeft;
        for (var i = lineIndex + 1; i <= lineIndex + box.Lines[lineIndex].DescendantCount; i++)
        {
            var item = box.Lines[i];
            if (item.Kind is LineItemKind.Annotation)
            {
                // Each annotation is a line of its own. Only the one with the item counts.
                if (i > itemIndex)
                {
                    break;
                }

                _leaves.Clear();
            }
            else if (IsLeaf(item))
            {
                _leaves.Add(item);
            }
        }
    }

    // The result is the side for a caret that is at one side of a text or box.
    public ItemSide Find(ItemSide side)
    {
        var index = _leaves.FindIndex(leaf => leaf.Kind == side.Item.Kind && leaf.Node == side.Item.Node && leaf.Characters.Start == side.Item.Characters.Start);
        if (index < 0)
        {
            return side;
        }

        // The direction away from this side, across the item itself
        var forward = side.IsLeft
            ? 1
            : -1;
        return side.Item.IsRightToLeft == _isRightToLeft
            ? FindInMainDirection(index, forward)
            : FindInOtherDirection(index, forward);
    }

    private static bool IsLeaf(LineItem item)
    {
        return item.Kind switch
        {
            LineItemKind.Line => false,
            LineItemKind.Annotation => false,
            LineItemKind.Text => true,
            LineItemKind.GeneratedText => true,
            LineItemKind.Box => item is { Box.IsInlineBox: false, Node.IsFloatingOrAbsolute: false },
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Kind, "The kind is not defined."),
        };
    }

    // For a text with the direction of the paragraph
    private ItemSide FindInMainDirection(int index, int forward)
    {
        var backward = index - forward;
        if (backward < 0 || backward >= _leaves.Count || IsStartOfOtherDirection(_leaves[index], _leaves[backward], forward))
        {
            return CreateSide(index, -forward);
        }

        var level = _leaves[backward].BidiLevel;
        for (var i = index + forward; i >= 0 && i < _leaves.Count; i += forward)
        {
            if (_leaves[i].BidiLevel < level)
            {
                break;
            }

            if (_leaves[i].BidiLevel == level)
            {
                // Both sides of the text belong to the same text around it.
                return CreateSide(index, -forward);
            }
        }

        var end = index;
        for (var i = backward; i >= 0 && i < _leaves.Count && _leaves[i].BidiLevel >= level; i -= forward)
        {
            end = i;
        }

        return CreateSide(end, -forward);
    }

    // The two directions have different rules in Chrome.
    private static bool IsStartOfOtherDirection(LineItem item, LineItem neighbor, int forward)
    {
        if (forward < 0)
        {
            return neighbor.BidiLevel >= item.BidiLevel;
        }

        return neighbor.IsRightToLeft == item.IsRightToLeft || neighbor.BidiLevel > item.BidiLevel;
    }

    private ItemSide FindInOtherDirection(int index, int forward)
    {
        var level = _leaves[index].BidiLevel;
        var backward = Skip(index, -forward);
        if (backward < 0 || _leaves[backward].BidiLevel < level)
        {
            // The start is at the other side of everything with this direction, and so is the end.
            var end = index;
            for (var i = Skip(index, forward); i >= 0 && _leaves[i].BidiLevel >= level; i = Skip(i, forward))
            {
                end = i;
            }

            return CreateSide(end, forward);
        }

        // A text can contain another one with the direction of the paragraph.
        var innerEnd = index;
        for (var i = backward; i >= 0 && _leaves[i].BidiLevel > level; i = Skip(i, -forward))
        {
            innerEnd = i;
        }

        return CreateSide(innerEnd, -forward);
    }

    // The next leaf in a direction that is not a line break, or -1
    private int Skip(int index, int step)
    {
        var next = index + step;
        while (next >= 0 && next < _leaves.Count && _leaves[next].IsLineBreak)
        {
            next += step;
        }

        return next < _leaves.Count
            ? next
            : -1;
    }

    private ItemSide CreateSide(int index, int direction)
    {
        return new ItemSide(_leaves[index], direction < 0);
    }
}
