// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// The elements that are open while a line grows. They remain open for the next line. The class also
// finds the height of the line, and the vertical place of everything in it.
internal sealed class LineBoxStack
{
    private readonly FontProvider _fonts;
    private readonly List<InlineBoxState> _states = [];
    private readonly List<LineBox> _boxes = [];
    private List<PlacedRubyColumn>? _rubyColumns;
    private bool _isEmptyLine;
    private bool _hasBlock;

    // The line itself
    public InlineBoxState Line => _states[0];

    // Whether the baseline of the block is in the middle of the letters. All elements in the block
    // have the same one.
    public bool HasCentralBaseline { get; }

    public bool HasRubyColumns => _rubyColumns is { Count: > 0 };

    // The ruby columns in the line. If the base text of a column contains others, the outer one is
    // first. Those in annotations are not here. The list only exists on demand.
    public List<PlacedRubyColumn> RubyColumns => _rubyColumns ??= [];

    public LineBoxStack(FontProvider fonts, bool hasCentralBaseline)
    {
        _fonts = fonts;
        HasCentralBaseline = hasCentralBaseline;
    }

    // Starts a line. In old documents, only text makes a line high.
    public InlineBoxState Begin(ComputedStyle lineStyle, bool isEmptyLine, bool isQuirky, List<LineChild> children)
    {
        _hasBlock = false;
        _isEmptyLine = isEmptyLine;
        if (_states.Count == 0)
        {
            var line = new InlineBoxState(_fonts, lineStyle, HasCentralBaseline);
            _states.Add(line);
            if (!isQuirky)
            {
                line.AddTextMetrics();
            }

            return line;
        }

        foreach (var state in _states)
        {
            state.Start = children.Count;
            if (state.NeedsFragment)
            {
                AddPlaceholder(state, children, false);
            }

            if (isQuirky)
            {
                state.ResetTextMetrics();
            }
            else
            {
                state.Metrics = state.TextMetrics;
            }

            state.HasStartEdge &= state.HasClonedEdges;
        }

        if (Line.Style != lineStyle)
        {
            Line.SetStyle(lineStyle);
            if (!isQuirky)
            {
                Line.ResetTextMetrics();
                Line.AddTextMetrics();
            }
        }

        return _states[^1];
    }

    public InlineBoxState Open(InlineItem item, LinePart part, List<LineChild> children)
    {
        var isElement = item.Kind is InlineItemKind.OpenTag;
        var state = new InlineBoxState(_fonts, item.Style, HasCentralBaseline)
        {
            Start = children.Count,
            Item = item,
            HasStartEdge = true,
            Margins = part.Margins,
            Borders = part.Borders,
            Padding = part.Padding,
            NeedsFragment = isElement && item.NeedsFragment,
        };
        _states.Add(state);
        if (state.NeedsFragment)
        {
            AddPlaceholder(state, children, !item.IsEmpty);
        }

        return state;
    }

    public InlineBoxState Close(ConstraintSpace space, List<LineChild> children)
    {
        _states[^1].HasEndEdge = true;
        End(_states.Count - 1, space, children);
        _states.RemoveAt(_states.Count - 1);
        return _states[^1];
    }

    // Ends the line. The elements remain open.
    public void End(ConstraintSpace space, List<LineChild> children)
    {
        for (var i = _states.Count - 1; i >= 0; i--)
        {
            _states[i].HasEndEdge |= _states[i].HasClonedEdges;
            End(i, space, children);
        }

        // Now the vertical place of all elements is known.
        foreach (var box in _boxes)
        {
            box.Rect = new LogicalRect(children[box.Start].Rect.Offset, box.Rect.Size);
        }
    }

    // A block fills the whole line, and all elements around it have its height.
    public void AddBlock(LineMetrics metrics, List<LineChild> children)
    {
        _hasBlock = true;
        foreach (var state in _states)
        {
            state.Metrics = metrics;
        }

        foreach (var child in children)
        {
            var size = new LogicalSize(child.Rect.Size.Inline, metrics.Height);
            child.Rect = new LogicalRect(new LogicalOffset(child.Rect.Offset.Inline, LayoutUnit.Zero), size);
        }
    }

    // Remembers which element each part belongs to.
    public void PrepareReordering(List<LineChild> children)
    {
        for (var number = 1; number <= _boxes.Count; number++)
        {
            var box = _boxes[number - 1];
            for (var i = box.Start; i < box.End; i++)
            {
                var childNumber = children[i].BoxNumber;
                if (childNumber == 0)
                {
                    children[i].BoxNumber = number;
                    continue;
                }

                // The part already is in an inner element. Its outermost one gets this element as
                // its parent.
                while (childNumber != number)
                {
                    var inner = _boxes[childNumber - 1];
                    if (inner.ParentNumber == 0)
                    {
                        inner.ParentNumber = number;
                        break;
                    }

                    childNumber = inner.ParentNumber;
                }
            }
        }
    }

    // Finds the parts of each element after the order changed. They can be at several places now.
    public void UpdateAfterReordering(List<LineChild> children)
    {
        if (_boxes.Count == 0)
        {
            return;
        }

        foreach (var box in _boxes)
        {
            box.Start = 0;
            box.End = 0;
        }

        var pieces = new List<BoxPiece>();
        var index = 0;
        while (index < children.Count)
        {
            index = UpdateRange(children, index, pieces);
        }

        if (pieces.Count == 0)
        {
            return;
        }

        // The pieces of an element are beside each other in the list, from the left to the right.
        pieces.Sort(static (left, right) => left.Number != right.Number
            ? left.Number.CompareTo(right.Number)
            : left.Start.CompareTo(right.Start));
        for (var i = pieces.Count - 1; i >= 0; i--)
        {
            var piece = pieces[i];
            var isLast = i == pieces.Count - 1 || pieces[i + 1].Number != piece.Number;
            if (isLast)
            {
                InsertPieces(pieces, i, piece.Number);
            }
        }
    }

    // Puts all parts beside each other, and finds the width of the elements around them. Returns
    // the width of the line.
    public LayoutUnit ComputeInlinePositions(List<LineChild> children, LayoutUnit position, bool ignoresEdges)
    {
        foreach (var child in children)
        {
            child.MarginLeft = child.Rect.Offset.Inline;
            child.Move(new LogicalOffset(position, LayoutUnit.Zero));
            if (child.HasContent || child.IsAbsolute || child.IsFloat || child.IsRubyPlaceholder)
            {
                position += child.InlineSize;
            }
        }

        if (_boxes.Count == 0)
        {
            return position;
        }

        if (!ignoresEdges)
        {
            foreach (var box in _boxes)
            {
                Move(children, box.Start, children.Count, box.LeftEdgeSize);
                Move(children, box.End, children.Count, box.RightEdgeSize);
                position += box.LeftEdgeSize + box.RightEdgeSize;
            }
        }

        // The boxes are sorted from the inside to the outside, so the edges of the inner ones add
        // up.
        var leftEdges = new LayoutUnit[children.Count];
        var rightEdges = new LayoutUnit[children.Count];
        foreach (var box in _boxes)
        {
            var first = children[box.Start];
            var last = children[box.End - 1];
            var left = first.Rect.Offset.Inline - first.MarginLeft;
            var right = last.Rect.Offset.Inline - last.MarginLeft + last.InlineSize;
            if (!ignoresEdges)
            {
                leftEdges[box.Start] += box.LeftEdgeSize;
                rightEdges[box.End - 1] += box.RightEdgeSize;
                left += box.MarginLeft;
                right -= box.MarginRight;
            }

            left -= leftEdges[box.Start];
            right += rightEdges[box.End - 1];
            box.Rect = new LogicalRect(
                new LogicalOffset(left, box.Rect.Offset.Block),
                new LogicalSize(right - left, box.Rect.Size.Block));
        }

        return position;
    }

    // The margins of the element around the whole line, or null if there is none or if it does not
    // have any vertical edges. This is only necessary for annotations.
    public BoxStrut? FindOuterMargins()
    {
        if (_boxes is not [{ Start: 0 } box, ..])
        {
            return null;
        }

        var hasEdges = !box.Padding.BlockSum.IsZero
            || !box.Borders.BlockSum.IsZero
            || !box.Margins.BlockStart.IsZero
            || !box.Margins.BlockEnd.IsZero;
        return hasEdges
            ? box.Margins
            : null;
    }

    // Moves the boxes of the elements, whose content has already moved.
    public void MoveBoxes(LogicalOffset distance)
    {
        foreach (var box in _boxes)
        {
            box.Rect = new LogicalRect(box.Rect.Offset + distance, box.Rect.Size);
        }
    }

    // Moves the elements with "position: relative", after everything else has its place. An
    // annotation also moves with its base text.
    public void ApplyRelativePositions(ConstraintSpace space, List<LineChild> children, LogicalOffset outerDistance = default)
    {
        if (_boxes.Count == 0 && !HasRubyColumns && outerDistance == default)
        {
            return;
        }

        var distances = new LogicalOffset[children.Count];
        if (outerDistance != default)
        {
            for (var i = 0; i < children.Count; i++)
            {
                children[i].Move(outerDistance);
                distances[i] = outerDistance;
            }
        }

        foreach (var box in _boxes)
        {
            var distance = RelativePositions.GetLineOffset(box.Item.Style, space.Direction, space.AvailableSize);
            if (distance == default)
            {
                continue;
            }

            for (var i = box.Start; i < box.End; i++)
            {
                children[i].Move(distance);
                distances[i] += distance;
            }
        }

        foreach (var box in _boxes)
        {
            box.Rect = new LogicalRect(box.Rect.Offset + distances[box.Start], box.Rect.Size);
        }

        if (_rubyColumns is null)
        {
            return;
        }

        foreach (var column in _rubyColumns)
        {
            var distance = column.Start < distances.Length
                ? distances[column.Start]
                : default;
            column.Boxes.ApplyRelativePositions(space, column.Children, distance);
        }
    }

    // Another part of the line has appeared at an index.
    public void NotifyInserted(int index)
    {
        foreach (var state in _states)
        {
            if (state.Start >= index)
            {
                state.Start++;
            }
        }

        foreach (var box in _boxes)
        {
            if (box.Start >= index)
            {
                box.Start++;
            }

            if (box.End >= index)
            {
                box.End++;
            }
        }
    }

    // Creates the boxes of the elements, from the inside to the outside. Each one follows its start
    // in the list.
    public void CreateFragments(ConstraintSpace space, List<LineChild> children, LayoutUnit lineHeight, bool isBlockInInline)
    {
        if (_rubyColumns is not null)
        {
            foreach (var column in _rubyColumns)
            {
                column.Boxes.CreateFragments(space, column.Children, lineHeight, false);
            }
        }

        for (var i = 0; i < _boxes.Count; i++)
        {
            var box = _boxes[i];
            var result = CreateFragment(box, space, children, lineHeight, isBlockInInline);
            var first = children[box.Start];
            if (first.IsPlaceholder)
            {
                first.Result = result;
                first.Rect = box.Rect;
                first.Count = box.End - box.Start;
                continue;
            }

            // The start of this one already belongs to another element.
            children.Insert(box.Start, LineChild.CreateInlineBox(result, box.Rect, box.End - box.Start + 1));
            var position = box.Start + 1;
            for (var k = i; k < _boxes.Count; k++)
            {
                if (_boxes[k].Start >= position)
                {
                    _boxes[k].Start++;
                }

                if (_boxes[k].End >= position)
                {
                    _boxes[k].End++;
                }
            }
        }

        _boxes.Clear();
    }

    private static LayoutResult CreateFragment(
        LineBox box,
        ConstraintSpace space,
        List<LineChild> children,
        LayoutUnit lineHeight,
        bool isBlockInInline)
    {
        var size = new LogicalSize(box.Rect.Size.Inline.ClampNegativeToZero(), box.Rect.Size.Block);
        var geometry = new BoxGeometry(size, box.Borders, box.Padding);
        var builder = new BoxFragmentBuilder((LayoutInline)box.Item.Node, box.Item.Style, space, geometry)
        {
            HasLeftEdge = box.HasLeftEdge,
            HasRightEdge = box.HasRightEdge,
            HasOnlyBlock = isBlockInInline,
        };
        builder.AddLineChildren(children, box.Start, box.End, box.Rect.Offset, lineHeight);
        if (box.RubyColumns is not null)
        {
            builder.AddAnnotations(box.RubyColumns, box.Rect.Offset, lineHeight);
        }

        return builder.Build();
    }

    private static void Move(List<LineChild> children, int start, int end, LayoutUnit distance)
    {
        if (distance.IsZero)
        {
            return;
        }

        for (var i = start; i < end; i++)
        {
            children[i].Move(new LogicalOffset(distance, LayoutUnit.Zero));
        }
    }

    private static void MoveDown(List<LineChild> children, int start, int end, LayoutUnit distance)
    {
        for (var i = start; i < end; i++)
        {
            children[i].Move(new LogicalOffset(LayoutUnit.Zero, distance));
        }
    }

    // Removes the space above or below the letters. If the lines go up, the start of the block is
    // below them.
    public LineMetrics TrimText(LineMetrics metrics, ComputedStyle style, TextBoxTrims trims)
    {
        var trimsStart = trims.HasFlag(TextBoxTrims.Start);
        var trimsEnd = trims.HasFlag(TextBoxTrims.End);
        if (!trimsStart && !trimsEnd)
        {
            return metrics;
        }

        var font = _fonts.GetMetrics(style);
        return style.Direction.HasFlippedLines
            ? font.TrimEdges(metrics, style, trimsEnd, trimsStart)
            : font.TrimEdges(metrics, style, trimsStart, trimsEnd);
    }

    private void AddPlaceholder(InlineBoxState state, List<LineChild> children, bool hasVisibleStart)
    {
        var top = LayoutUnit.Zero;
        var height = LayoutUnit.Zero;
        if (!_isEmptyLine)
        {
            var metrics = TrimText(state.GetFontMetrics(), state.Style, state.Style.TextBoxTrims);
            top = -metrics.Ascent - state.Borders.BlockStart - state.Padding.BlockStart;
            height = metrics.Height + state.Borders.BlockSum + state.Padding.BlockSum;
        }

        children.Add(LineChild.CreatePlaceholder(top, height, hasVisibleStart));
    }

    private void End(int index, ConstraintSpace space, List<LineChild> children)
    {
        var state = _states[index];
        if (state.NeedsFragment)
        {
            AddBox(state, space, children);
        }

        var isPending = AlignVertically(index, children);
        if (index > 0 && !isPending)
        {
            _states[index - 1].Unite(state.Metrics);
        }
    }

    private void AddBox(InlineBoxState state, ConstraintSpace space, List<LineChild> children)
    {
        var placeholder = children[state.Start];
        var box = new LineBox(state, children.Count, placeholder.Rect.Size);
        if (_rubyColumns is not null)
        {
            box.AddRubyColumns(_rubyColumns);
        }

        if (children.Count > state.Start + 1 || box.RubyColumns is not null)
        {
            _boxes.Add(box);
            return;
        }

        // An empty element gets its box right away. This way, it moves with its neighbors when the
        // order of the text changes.
        var size = box.LeftEdgeSize + box.RightEdgeSize;
        var relativeOffset = RelativePositions.GetLineOffset(state.Style, space.Direction, space.AvailableSize);
        placeholder.Move(relativeOffset + new LogicalOffset(box.MarginLeft, LayoutUnit.Zero));
        box.Rect = new LogicalRect(default, new LogicalSize(size - box.MarginLeft - box.MarginRight, placeholder.Rect.Size.Block));
        placeholder.Result = CreateEmptyFragment(box, space);
        placeholder.InlineSize = size;
    }

    private static LayoutResult CreateEmptyFragment(LineBox box, ConstraintSpace space)
    {
        box.End = box.Start;
        return CreateFragment(box, space, [], LayoutUnit.Zero, false);
    }

    // Applies the property "vertical-align". Returns true if the place depends on an element that
    // is still open.
    private bool AlignVertically(int index, List<LineChild> children)
    {
        if (_hasBlock)
        {
            return false;
        }

        var state = _states[index];
        AlignPending(state, children);
        var alignment = state.Style.Box.VerticalAlign;
        var isBaseline = alignment is { IsKeyword: true, Keyword: CssValueKeyword.Baseline } || state.Item?.Node is LayoutBlock { IsCombinedText: true };
        if (index == 0 || isBaseline || state.Start == children.Count)
        {
            return false;
        }

        var parent = _states[index - 1];
        LayoutUnit distance;
        if (!alignment.IsKeyword)
        {
            var lineHeight = alignment.HasPercentage
                ? state.Style.GetLineHeight(_fonts.GetMetrics(state.Style))
                : state.TextMetrics.Height;
            distance = -alignment.ToLayoutUnit(lineHeight);
        }
        else
        {
            switch (alignment.Keyword)
            {
                case CssValueKeyword.Sub:
                    distance = (GetFontSize(parent) / 5) + LayoutUnit.FromPixels(1);
                    break;
                case CssValueKeyword.Super:
                    distance = -((GetFontSize(parent) / 3) + LayoutUnit.FromPixels(1));
                    break;
                case CssValueKeyword.Middle:
                    distance = ((state.Metrics.Ascent - state.Metrics.Descent) / 2) - LayoutUnit.Round(parent.GetXHeight() / 2);
                    break;
                case CssValueKeyword.WebkitBaselineMiddle:
                    distance = (state.Metrics.Ascent - state.Metrics.Descent) / 2;
                    break;
                case CssValueKeyword.Top:
                case CssValueKeyword.Bottom:
                    // The line decides, or another element with such an alignment.
                    var ancestor = index - 1;
                    while (ancestor > 0 && !IsLineAligned(_states[ancestor].Style))
                    {
                        ancestor--;
                    }

                    _states[ancestor].Pending.Add(new PendingContent(state.Start, children.Count, state.Metrics, alignment.Keyword));
                    return true;
                case CssValueKeyword.TextTop:
                case CssValueKeyword.TextBottom:
                    parent.Pending.Add(new PendingContent(state.Start, children.Count, state.Metrics, alignment.Keyword));
                    return true;
                default:
                    throw new InvalidOperationException("The value of the property \"vertical-align\" is not defined.");
            }
        }

        state.MoveMetrics(distance);
        MoveDown(children, state.Start, children.Count, distance);
        return false;
    }

    private static LayoutUnit GetFontSize(InlineBoxState state)
    {
        return LayoutUnit.Round(state.Style.Font.FontSize);
    }

    private static bool IsLineAligned(ComputedStyle style)
    {
        return style.Box.VerticalAlign is { IsKeyword: true, Keyword: CssValueKeyword.Top or CssValueKeyword.Bottom };
    }

    private void AlignPending(InlineBoxState state, List<LineChild> children)
    {
        if (state.Pending.Count == 0)
        {
            return;
        }

        // The text of the element is known, but the height of the line depends on the content that
        // aligns with it.
        foreach (var content in state.Pending)
        {
            if (content.Alignment is CssValueKeyword.TextTop)
            {
                var top = state.TextMetrics.IsEmpty
                    ? -state.GetFontMetrics().Ascent
                    : state.TextTop;
                Place(state, content, content.Metrics.Ascent + top, children);
            }
            else if (content.Alignment is CssValueKeyword.TextBottom)
            {
                Place(state, content, state.GetTextBottom() - content.Metrics.Descent, children);
            }
        }

        var limits = FindLineLimits(state, children);
        foreach (var content in state.Pending)
        {
            if (content.Alignment is CssValueKeyword.Top)
            {
                Place(state, content, content.Metrics.Ascent - limits.Ascent, children);
            }
            else if (content.Alignment is CssValueKeyword.Bottom)
            {
                Place(state, content, limits.Descent - content.Metrics.Descent, children);
            }
        }

        state.Pending.Clear();
    }

    private static void Place(InlineBoxState state, PendingContent content, LayoutUnit distance, List<LineChild> children)
    {
        var metrics = content.Metrics;
        metrics.Move(distance);
        state.Unite(metrics);
        MoveDown(children, content.Start, content.End, distance);
    }

    // The top and bottom for content that aligns with the line. It can itself be higher than
    // everything else.
    private LineMetrics FindLineLimits(InlineBoxState state, List<LineChild> children)
    {
        var metrics = state.Metrics;
        foreach (var box in _boxes)
        {
            var style = box.Item.Style;
            if (IsLineAligned(style))
            {
                continue;
            }

            var ascent = -children[box.Start].Rect.Offset.Block;
            var boxMetrics = new LineMetrics(ascent - box.Padding.BlockStart, box.Rect.Size.Block - ascent - box.Padding.BlockEnd);
            boxMetrics.Add(boxMetrics.GetLeading(style.GetLineHeight(_fonts.GetMetrics(style))));
            metrics.Unite(boxMetrics);
        }

        if (metrics.IsEmpty)
        {
            metrics = default;
        }

        var limits = metrics;
        foreach (var content in state.Pending)
        {
            var height = content.Metrics.Height;
            if (height <= limits.Height)
            {
                continue;
            }

            if (content.Alignment is CssValueKeyword.Top)
            {
                limits = new LineMetrics(metrics.Ascent, height - metrics.Ascent);
            }
            else if (content.Alignment is CssValueKeyword.Bottom)
            {
                limits = new LineMetrics(height - metrics.Descent, metrics.Descent);
            }
        }

        return limits;
    }

    private int UpdateRange(List<LineChild> children, int index, List<BoxPiece> pieces)
    {
        while (index < children.Count && children[index].BoxNumber == 0)
        {
            index++;
        }

        if (index == children.Count)
        {
            return index;
        }

        // Go on to the end of the element. Inner elements replace their number with that of this
        // one.
        var number = children[index].BoxNumber;
        var box = _boxes[number - 1];
        var start = index;
        children[index].BoxNumber = box.ParentNumber;
        index++;
        while (index < children.Count)
        {
            var child = children[index];
            while (child.BoxNumber != 0 && child.BoxNumber < number)
            {
                UpdateRange(children, index, pieces);
            }

            if (child.BoxNumber != number)
            {
                break;
            }

            child.BoxNumber = box.ParentNumber;
            index++;
        }

        if (box.End == 0)
        {
            box.Start = start;
            box.End = index;
        }
        else
        {
            pieces.Add(new BoxPiece(number, start, index));
        }

        // The element around this one still has to find its range.
        return box.ParentNumber != 0
            ? start
            : index;
    }

    private void InsertPieces(List<BoxPiece> pieces, int last, int number)
    {
        var first = last;
        while (first > 0 && pieces[first - 1].Number == number)
        {
            first--;
        }

        var box = _boxes[number - 1];
        for (var i = first; i <= last; i++)
        {
            box = box.Split(pieces[i].Start, pieces[i].End);
            _boxes.Insert(number + i - first, box);
        }
    }

    private readonly struct BoxPiece
    {
        public int Number { get; }

        public int Start { get; }

        public int End { get; }

        public BoxPiece(int number, int start, int end)
        {
            Number = number;
            Start = start;
            End = end;
        }
    }
}
