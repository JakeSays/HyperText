// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Text;

namespace HyperText.Layout.Ruby;

// Puts the annotations of a line above and below it. Annotations of different base texts are at the
// same height if they are at the same distance from them.
internal sealed class RubyLinePlacement
{
    private readonly AnnotationExtents _extents;
    private readonly List<LineChild> _children;
    private readonly LineMetrics _lineMetrics;
    private readonly RubyLine _base = new([]);

    // All lines with annotations, in the order of the document
    private readonly List<RubyLine> _lines = [];

    // All annotations of the line, including those of other annotations
    public List<PlacedRubyColumn> Columns { get; } = [];

    // The height of all annotations together above and below the baseline. An empty side has the
    // number zero.
    public LineMetrics Metrics { get; private set; }

    private RubyLinePlacement(AnnotationExtents extents, List<LineChild> children, LineMetrics lineMetrics)
    {
        _extents = extents;
        _children = children;
        _lineMetrics = lineMetrics;
    }

    // The parts of the line already have their horizontal place, and the annotations start at zero.
    public static RubyLinePlacement Place(
        AnnotationExtents extents,
        List<LineChild> children,
        LayoutUnit inlineSize,
        LineMetrics lineMetrics,
        List<PlacedRubyColumn> columns)
    {
        MoveToBaseTexts(children, inlineSize, columns);
        var placement = new RubyLinePlacement(extents, children, lineMetrics);
        placement.AddColumns(placement._base, columns);
        placement.ConnectLines();
        placement.PlaceLines();
        foreach (var column in columns)
        {
            placement.MeasureExtent(column, LayoutUnit.Zero);
        }

        return placement;
    }

    private static void MoveToBaseTexts(List<LineChild> children, LayoutUnit inlineSize, List<PlacedRubyColumn> columns)
    {
        foreach (var column in columns)
        {
            var offset = inlineSize;
            if (column.Start < children.Count)
            {
                offset = children[column.Start].Rect.Offset.Inline;
            }
            else if (children.Count > 0)
            {
                offset = children[^1].Rect.Offset.Inline + children[^1].Rect.Size.Inline;
            }

            column.Move(new LogicalOffset(offset, LayoutUnit.Zero));
            MoveToBaseTexts(column.Children, inlineSize, column.Boxes.RubyColumns);
        }
    }

    // Finds the line for each annotation. If the base text of a column contains other columns, its
    // annotation is farther away than theirs.
    private void AddColumns(RubyLine baseLine, List<PlacedRubyColumn> columns)
    {
        var openColumns = new Stack<OpenColumn>();
        for (var i = 0; i < columns.Count; i++)
        {
            openColumns.Push(new OpenColumn(columns[i]));
            while (openColumns.Count > 0 && (i + 1 == columns.Count || openColumns.Peek().Column.End <= columns[i + 1].Start))
            {
                var closedColumn = openColumns.Pop();
                var line = GetLine([.. baseLine.Level, closedColumn.AdvanceLevel()]);
                line.Add(closedColumn.Column);
                AddColumns(line, closedColumn.Column.Boxes.RubyColumns);
                if (openColumns.TryPeek(out var parent))
                {
                    parent.Unite(closedColumn);
                }
            }
        }
    }

    private RubyLine GetLine(int[] level)
    {
        // Almost all lines have annotations on one or two sides only.
        var line = _lines.Find(line => line.Level.AsSpan().SequenceEqual(level));
        if (line is null)
        {
            line = new RubyLine(level);
            _lines.Add(line);
        }

        return line;
    }

    private void ConnectLines()
    {
        foreach (var line in _lines)
        {
            Columns.AddRange(line.Columns);
            var parentLevel = line.Level[..^1];
            var parent = parentLevel.Length == 0
                ? _base
                : GetLine(parentLevel);
            var siblings = line.Level[^1] > 0
                ? parent.LinesAbove
                : parent.LinesBelow;
            siblings.Add(line);
        }

        _base.SortLines();
        foreach (var line in _lines)
        {
            line.SortLines();
        }
    }

    private void PlaceLines()
    {
        var metrics = Measure(_base);
        _base.Place(LayoutUnit.Zero);
        var ascent = _base.LinesAbove.Count > 0
            ? metrics.Ascent
            : LayoutUnit.Zero;
        var descent = _base.LinesBelow.Count > 0
            ? metrics.Descent
            : LayoutUnit.Zero;
        Metrics = new LineMetrics(ascent, descent);
    }

    // Finds the distances of all annotations of a line. The result is the height of the line
    // together with them.
    private LineMetrics Measure(RubyLine line)
    {
        LineMetrics metrics;
        var decorations = default(LineMetrics);
        if (line.IsBase)
        {
            var nextLine = line.LinesAbove.Count > 0
                ? line.LinesAbove[0]
                : line.LinesBelow[0];
            metrics = _extents.Measure(_children, nextLine.BaseParts);
            decorations = _extents.MeasureDecorations(_children, nextLine.BaseParts);
            if (metrics.Height.IsZero)
            {
                metrics = _lineMetrics;
            }
        }
        else
        {
            line.Measure(_extents);
            metrics = line.Metrics;
        }

        var marks = MeasureMarks(line);
        return new LineMetrics(
            PlaceSide(line, line.LinesAbove, true, metrics.Ascent, decorations.Ascent, marks.Ascent),
            PlaceSide(line, line.LinesBelow, false, metrics.Descent, decorations.Descent, marks.Descent));
    }

    // Places the annotations on one side, from the inside to the outside. All numbers are distances
    // from the baseline. The emphasis marks of the text are outside of its annotations.
    private LayoutUnit PlaceSide(RubyLine line, List<RubyLine> annotations, bool isAbove, LayoutUnit size, LayoutUnit decorationSize, LayoutUnit markSize)
    {
        if (annotations.Count == 0)
        {
            return size + markSize;
        }

        var position = LayoutUnit.Max(size, decorationSize);
        foreach (var annotation in annotations)
        {
            var metrics = Measure(annotation);
            position += SelectSide(metrics, !isAbove);
            annotation.RelativeOffset = isAbove
                ? -position
                : position;
            position += SelectSide(metrics, isAbove);
        }

        // Marks stay beside the text if all annotations are on the other side.
        var outerMarkSize = SelectSide(MeasureMarks(line, annotations[^1]), isAbove);
        return LayoutUnit.Max(size + markSize, position + outerMarkSize);
    }

    private static LayoutUnit SelectSide(LineMetrics metrics, bool isAbove)
    {
        return isAbove
            ? metrics.Ascent
            : metrics.Descent;
    }

    private LineMetrics MeasureMarks(RubyLine line)
    {
        if (line.IsBase)
        {
            return _extents.MeasureMarks(_children);
        }

        var metrics = default(LineMetrics);
        foreach (var column in line.Columns)
        {
            metrics.Unite(_extents.MeasureMarks(column.Children));
        }

        return metrics;
    }

    // The marks of a line, but only of the texts that belong to an annotation
    private LineMetrics MeasureMarks(RubyLine line, RubyLine annotation)
    {
        if (!line.IsBase)
        {
            return MeasureMarks(line);
        }

        var metrics = default(LineMetrics);
        foreach (var column in annotation.Columns)
        {
            metrics.Unite(_extents.MeasureMarks(_children, column.Start, column.End));
        }

        return metrics;
    }

    // Finds the outer edges of the annotations of a column, for the emphasis marks outside of them.
    private void MeasureExtent(PlacedRubyColumn column, LayoutUnit baseOffset)
    {
        foreach (var innerColumn in column.Boxes.RubyColumns)
        {
            MeasureExtent(innerColumn, column.Line!.Offset);
        }

        LayoutUnit? top = null;
        LayoutUnit? bottom = null;
        FindLimits(column, ref top, ref bottom);
        var ascent = baseOffset - (top ?? baseOffset);
        var descent = (bottom ?? baseOffset) - baseOffset;
        column.Extent = new LineMetrics(ascent, descent);
    }

    private void FindLimits(PlacedRubyColumn column, ref LayoutUnit? top, ref LayoutUnit? bottom)
    {
        var metrics = _extents.Measure(column.Children);
        metrics.Add(_extents.MeasureMarks(column.Children));
        if (column.Line!.Level[0] > 0)
        {
            top = LayoutUnit.Min(top ?? -metrics.Ascent, -metrics.Ascent);
        }
        else
        {
            bottom = LayoutUnit.Max(bottom ?? metrics.Descent, metrics.Descent);
        }

        foreach (var innerColumn in column.Boxes.RubyColumns)
        {
            FindLimits(innerColumn, ref top, ref bottom);
        }
    }

    // A column whose base text is not finished yet, and the numbers of the outermost lines above
    // and below it
    private sealed class OpenColumn
    {
        private int _levelAbove;
        private int _levelBelow;

        public PlacedRubyColumn Column { get; }

        public OpenColumn(PlacedRubyColumn column)
        {
            Column = column;
        }

        public int AdvanceLevel()
        {
            if (Column.IsBelow)
            {
                _levelBelow--;
                return _levelBelow;
            }

            _levelAbove++;
            return _levelAbove;
        }

        // An inner column is finished, so the annotation of this one has to be outside of its
        // annotation.
        public void Unite(OpenColumn inner)
        {
            _levelAbove = Math.Max(_levelAbove, inner._levelAbove);
            _levelBelow = Math.Min(_levelBelow, inner._levelBelow);
        }
    }
}
