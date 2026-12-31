// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Ruby;

// Measures the height of texts for annotations and emphasis marks. Most fonts are higher than their
// characters, so a square with the size of the font counts instead. Otherwise, the annotations
// would be too far away.
internal sealed class AnnotationExtents
{
    private readonly FontProvider _fonts;

    public AnnotationExtents(FontProvider fonts)
    {
        _fonts = fonts;
    }

    // The height of the parts of a line above and below its baseline
    public LineMetrics Measure(List<LineChild> children)
    {
        var metrics = default(LineMetrics);
        foreach (var child in children)
        {
            metrics.Unite(Measure(child));
        }

        return metrics;
    }

    // The same for some of the parts. If the list of numbers is empty, all of them count.
    public LineMetrics Measure(List<LineChild> children, List<int> indexes)
    {
        if (indexes.Count == 0)
        {
            return Measure(children);
        }

        var metrics = default(LineMetrics);
        foreach (var index in indexes)
        {
            metrics.Unite(Measure(children[index]));
        }

        return metrics;
    }

    // The height of the emphasis marks at a text, on both sides of it
    public LineMetrics MeasureMarks(List<LineChild> children)
    {
        return MeasureMarks(children, 0, children.Count);
    }

    public LineMetrics MeasureMarks(List<LineChild> children, int start, int end)
    {
        var metrics = default(LineMetrics);
        for (var i = start; i < end && i < children.Count; i++)
        {
            metrics.Unite(MeasureMarks(children[i]));
        }

        return metrics;
    }

    // How far the lines of "text-decoration" are above and below the baseline
    public LineMetrics MeasureDecorations(List<LineChild> children, List<int> indexes)
    {
        var metrics = default(LineMetrics);
        if (indexes.Count == 0)
        {
            foreach (var child in children)
            {
                metrics.Unite(MeasureDecorations(child));
            }

            return metrics;
        }

        foreach (var index in indexes)
        {
            metrics.Unite(MeasureDecorations(children[index]));
        }

        return metrics;
    }

    // Finds out how much of the line its annotations and marks need. The annotations relate to the
    // baseline, and are null if there are not any.
    public AnnotationRoom FindRoom(List<LineChild> children, LineMetrics lineMetrics, ComputedStyle lineStyle, LineMetrics? annotations)
    {
        var top = lineMetrics.Ascent;
        var bottom = lineMetrics.Ascent;
        var hasMarksAbove = false;
        var hasMarksBelow = false;
        foreach (var child in children)
        {
            // The box of an element does not count, but its text does.
            if (!child.HasInflowContent || child.Item is null or { Kind: InlineItemKind.Control })
            {
                continue;
            }

            var childTop = lineMetrics.Ascent + child.Rect.Offset.Block;
            var childBottom = childTop + child.Rect.Size.Block;
            var contentTop = childTop;
            var contentBottom = childBottom;
            var style = child.Item.Style;
            if (child.Shape is { } shape)
            {
                var insets = FindSquareInsets(childBottom - childTop, style, shape);
                contentTop += insets.Ascent;
                contentBottom -= insets.Descent;
            }
            else if (child.Item.Kind is InlineItemKind.Atomic)
            {
                contentBottom = Measure(child).Height;
            }

            if (style.EmphasisSign is { } sign)
            {
                var markHeight = _fonts.GetEmphasisMark(style, sign).Metrics.Height;
                if (style.HasEmphasisBelow)
                {
                    contentBottom = childBottom + markHeight + child.MarkDistance.Descent;
                    hasMarksBelow = true;
                }
                else
                {
                    contentTop = childTop - markHeight - child.MarkDistance.Ascent;
                    hasMarksAbove = true;
                }
            }

            top = LayoutUnit.Min(top, contentTop);
            bottom = LayoutUnit.Max(bottom, contentBottom);
        }

        var hasAnnotationsAbove = annotations is { Ascent.IsZero: false };
        var hasAnnotationsBelow = annotations is { Descent.IsZero: false };
        if (hasAnnotationsAbove)
        {
            top = LayoutUnit.Min(top, lineMetrics.Ascent - annotations!.Value.Ascent);
        }

        if (hasAnnotationsBelow)
        {
            bottom = LayoutUnit.Max(bottom, lineMetrics.Ascent + annotations!.Value.Descent);
        }

        var lineHeight = lineMetrics.Height;
        var fontSize = LayoutUnit.FromPixels(lineStyle.Font.FontSize);
        if (bottom - top < fontSize)
        {
            // Such a line is probably empty, but a letter still needs room there.
            var space = ((lineHeight - fontSize) / 2).ClampNegativeToZero();
            top = space;
            bottom = lineHeight - space;
        }

        // The letters of some fonts are higher than the line, but only annotations count.
        if (!hasAnnotationsAbove && !hasMarksAbove)
        {
            top = top.ClampNegativeToZero();
        }

        if (!hasAnnotationsBelow && !hasMarksBelow)
        {
            bottom = LayoutUnit.Min(bottom, lineHeight);
        }

        return new AnnotationRoom(top, bottom, lineHeight);
    }

    // Finds the distance between each text and its emphasis marks, which are outside of the
    // annotations on the same side.
    public void PlaceMarks(List<LineChild> children, List<PlacedRubyColumn> columns)
    {
        var owners = columns.Count > 0
            ? FindOwners(children.Count, columns)
            : null;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (child.Item is not { Kind: InlineItemKind.Text, Style.HasEmphasisMarks: true } item)
            {
                continue;
            }

            var style = item.Style;
            var text = _fonts.GetMetrics(style).GetTextMetrics(style.HasCentralBaseline);
            var insets = child.Shape is { } shape
                ? FindSquareInsets(text.Height, style, shape)
                : default;
            var above = -insets.Ascent;
            var below = -insets.Descent;
            if (owners?[i] is { Extent: var extent })
            {
                if (!extent.Ascent.IsZero)
                {
                    above = extent.Ascent - text.Ascent;
                }

                if (!extent.Descent.IsZero)
                {
                    below = extent.Descent - text.Descent;
                }
            }

            child.MarkDistance = new LineMetrics(above, below);
        }

        foreach (var column in columns)
        {
            PlaceMarks(column.Children, column.Boxes.RubyColumns);
        }
    }

    // The outermost column around each part, or null
    private static PlacedRubyColumn?[] FindOwners(int count, List<PlacedRubyColumn> columns)
    {
        var owners = new PlacedRubyColumn?[count];
        for (var i = columns.Count - 1; i >= 0; i--)
        {
            for (var k = columns[i].Start; k < columns[i].End && k < count; k++)
            {
                owners[k] = columns[i];
            }
        }

        return owners;
    }

    private LineMetrics Measure(LineChild child)
    {
        if (child is { Shape: { } shape, Style: { } style })
        {
            var isCentral = style.HasCentralBaseline;
            var text = _fonts.GetMetrics(style).GetTextMetrics(isCentral);
            var metrics = default(LineMetrics);
            foreach (var part in shape.Parts)
            {
                if (part.Run.Metrics is { } font)
                {
                    metrics.Unite(font.GetSquareMetrics(isCentral));
                }
            }

            metrics = new LineMetrics(
                LayoutUnit.Min(LayoutUnit.FromPixels(metrics.Ascent.ToCeiling()), text.Ascent),
                LayoutUnit.Min(LayoutUnit.FromPixels(metrics.Descent.ToCeiling()), text.Descent));
            metrics.Move(child.Rect.Offset.Block + text.Ascent);
            return metrics;
        }

        // As in Chrome, a large first letter does not have its final place at this time. All of it
        // is below the baseline.
        if (child is not { Item: { Kind: InlineItemKind.Atomic or InlineItemKind.InitialLetter } item, Result.Box: { } box }
            || box.GetSize(item.Style.Direction).Inline.IsZero)
        {
            return default;
        }

        // As in Chrome, the borders of a picture count, but not those of other boxes.
        var area = item.Node is LayoutBox { Kind: LayoutBoxKind.Replaced }
            ? new PhysicalRect(default, box.Size)
            : item.Node.Tree.MeasureContentArea(box);
        var logicalArea = item.Style.Direction.LineDirection.ToLogical(area, box.Size);
        var offset = child.Rect.Offset.Block;
        return new LineMetrics(-logicalArea.Offset.Block - offset, logicalArea.BlockEnd + offset);
    }

    private LineMetrics MeasureMarks(LineChild child)
    {
        if (!child.HasInflowContent || child.Style is not { EmphasisSign: { } sign } style)
        {
            return default;
        }

        var height = _fonts.GetEmphasisMark(style, sign).Metrics.Height;
        return style.HasEmphasisBelow
            ? new LineMetrics(LayoutUnit.Zero, height)
            : new LineMetrics(height, LayoutUnit.Zero);
    }

    private LineMetrics MeasureDecorations(LineChild child)
    {
        return child is { HasInflowContent: true, Style: { Text.Decorations.IsEmpty: false } style }
            ? _fonts.MeasureDecorations(style)
            : default;
    }

    // The distance of the squares of all fonts in a text from its upper and lower edge
    private LineMetrics FindSquareInsets(LayoutUnit height, ComputedStyle style, ShapedText shape)
    {
        var isCentral = style.HasCentralBaseline;
        var ascent = _fonts.GetMetrics(style).GetTextMetrics(isCentral).Ascent;
        var descent = height - ascent;
        LayoutUnit? above = null;
        LayoutUnit? below = null;
        foreach (var part in shape.Parts)
        {
            if (part.Run.Metrics is not { } font)
            {
                continue;
            }

            var square = font.GetSquareMetrics(isCentral);
            var spaceAbove = LayoutUnit.FromPixels((ascent - square.Ascent).ClampNegativeToZero().ToFloor());
            var spaceBelow = LayoutUnit.FromPixels((descent - square.Descent).ClampNegativeToZero().ToFloor());
            above = LayoutUnit.Min(above ?? spaceAbove, spaceAbove);
            below = LayoutUnit.Min(below ?? spaceBelow, spaceBelow);
        }

        return new LineMetrics(above ?? LayoutUnit.Zero, below ?? LayoutUnit.Zero);
    }
}
