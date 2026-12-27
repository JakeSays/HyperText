// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Tables;

namespace Std.Html.Painting.Boxes;

// A shared border of a table, with access to the borders that it meets at its ends.
internal readonly struct SharedEdge
{
    private readonly TableBorders _borders;
    private readonly TableEdge _edge;

    public int Index { get; }

    public CssValueKeyword LineStyle => _edge.LineStyle;

    public LayoutUnit Width => _edge.Width;

    public bool IsVisible => _edge.IsVisible;

    public TableEdge Edge => _edge;

    // Whether the border goes along the rows.
    public bool IsInline => Index % _borders.EdgesPerRow % 2 != 0;

    public int Column => Index % _borders.EdgesPerRow / 2;

    public int Row => Index / _borders.EdgesPerRow;

    public SharedEdge(TableBorders borders, int index)
    {
        _borders = borders;
        _edge = borders.GetEdge(index);
        Index = index;
    }

    // Decides which border covers the place where two of them meet. The result is positive if the first one wins, and zero if
    // they are equal.
    public static int Compare(SharedEdge first, SharedEdge second)
    {
        if (first.Index == second.Index || (!first.IsVisible && !second.IsVisible))
        {
            return 0;
        }

        if (!first.IsVisible || !second.IsVisible)
        {
            return first.IsVisible
                ? 1
                : -1;
        }

        if (first.Width != second.Width)
        {
            return first.Width > second.Width
                ? 1
                : -1;
        }

        return first.LineStyle == second.LineStyle
            ? second._edge.BoxOrder.CompareTo(first._edge.BoxOrder)
            : GetRank(first.LineStyle).CompareTo(GetRank(second.LineStyle));
    }

    // Finds which part of the places at both ends belongs to this border.
    public void FindJoints(out SharedJoint start, out SharedJoint end)
    {
        var perRow = _borders.EdgesPerRow;
        if (IsInline)
        {
            start = CreateJoint(Move(-2), this, Move(-perRow - 1), Move(-1), true);
            end = CreateJoint(this, Move(2), Move(-perRow + 1), Move(1), false);
        }
        else
        {
            start = CreateJoint(Move(-1), Move(1), Move(-perRow), this, true);
            end = CreateJoint(Move(perRow - 1), Move(perRow + 1), this, Move(perRow), false);
        }
    }

    private SharedEdge Move(int distance)
    {
        return new SharedEdge(_borders, Index + distance);
    }

    // The four borders are those before and after the place, and those above and below it.
    private SharedJoint CreateJoint(SharedEdge before, SharedEdge after, SharedEdge over, SharedEdge under, bool isStart)
    {
        var inlineResult = Compare(before, after);
        var blockResult = Compare(over, under);
        var inlineWinner = inlineResult == 1
            ? before
            : after;
        var blockWinner = blockResult == 1
            ? over
            : under;
        var result = Compare(inlineWinner, blockWinner);

        // If several borders are equal, all of them cover the place.
        var otherSide = isStart
            ? 1
            : -1;
        var isWinner = IsInline
            ? result != -1 && inlineResult != otherSide
            : result != 1 && blockResult != otherSide;
        return new SharedJoint(new LogicalSize(blockWinner.Width, inlineWinner.Width), isWinner);
    }

    // The order of the styles is that of Chromium, which differs from the one for the choice between cells.
    private static int GetRank(CssValueKeyword lineStyle)
    {
        return lineStyle switch
        {
            CssValueKeyword.Groove => 0,
            CssValueKeyword.Ridge => 1,
            CssValueKeyword.Dotted => 2,
            CssValueKeyword.Dashed => 3,
            CssValueKeyword.Solid => 4,
            CssValueKeyword.Double => 5,
            _ => -1,
        };
    }
}
