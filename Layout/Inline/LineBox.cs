// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;

namespace HyperText.Layout.Inline;

// An element that needs a box in the line, because it has a border, for example. Only text from
// right to left can split the box into several ones.
internal sealed class LineBox
{
    public InlineItem Item { get; }

    // The parts of the line
    public int Start { get; set; }

    public int End { get; set; }

    public LogicalRect Rect { get; set; }

    public bool HasLeftEdge { get; private set; }

    public bool HasRightEdge { get; private set; }

    // The sides are those of the line: the start of the block is above the letters, and the start
    // of a line is on the left.
    public BoxStrut Borders { get; private set; }

    public BoxStrut Padding { get; private set; }

    public LayoutUnit MarginLeft { get; private set; }

    public LayoutUnit MarginRight { get; private set; }

    // The number of the box around this one, starting at one, or zero.
    public int ParentNumber { get; set; }

    // The margins above and below the element. They only matter for annotations.
    public BoxStrut Margins { get; }

    // The ruby columns in the element together with their annotations, or null
    public List<PlacedRubyColumn>? RubyColumns { get; private set; }

    public LayoutUnit LeftEdgeSize => MarginLeft + Borders.InlineStart + Padding.InlineStart;

    public LayoutUnit RightEdgeSize => MarginRight + Borders.InlineEnd + Padding.InlineEnd;

    public LineBox(InlineBoxState state, int end, LogicalSize size)
    {
        Item = state.Item!;
        Start = state.Start;
        End = end;
        Rect = new LogicalRect(default, size);
        var isRightToLeft = state.Style.Direction.IsRightToLeft;
        HasLeftEdge = isRightToLeft
            ? state.HasEndEdge
            : state.HasStartEdge;
        HasRightEdge = isRightToLeft
            ? state.HasStartEdge
            : state.HasEndEdge;
        Borders = CutEdges(state.Borders, isRightToLeft);
        Padding = CutEdges(state.Padding, isRightToLeft);
        Margins = CutEdges(state.Margins, isRightToLeft);
        MarginLeft = Margins.InlineStart;
        MarginRight = Margins.InlineEnd;
    }

    private LineBox(LineBox other, int start, int end)
    {
        Item = other.Item;
        Start = start;
        End = end;
        Rect = other.Rect;
        Borders = other.Borders;
        Padding = other.Padding;
        ParentNumber = other.ParentNumber;
    }

    // Collects the ruby columns that are completely in the element. An annotation can also be
    // outside of the element with its base text.
    public void AddRubyColumns(List<PlacedRubyColumn> columns)
    {
        foreach (var column in columns)
        {
            if (Start <= column.Start && column.End <= End && column.Node.IsInside(Item.Node))
            {
                RubyColumns ??= [];
                RubyColumns.Add(column);
            }
        }
    }

    // Creates a box for another piece of the same element, to the right of this one. The right edge
    // moves there.
    public LineBox Split(int start, int end)
    {
        var borders = Borders;
        var padding = Padding;
        borders.InlineStart = LayoutUnit.Zero;
        padding.InlineStart = LayoutUnit.Zero;
        var rest = new LineBox(this, start, end)
        {
            Borders = borders,
            Padding = padding,
            HasRightEdge = HasRightEdge,
            MarginRight = MarginRight,
        };
        borders = Borders;
        padding = Padding;
        borders.InlineEnd = LayoutUnit.Zero;
        padding.InlineEnd = LayoutUnit.Zero;
        Borders = borders;
        Padding = padding;
        HasRightEdge = false;
        MarginRight = LayoutUnit.Zero;
        return rest;
    }

    // An element that continues in another line lacks the edge there.
    private BoxStrut CutEdges(BoxStrut edges, bool isRightToLeft)
    {
        var left = HasLeftEdge
            ? edges.GetLineLeft(isRightToLeft)
            : LayoutUnit.Zero;
        var right = HasRightEdge
            ? edges.GetLineRight(isRightToLeft)
            : LayoutUnit.Zero;
        return new BoxStrut(left, right, edges.BlockStart, edges.BlockEnd);
    }
}
