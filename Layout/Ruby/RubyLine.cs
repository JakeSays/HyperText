// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Ruby;

// All annotations at the same height above or below a line. The base text itself is such a line,
// too.
internal sealed class RubyLine
{
    // The way from the base text to these annotations. The number 1 stands for the first line above
    // another one, and -1 for the first below it. An empty list stands for the base text.
    public int[] Level { get; }

    public List<PlacedRubyColumn> Columns { get; } = [];

    // The parts of the base text below or above the annotations, but only for the first line on
    // each side
    public List<int> BaseParts { get; } = [];

    public LineMetrics Metrics { get; private set; }

    // The distance from the baseline of the line that has these annotations, and that from the base
    // text. A negative one is upward.
    public LayoutUnit RelativeOffset { get; set; }

    public LayoutUnit Offset { get; private set; }

    // The lines with the annotations of this one
    public List<RubyLine> LinesAbove { get; } = [];

    public List<RubyLine> LinesBelow { get; } = [];

    public bool IsBase => Level.Length == 0;

    private bool IsNextToBase => Level is [1] or [-1];

    public RubyLine(int[] level)
    {
        Level = level;
    }

    public void Add(PlacedRubyColumn column)
    {
        Columns.Add(column);
        column.Line = this;
        if (!IsNextToBase)
        {
            return;
        }

        for (var i = column.Start; i < column.End; i++)
        {
            BaseParts.Add(i);
        }
    }

    public void SortLines()
    {
        LinesAbove.Sort(CompareDistance);
        LinesBelow.Sort(CompareDistance);
    }

    // Finds the height of the annotations. An element with a border or a margin around all of an
    // annotation counts instead of the text.
    public void Measure(AnnotationExtents extents)
    {
        var metrics = default(LineMetrics);
        foreach (var column in Columns)
        {
            if (column.Boxes.FindOuterMargins() is not { } margins)
            {
                metrics.Unite(extents.Measure(column.Children));
                continue;
            }

            if (column.Children.Find(static child => child.IsPlaceholder) is { Rect: var rect })
            {
                metrics.Unite(new LineMetrics(margins.BlockStart - rect.Offset.Block, rect.Offset.Block + rect.Size.Block + margins.BlockEnd));
            }
        }

        Metrics = metrics;
    }

    // Moves the annotations to their place. The number is the place of the line that has these
    // annotations.
    public void Place(LayoutUnit parentOffset)
    {
        Offset = parentOffset + RelativeOffset;
        foreach (var column in Columns)
        {
            column.Move(new LogicalOffset(LayoutUnit.Zero, Offset));
        }

        foreach (var line in LinesAbove)
        {
            line.Place(Offset);
        }

        foreach (var line in LinesBelow)
        {
            line.Place(Offset);
        }
    }

    private static int CompareDistance(RubyLine first, RubyLine second)
    {
        return Math.Abs(first.Level[^1]).CompareTo(Math.Abs(second.Level[^1]));
    }
}
