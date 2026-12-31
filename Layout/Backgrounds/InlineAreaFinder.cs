// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Backgrounds;

// Finds the places of inline elements for their backgrounds and borders. An element in several
// lines has one part in each of them.
internal sealed class InlineAreaFinder
{
    // The blocks in which an element with a background or a border has several lines
    private readonly Dictionary<BoxFragment, InlineStrips> _strips = [];

    // The place of the part of an inline element in one line. The offset is that of the block, and
    // the index is the number of the element in its items.
    public BackgroundArea Find(BoxFragment block, PhysicalOffset offset, int index)
    {
        var item = block.Lines[index];
        var box = item.Box!;
        var style = item.Style;
        var sides = BoxSides.All;
        if (!box.HasLeftEdge)
        {
            sides &= ~FindLineStart(style.Text.WritingMode);
        }

        if (!box.HasRightEdge)
        {
            sides &= ~FindLineEnd(style.Text.WritingMode);
        }

        var rect = item.Rect.Move(offset);
        var isAlone = sides is BoxSides.All || style.Border.BoxDecorationBreak is CssValueKeyword.Clone;
        return isAlone
            ? new BackgroundArea(rect, box.Borders, box.Padding, sides)
            : new BackgroundArea(rect, FindStrip(block, index, rect), box.Borders, box.Padding, sides, BackgroundAreaKind.LinePart);
    }

    // The side of the screen where a line of Latin text starts
    private static BoxSides FindLineStart(CssValueKeyword writingMode)
    {
        return writingMode switch
        {
            CssValueKeyword.HorizontalTb => BoxSides.Left,
            CssValueKeyword.VerticalRl => BoxSides.Top,
            CssValueKeyword.VerticalLr => BoxSides.Top,
            CssValueKeyword.SidewaysRl => BoxSides.Top,
            CssValueKeyword.SidewaysLr => BoxSides.Bottom,
            _ => throw new ArgumentOutOfRangeException(nameof(writingMode), writingMode, "The direction of the lines is not defined."),
        };
    }

    private static BoxSides FindLineEnd(CssValueKeyword writingMode)
    {
        return FindLineStart(writingMode) switch
        {
            BoxSides.Left => BoxSides.Right,
            BoxSides.Top => BoxSides.Bottom,
            BoxSides.Bottom => BoxSides.Top,
            _ => throw new ArgumentOutOfRangeException(nameof(writingMode), writingMode, "The direction of the lines is not defined."),
        };
    }

    private PhysicalRect FindStrip(BoxFragment block, int index, PhysicalRect rect)
    {
        if (!_strips.TryGetValue(block, out var strips))
        {
            strips = new InlineStrips(block);
            _strips.Add(block, strips);
        }

        return strips.Find(index, rect);
    }
}
