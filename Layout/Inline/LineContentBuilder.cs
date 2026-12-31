// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Puts the parts of a line beside each other. The annotation of a ruby column is such a line, too.
internal sealed class LineContentBuilder
{
    private readonly InlineContent _content;
    private readonly LayoutBlock _block;
    private readonly ConstraintSpace _space;
    private readonly LineBoxStack _boxes;
    private readonly List<LineChild> _children;
    private readonly bool _isQuirky;

    public bool HasFloats { get; private set; }

    public bool HasAbsoluteBoxes { get; private set; }

    public bool HasRelativeBoxes { get; private set; }

    // The first letter with the property "initial-letter", if it is in this line
    public LinePart? InitialLetter { get; private set; }

    public LineContentBuilder(InlineContent content, ConstraintSpace space, LineBoxStack boxes, List<LineChild> children)
    {
        _content = content;
        _block = content.Block;
        _space = space;
        _boxes = boxes;
        _children = children;
        _isQuirky = _block.Tree.HasQuirkyLines;
    }

    // Creates the state of the elements that are open at the start of the line. Only those after
    // the given item can be.
    public void RestoreBoxes(LineInfo line, int startItem, int endItem)
    {
        var children = new List<LineChild>();
        _boxes.Begin(line.Style, line.IsEmpty, _isQuirky, children);
        foreach (var item in line.Content.FindOpenTags(startItem, endItem))
        {
            var part = new LinePart(item, item.Start, item.End, false, false, false);
            LineBreaker.ComputeEdges(item, _space, part);
            OpenElement(item, part, children);
        }
    }

    public void Build(LineInfo line)
    {
        var state = _boxes.Begin(line.Style, line.IsEmpty, _isQuirky, _children);
        if (_isQuirky && line.Style.Box.Display.IsListItem)
        {
            // An element that started on an earlier line loses the height of its own lines here, as
            // in Chromium.
            state.AddTextMetrics(line.Style);
        }

        foreach (var part in line.Parts)
        {
            state = AddPart(line, part, state);
        }

        _boxes.End(_space, _children);
        line.Content.RestoreCharacters(_children);
        if (_content.NeedsBidi && _children.Count > 0)
        {
            _boxes.PrepareReordering(_children);
            Reorder(line);
            _boxes.UpdateAfterReordering(_children);
        }

        if (_boxes.HasRubyColumns)
        {
            foreach (var column in _boxes.RubyColumns)
            {
                AddInsets(column.Insets, _children, column.Start, column.End);
            }
        }
    }

    private InlineBoxState AddPart(LineInfo line, LinePart part, InlineBoxState state)
    {
        var item = part.Item;
        switch (item.Kind)
        {
            case InlineItemKind.Text:
                AddText(part, state);
                return state;
            case InlineItemKind.Control:
                if (item.IsGeneratedBreak || part.Length == 0)
                {
                    return state;
                }

                if (_isQuirky && state.Metrics.IsEmpty && state.Pending.Count == 0)
                {
                    state.EnsureTextMetrics(item.Style);
                }

                _children.Add(LineChild.CreateText(part, part.Shape, state.TextTop, part.InlineSize, state.TextHeight));
                return state;
            case InlineItemKind.OpenTag:
                return OpenElement(item, part, _children);
            case InlineItemKind.CloseTag:
                if (_isQuirky && !item.IsEmpty)
                {
                    state.EnsureTextMetrics();
                }

                return _boxes.Close(_space, _children);
            case InlineItemKind.Atomic:
                return AddAtomicBox(part);
            case InlineItemKind.InitialLetter:
                // The letter does not have an influence on the baseline and the height of the line.
                // The place in the line follows later.
                InitialLetter = part;
                _children.Add(LineChild.CreateBox(item, part.Result!, new LogicalOffset(part.Margins.InlineStart, LayoutUnit.Zero), part.InlineSize));
                return state;
            case InlineItemKind.BlockInInline:
                AddBlock(part);
                return state;
            case InlineItemKind.Float:
                if (part.Float is { IsOnNextPage: true })
                {
                    return state;
                }

                _children.Add(LineChild.CreateFloat(item, part.Float));
                HasFloats = true;
                HasRelativeBoxes |= item.Style.IsRelative;
                return state;
            case InlineItemKind.Absolute:
                _children.Add(LineChild.CreateAbsolute(item));
                HasAbsoluteBoxes = true;
                return state;
            case InlineItemKind.ListMarker:
                if (_isQuirky)
                {
                    _boxes.Line.EnsureTextMetrics();
                }

                return state;
            case InlineItemKind.OpenRubyColumn when part.RubyColumn is { } column:
                return AddRubyColumn(line, part, column, state);
            case InlineItemKind.OpenRubyColumn:
            case InlineItemKind.CloseRubyColumn:
            case InlineItemKind.BidiControl:
                _children.Add(LineChild.CreateMark(item));
                return state;
            case InlineItemKind.RubyPlaceholder:
                _children.Add(LineChild.CreateRubyPlaceholder(part));
                return state;
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    private InlineBoxState OpenElement(InlineItem item, LinePart part, List<LineChild> children)
    {
        var state = _boxes.Open(item, part, children);
        if (!_isQuirky || !item.IsEmpty)
        {
            state.AddTextMetrics();
        }

        return state;
    }

    private void AddText(LinePart part, InlineBoxState state)
    {
        if (part.Length == 0)
        {
            return;
        }

        if (_isQuirky)
        {
            state.EnsureTextMetrics(part.Item.Style);
        }

        if (state.CountsAllFonts)
        {
            state.AddFonts(part.Shape!);
        }

        var hyphenSize = part.IsHyphenated
            ? part.Hyphen!.InlineSize
            : LayoutUnit.Zero;
        if (_block.IsCombinedText)
        {
            // The painter puts the middle of the letters into the middle of this square.
            _children.Add(LineChild.CreateText(part, part.Shape, LayoutUnit.Zero, part.InlineSize, _block.CombinedTextSize));
            return;
        }

        _children.Add(LineChild.CreateText(part, part.Shape, state.TextTop, part.InlineSize - hyphenSize, state.TextHeight));
        if (part.IsHyphenated)
        {
            _children.Add(LineChild.CreateGeneratedText(part.Item, part.Hyphen!, state.TextTop, state.TextHeight));
        }
    }

    private InlineBoxState AddAtomicBox(LinePart part)
    {
        var item = part.Item;
        var state = _boxes.Open(item, part, _children);
        if (item.Node is LayoutBlock { IsCombinedText: true })
        {
            // For the height of the line, the box counts like a character of the text around it.
            state.AddTextMetrics(item.Node.Parent!.Style);
            var textOffset = new LogicalOffset(part.Margins.InlineStart + part.SpacingBefore, state.TextTop);
            _children.Add(LineChild.CreateBox(item, part.Result!, textOffset, part.InlineSize));
            return _boxes.Close(_space, _children);
        }

        var metrics = AtomicInlines.GetMetrics(part.Result!.Box, _space.Direction, part.Margins, _boxes.HasCentralBaseline);
        state.Unite(metrics);
        var offset = new LogicalOffset(part.Margins.InlineStart + part.SpacingBefore, part.Margins.BlockStart - metrics.Ascent);
        _children.Add(LineChild.CreateBox(item, part.Result, offset, part.InlineSize));
        HasRelativeBoxes |= item.Style.IsRelative;
        return _boxes.Close(_space, _children);
    }

    // The block is the only content of the line, so everything in the line has its height.
    private void AddBlock(LinePart part)
    {
        var result = part.Result!;
        if (!result.IsSelfCollapsing)
        {
            _boxes.AddBlock(AtomicInlines.GetMetrics(result.Box, _space.Direction, default, _boxes.HasCentralBaseline), _children);
        }

        _children.Add(LineChild.CreateBox(part.Item, result, default, part.InlineSize));
    }

    // Adds the base text to the line, and lays out the annotation separately. The line is the
    // outermost one.
    private InlineBoxState AddRubyColumn(LineInfo line, LinePart part, RubyColumn column, InlineBoxState state)
    {
        var isAtStart = false;
        var isAtEnd = false;
        LayoutUnit? availableWidth = null;
        var isJustified = line.TextAlign is CssValueKeyword.Justify;
        if (!_content.NeedsBidi
            && line.Role is LineRole.Usual
            && (isJustified || (line.IsLastLine && line.Style.Text.TextAlign is CssValueKeyword.Justify)))
        {
            isAtStart = column.BaseLine.FindContentStart() == line.FindContentStart();
            isAtEnd = isJustified && column.BaseLine.EndText == line.FindContentEnd(true);
            if (isAtStart && isAtEnd && part.InlineSize > column.BaseLine.Width)
            {
                // The column is alone in the line, and has the whole width.
                availableWidth = line.AvailableWidth;
            }
        }

        var width = availableWidth ?? part.InlineSize - part.SpacingBefore;
        var insets = RubyAlignment.Align(column.BaseLine, width, isAtStart, isAtEnd);
        var start = _children.Count;
        var boxes = new LineBoxStack(_content.Fonts, _boxes.HasCentralBaseline);
        var annotationStart = _content.Items[column.AnnotationStartItem];
        var placedColumn = new PlacedRubyColumn(start, column.IsBelow, annotationStart.Node, boxes)
        {
            Insets = new RubyInsets(insets.Left + part.SpacingBefore, insets.Right),
        };

        // The order of the columns decides about the distances of the annotations, so this one is
        // before those in its base text.
        _boxes.RubyColumns.Add(placedColumn);
        foreach (var basePart in column.BaseLine.Parts)
        {
            state = AddPart(line, basePart, state);
        }

        if (start == _children.Count)
        {
            // The annotation needs a base text, wherever that is after a change of the order.
            _children.Add(LineChild.CreateMark(part.Item));
        }

        placedColumn.Count = _children.Count - start;
        AddAnnotation(part, column, placedColumn, availableWidth);
        return state;
    }

    private void AddAnnotation(LinePart part, RubyColumn column, PlacedRubyColumn placedColumn, LayoutUnit? availableWidth)
    {
        var annotation = column.Annotation;
        var width = availableWidth ?? part.InlineSize - column.LastCharacterSpacing - part.SpacingBefore;
        var insets = RubyAlignment.Align(annotation, width, false, false);
        var children = placedColumn.Children;
        var builder = new LineContentBuilder(_content, _space, placedColumn.Boxes, children);
        if (column.Start is not null && annotation.Parts.Count > 0)
        {
            builder.RestoreBoxes(annotation, column.AnnotationStartItem, annotation.Start.Item);
        }

        builder.Build(annotation);
        HasFloats |= builder.HasFloats;
        AddInsets(insets, children, 0, children.Count);
        placedColumn.Boxes.ComputeInlinePositions(children, part.SpacingBefore, false);
    }

    // Moves the text of a ruby column away from the edges. The space becomes a part of the first
    // and the last text, so that the line below or above it has the full width.
    private static void AddInsets(RubyInsets insets, List<LineChild> children, int start, int end)
    {
        if (insets.Left.IsZero && insets.Right.IsZero)
        {
            return;
        }

        LineChild? first = null;
        LineChild? last = null;
        LineChild? firstPlaceholder = null;
        LineChild? lastPlaceholder = null;
        for (var i = start; i < end; i++)
        {
            var child = children[i];
            if (child is { Shape.Parts.IsEmpty: false } or { Result: not null })
            {
                first ??= child;
                last = child;
            }
            else if (child.IsRubyPlaceholder)
            {
                firstPlaceholder ??= child;
                lastPlaceholder = child;
            }
        }

        (first ?? firstPlaceholder)?.Widen(insets.Left, LayoutUnit.Zero);
        (last ?? lastPlaceholder)?.Widen(LayoutUnit.Zero, insets.Right);
    }

    // Puts the parts into their order on the screen, if some of them are from right to left.
    private void Reorder(LineInfo line)
    {
        var levels = new byte[_children.Count];

        // The start of an element moves with the part after it.
        var nextLevel = line.BaseBidiLevel;
        for (var i = _children.Count - 1; i >= 0; i--)
        {
            var child = _children[i];
            if (!child.IsOpaqueForReordering)
            {
                nextLevel = child.HasOnlyDirectionlessSpaces
                    ? line.BaseBidiLevel
                    : child.BidiLevel!.Value;
            }

            levels[i] = nextLevel;
        }

        var order = BidiAlgorithm.FindVisualOrder(levels);
        var sorted = new LineChild[_children.Count];
        for (var i = 0; i < sorted.Length; i++)
        {
            sorted[i] = _children[order[i]];
        }

        _children.Clear();
        _children.AddRange(sorted);
        if (_boxes.HasRubyColumns)
        {
            ReorderRubyColumns(order);
        }
    }

    // The parts of a base text stay beside each other, because the invisible characters around them
    // isolate their direction.
    private void ReorderRubyColumns(int[] order)
    {
        var places = new int[order.Length];
        for (var i = 0; i < order.Length; i++)
        {
            places[order[i]] = i;
        }

        var columns = _boxes.RubyColumns;
        foreach (var column in columns)
        {
            var start = order.Length;
            for (var i = column.Start; i < column.End; i++)
            {
                start = Math.Min(start, places[i]);
            }

            column.Start = start;
        }

        // An outer column has to stay before the inner ones. This sort keeps the order of equal
        // ones.
        var sorted = columns.OrderBy(static column => column.Start).ThenByDescending(static column => column.Count).ToArray();
        columns.Clear();
        columns.AddRange(sorted);
    }
}
