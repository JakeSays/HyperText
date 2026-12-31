// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Positions;

// Finds positions in a single line.
internal sealed class LinePositionFinder
{
    private readonly BoxFragment _box;
    private readonly InlineContent _content;
    private readonly LineItem _line;
    private readonly bool _isRightToLeft;

    // The texts and boxes of the line from the left to the right. Generated content does not count.
    private readonly List<LineItem> _leaves = [];

    private readonly List<LineItem> _floats = [];

    // The annotations of the line. Each of them is a line of its own.
    private readonly List<LinePositionFinder> _annotations = [];

    // Whether anything in the line can contain a position.
    public bool HasContent => _leaves.Count > 0;

    public LinePositionFinder(BoxFragment box, int lineIndex)
    {
        _box = box;
        _content = ((LayoutBlock)box.Node).InlineContent;
        _line = box.Lines[lineIndex];
        _isRightToLeft = box.Style.Direction.IsRightToLeft;
        var i = lineIndex + 1;
        while (i <= lineIndex + _line.DescendantCount)
        {
            var item = box.Lines[i];
            if (item.Kind is LineItemKind.Annotation)
            {
                _annotations.Add(new LinePositionFinder(box, i));
                i += item.DescendantCount + 1;
                continue;
            }

            i++;
            if (!IsLeaf(item))
            {
                continue;
            }

            if (item.Node.IsFloating)
            {
                _floats.Add(item);
            }
            else
            {
                _leaves.Add(item);
            }
        }
    }

    // The position that is closest to the point in the direction of the line. The point starts at
    // the corner of the block.
    public DomPosition? FindClosest(PhysicalOffset point)
    {
        var place = GetInlineRect(new PhysicalRect(point, PositionFinder.Pixel)).Offset.Inline;
        var before = -1;
        var after = -1;
        var endBefore = LayoutUnit.Minimum;
        var startAfter = LayoutUnit.Maximum;
        for (var i = 0; i < _leaves.Count; i++)
        {
            var rect = GetInlineRect(_leaves[i].Rect);
            if (place < rect.Offset.Inline)
            {
                if (rect.Offset.Inline < startAfter)
                {
                    startAfter = rect.Offset.Inline;
                    after = i;
                }
            }
            else if (place >= rect.InlineEnd)
            {
                if (rect.InlineEnd > endBefore)
                {
                    endBefore = rect.InlineEnd;
                    before = i;
                }
            }
            else if (FindInLeaf(i, point) is { } position)
            {
                return position;
            }
        }

        // The point never moves to a floating box, but it can be inside of one.
        foreach (var item in _floats)
        {
            var rect = GetInlineRect(item.Rect);
            if (place >= rect.Offset.Inline && place < rect.InlineEnd && PositionFinder.Find(item.Box!, point - item.Rect.Offset) is { } position)
            {
                return position;
            }
        }

        if (after >= 0 && FindInLeaf(after, point) is { } nextPosition)
        {
            return nextPosition;
        }

        return before >= 0
            ? FindInLeaf(before, point)
            : null;
    }

    // The position at the point in one of the texts of the line, or null if none of them contains
    // the point.
    public DomPosition? FindInText(LayoutText node, PhysicalOffset point)
    {
        for (var i = 0; i < _leaves.Count; i++)
        {
            if (_leaves[i].Node == node && IsTouched(_leaves[i].Rect, point))
            {
                return FindInLeaf(i, point);
            }
        }

        foreach (var annotation in _annotations)
        {
            if (annotation.FindInText(node, point) is { } position)
            {
                return position;
            }
        }

        return null;
    }

    // Whether the pixel with the point contains a part of the area.
    private static bool IsTouched(PhysicalRect rect, PhysicalOffset point)
    {
        var x = MathF.Floor(point.Left.ToSingle());
        var y = MathF.Floor(point.Top.ToSingle());
        return x >= MathF.Floor(rect.Left.ToSingle())
            && y >= MathF.Floor(rect.Top.ToSingle())
            && x < MathF.Ceiling(rect.Right.ToSingle())
            && y < MathF.Ceiling(rect.Bottom.ToSingle());
    }

    public DomPosition? FindStart()
    {
        var index = _isRightToLeft
            ? FindLastLeaf()
            : FindFirstLeaf();
        if (index < 0)
        {
            return null;
        }

        var leaf = _leaves[index];
        if (leaf.Kind is not LineItemKind.Text || leaf.Node.Source is not CharacterData)
        {
            var owner = FindOwner(leaf);
            return owner.Source is { } source
                ? PositionFinder.FindBeside(source, true)
                : PositionFinder.FindStart(owner);
        }

        return leaf.IsRightToLeft == _isRightToLeft
            ? FindInText(index, leaf.Characters.Start)
            : FindInText(index, leaf.Characters.End);
    }

    public DomPosition? FindEnd()
    {
        var index = _isRightToLeft
            ? FindFirstLeaf()
            : FindLastLeaf();
        if (index < 0)
        {
            return null;
        }

        var leaf = _leaves[index];
        if (leaf.Kind is not LineItemKind.Text || leaf.Node.Source is not CharacterData)
        {
            var owner = FindOwner(leaf);
            return owner.Source is { } source
                ? PositionFinder.FindBeside(source, source is LineBreakElement)
                : PositionFinder.FindEnd(owner);
        }

        // The end of a line is before its line break.
        return leaf.IsRightToLeft == _isRightToLeft && !leaf.IsLineBreak
            ? FindInText(index, leaf.Characters.End)
            : FindInText(index, leaf.Characters.Start);
    }

    private static bool IsLeaf(LineItem item)
    {
        switch (item.Kind)
        {
            case LineItemKind.Line:
            case LineItemKind.Annotation:
            case LineItemKind.GeneratedText:
                return false;
            case LineItemKind.Text:
                return item.Node is { Source: not null, PseudoElement: null };
            case LineItemKind.Box:
                return item.Box is { IsInlineBox: false } && FindOwner(item) is { Source: not null, PseudoElement: null };
            default:
                throw new ArgumentOutOfRangeException(nameof(item), item.Kind, "The kind is not defined.");
        }
    }

    // The element of a box in a line. A block between two lines is inside of an anonymous one.
    private static LayoutNode FindOwner(LineItem item)
    {
        return item.Node is LayoutBlock { IsBlockInInline: true, Children: [var block, ..] }
            ? block
            : item.Node;
    }

    private LogicalRect GetInlineRect(PhysicalRect rect)
    {
        return _box.Style.Direction.ToLogical(rect, _line.Rect.Size);
    }

    // A line break only counts if the line does not contain anything else.
    private int FindFirstLeaf()
    {
        for (var i = 0; i < _leaves.Count - 1; i++)
        {
            if (!_leaves[i].IsLineBreak)
            {
                return i;
            }
        }

        return _leaves.Count - 1;
    }

    private int FindLastLeaf()
    {
        var last = -1;
        for (var i = 0; i < _leaves.Count; i++)
        {
            if (_leaves[i].IsLineBreak && last >= 0)
            {
                break;
            }

            last = i;
        }

        return last;
    }

    private DomPosition? FindInLeaf(int index, PhysicalOffset point)
    {
        var leaf = _leaves[index];
        var localPoint = point - leaf.Rect.Offset;
        if (leaf.Box is not { } box)
        {
            var place = leaf.Style.Direction.LineDirection.ToLogical(localPoint, leaf.Rect.Size, default).Inline;
            return FindInText(index, leaf.Shape?.FindNearestCaret(place.ToSingle(), _content.Text) ?? leaf.Characters.Start);
        }

        if (box.Node is LayoutReplaced)
        {
            var lineRect = box.Style.Direction.ToLogical(_line.Rect.Move(default(PhysicalOffset) - leaf.Rect.Offset), leaf.Rect.Size);
            return PositionFinder.FindBesideImage(box, localPoint, lineRect.Offset.Block, lineRect.BlockEnd, leaf.IsRightToLeft);
        }

        return box.Node is LayoutBlock { IsBlockInInline: true }
            ? PositionFinder.Find(box, localPoint)
            : FindOutsideOfBox(box, localPoint, leaf.IsRightToLeft) ?? PositionFinder.Find(box, localPoint);
    }

    // A point outside of a box in a line is at one of its ends. The direction is that of the text
    // around the box, which can differ from the one in the box. The result is null for a point
    // inside of the box.
    private static DomPosition? FindOutsideOfBox(BoxFragment box, PhysicalOffset point, bool isRightToLeft)
    {
        var direction = new CssWritingDirection(box.Style.Direction.WritingMode, isRightToLeft);
        var place = direction.ToLogical(point, box.Size, default);
        var size = direction.ToLogical(box.Size);
        if (place.Inline < LayoutUnit.Zero)
        {
            return PositionFinder.FindStart(box.Node);
        }

        if (place.Inline >= size.Inline)
        {
            return PositionFinder.FindEnd(box.Node);
        }

        if (place.Block < LayoutUnit.Zero)
        {
            return PositionFinder.FindStart(box.Node);
        }

        return place.Block >= size.Block
            ? PositionFinder.FindEnd(box.Node)
            : null;
    }

    // Between two texts with different directions, the same place on the screen stands for two
    // positions. The one that continues the direction of the paragraph counts.
    private DomPosition? FindInText(int index, int character)
    {
        var leaf = _leaves[index];
        if (character > leaf.Characters.Start && character < leaf.Characters.End)
        {
            return FindInDocument(leaf, character);
        }

        var isAtStart = character == leaf.Characters.Start;
        var isAtLeft = isAtStart != leaf.IsRightToLeft;
        var level = leaf.BidiLevel;

        // The direction away from the side of the leaf, across the leaf itself
        var forward = isAtLeft
            ? 1
            : -1;
        if (leaf.IsRightToLeft == _isRightToLeft)
        {
            return FindAtSide(index, isAtLeft);
        }

        var backwardIndex = Skip(index, -forward);
        if (backwardIndex >= 0 && _leaves[backwardIndex].BidiLevel == level)
        {
            return FindAtSide(index, isAtLeft);
        }

        if (backwardIndex >= 0 && _leaves[backwardIndex].BidiLevel > level)
        {
            var end = backwardIndex;
            for (var i = Skip(end, -forward); i >= 0 && _leaves[i].BidiLevel > level; i = Skip(i, -forward))
            {
                end = i;
            }

            return FindAtSide(end, !isAtLeft);
        }

        var forwardEnd = index;
        for (var i = Skip(index, forward); i >= 0 && _leaves[i].BidiLevel >= level; i = Skip(i, forward))
        {
            forwardEnd = i;
        }

        return leaf.IsRightToLeft == _leaves[forwardEnd].IsRightToLeft
            ? FindAtSide(forwardEnd, !isAtLeft)
            : FindAtSide(forwardEnd, isAtLeft);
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

    private DomPosition? FindAtSide(int index, bool isLeft)
    {
        var leaf = _leaves[index];
        var isAtStart = isLeft != leaf.IsRightToLeft;
        if (leaf.Kind is not LineItemKind.Text)
        {
            return FindOwner(leaf).Source is { } source
                ? PositionFinder.FindBeside(source, isAtStart)
                : null;
        }

        var character = isAtStart
            ? leaf.Characters.Start
            : leaf.Characters.End;
        return FindInDocument(leaf, character);
    }

    // Two texts can meet at the place. The result is in the one that the leaf belongs to.
    private DomPosition? FindInDocument(LineItem leaf, int character)
    {
        return _content.Map.FindPosition(character, character == leaf.Characters.End);
    }
}
