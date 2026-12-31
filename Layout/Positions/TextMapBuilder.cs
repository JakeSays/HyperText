// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Positions;

// Remembers where the characters of a block come from, while the block collects them.
internal sealed class TextMapBuilder
{
    private readonly List<TextMapUnit> _units = [];

    // The current node, or null for characters that are not in the document
    private Node? _node;

    // The start of each changed character in the node, or null if the text has the same length as
    // the node
    private int[]? _nodeOffsets;

    // The place in the node where the layout's part of it starts
    private int _nodeStart;

    // The number of characters of the current node so far
    private int _position;
    private int _textLength;
    private bool _isOpen;

    public TextMap Build()
    {
        return new TextMap([.. _units]);
    }

    // The next characters belong to this node.
    public void Enter(LayoutNode node, int[]? nodeOffsets = null)
    {
        _node = node.PseudoElement is null
            ? node.Source
            : null;
        _nodeOffsets = nodeOffsets;
        _nodeStart = (node as LayoutText)?.SourceStart ?? 0;
        _position = 0;
        _isOpen = false;
    }

    // The next characters are not in the document.
    public void AddGenerated(int count)
    {
        _textLength += count;
        _isOpen = false;
    }

    // The last characters, which are not in the document, were not necessary.
    public void RemoveGenerated(int count)
    {
        _textLength -= count;
        _isOpen = false;
    }

    // The next characters of the node remain.
    public void AddKept(int count)
    {
        if (_nodeOffsets is null)
        {
            Add(TextMapKind.Identity, _position, _position + count, count);
            _position += count;
            return;
        }

        var end = _position + count;
        while (_position < end)
        {
            // Several characters with the same origin belong together.
            var next = _position + 1;
            while (next < end && _nodeOffsets[next] == _nodeOffsets[_position])
            {
                next++;
            }

            var nodeStart = _nodeOffsets[_position];
            var nodeEnd = _nodeOffsets[next];
            var kind = next - _position == 1 && nodeEnd - nodeStart == 1
                ? TextMapKind.Identity
                : TextMapKind.Variable;
            Add(kind, nodeStart, nodeEnd, next - _position);
            _position = next;
        }
    }

    // The next characters of the node disappear.
    public void AddCollapsed(int count)
    {
        if (count == 0)
        {
            return;
        }

        Add(TextMapKind.Collapsed, GetNodeOffset(_position), GetNodeOffset(_position + count), 0);
        _position += count;
    }

    // The space at this place disappears after all, because of what follows.
    public void RemoveSpace(int textOffset)
    {
        _textLength--;
        _isOpen = false;
        var index = _units.Count - 1;
        while (index >= 0 && _units[index].TextStart > textOffset)
        {
            _units[index] = Move(_units[index], -1);
            index--;
        }

        if (index < 0 || _units[index].TextEnd <= textOffset)
        {
            return;
        }

        var unit = _units[index];
        var nodeOffset = unit.GetNodeOffset(textOffset);
        _units.RemoveAt(index);
        if (nodeOffset + 1 < unit.NodeEnd)
        {
            _units.Insert(index, new TextMapUnit(unit.Kind, unit.Node, nodeOffset + 1, unit.NodeEnd, textOffset, unit.TextEnd - 1));
        }

        _units.Insert(index, new TextMapUnit(TextMapKind.Collapsed, unit.Node, nodeOffset, nodeOffset + 1, textOffset, textOffset));
        if (textOffset > unit.TextStart)
        {
            _units.Insert(index, new TextMapUnit(unit.Kind, unit.Node, unit.NodeStart, nodeOffset, unit.TextStart, textOffset));
            index++;
        }

        JoinWithNext(index);
        JoinWithNext(index - 1);
    }

    // The space at this place appears again.
    public void RestoreSpace(LayoutNode node, int textOffset)
    {
        _textLength++;
        _isOpen = false;
        for (var i = _units.Count - 1; i >= 0; i--)
        {
            var unit = _units[i];
            if (unit.TextStart != textOffset || unit.TextEnd != textOffset || unit.Node != node.Source)
            {
                if (unit.TextStart < textOffset)
                {
                    return;
                }

                _units[i] = Move(unit, 1);
                continue;
            }

            _units[i] = new TextMapUnit(TextMapKind.Identity, unit.Node, unit.NodeStart, unit.NodeStart + 1, textOffset, textOffset + 1);
            if (unit.NodeEnd - unit.NodeStart > 1)
            {
                var rest = new TextMapUnit(TextMapKind.Collapsed, unit.Node, unit.NodeStart + 1, unit.NodeEnd, textOffset + 1, textOffset + 1);
                _units.Insert(i + 1, rest);
            }

            return;
        }
    }

    private static TextMapUnit Move(TextMapUnit unit, int distance)
    {
        unit.TextStart += distance;
        unit.TextEnd += distance;
        return unit;
    }

    private int GetNodeOffset(int position)
    {
        return _nodeOffsets is null
            ? position
            : _nodeOffsets[position];
    }

    private void Add(TextMapKind kind, int nodeStart, int nodeEnd, int textLength)
    {
        var textStart = _textLength;
        _textLength += textLength;
        if (_node is null)
        {
            return;
        }

        var unit = new TextMapUnit(kind, _node, _nodeStart + nodeStart, _nodeStart + nodeEnd, textStart, _textLength);
        if (_isOpen && _units[^1].CanJoin(unit))
        {
            var last = _units[^1];
            last.NodeEnd = unit.NodeEnd;
            last.TextEnd = _textLength;
            _units[^1] = last;
            return;
        }

        _units.Add(unit);
        _isOpen = true;
    }

    private void JoinWithNext(int index)
    {
        if (index < 0 || index + 1 >= _units.Count || !_units[index].CanJoin(_units[index + 1]))
        {
            return;
        }

        var unit = _units[index];
        unit.NodeEnd = _units[index + 1].NodeEnd;
        unit.TextEnd = _units[index + 1].TextEnd;
        _units[index] = unit;
        _units.RemoveAt(index + 1);
    }
}
