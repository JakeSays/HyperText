// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Layers;

namespace HyperText.Painting.Boxes;

// Draws the lines between the columns and rows of a grid, of a flexbox, or of an element with "column-count" or "column-width".
internal static class GapRulePainter
{
    public static void Draw(DisplayListBuilder list, BoxFragment box, GapGeometry gaps, PhysicalOffset offset)
    {
        // The rules of a box that can scroll belong to its content.
        var clip = box.Node is LayoutBox { IsScrollContainer: true }
            ? BoxClips.FindOverflowClip(box, offset)
            : null;
        if (clip is { } area)
        {
            list.Save();
            list.Clip(area);
        }

        offset -= box.Scroll?.Position ?? default;
        var hasColumnsOnTop = box.Style.Column.RuleOverlap is CssValueKeyword.ColumnOverRow;
        var lowerAxis = hasColumnsOnTop
            ? GridAxis.Rows
            : GridAxis.Columns;
        DrawRules(lowerAxis);
        DrawRules(lowerAxis.Opposite);
        if (clip is not null)
        {
            list.Restore();
        }

        void DrawRules(GridAxis axis)
        {
            foreach (var rule in GapRuleFinder.Find(box, gaps, axis))
            {
                var rect = PaintRect.Snap(rule.Rect.Move(offset));
                BorderLines.Draw(list, (int)rect.Left, (int)rect.Top, (int)rect.Right, (int)rect.Bottom, rule.Side, rule.Color, rule.LineStyle);
            }
        }
    }
}
