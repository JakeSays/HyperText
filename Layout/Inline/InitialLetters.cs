// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// The box of a letter with the property "initial-letter". The box is as large as the visible part
// of the letter, and the lines of the paragraph go around it.
internal static class InitialLetters
{
    // The width of a line in the box
    public static LayoutUnit MeasureWidth(LineInfo line)
    {
        var fonts = line.Content.Fonts;
        var width = line.TextIndent;
        foreach (var part in line.Parts)
        {
            width += part.Item.Kind is InlineItemKind.Text && part.Shape is { } shape
                ? fonts.FindInk(shape).Size.Inline
                : part.InlineSize;
        }

        return width;
    }

    // Moves the letters of a line in the box, so that their visible part starts at the edge. The
    // result is the height of this part.
    public static LineMetrics AdjustText(List<LineChild> children, FontProvider fonts)
    {
        var metrics = LineMetrics.Empty;
        foreach (var child in children)
        {
            if (child.Item is not { Kind: InlineItemKind.Text } item || child.Shape is not { } shape)
            {
                continue;
            }

            var ink = fonts.FindInk(shape);
            var textMetrics = fonts.GetMetrics(item.Style).GetLineMetrics(item.Style.HasCentralBaseline);
            var offset = new LogicalOffset(child.Rect.Offset.Inline - ink.Offset.Inline, -textMetrics.Ascent);
            child.Rect = new LogicalRect(offset, new LogicalSize(ink.Size.Inline, child.Rect.Size.Block));
            var height = ink.Size.Block;
            var ascent = item.Style.HasCentralBaseline
                ? height / 2
                : -ink.Offset.Block;
            metrics.Unite(new LineMetrics(ascent, height - ascent));
        }

        return metrics;
    }

    // The parts of the letters that hang over the start and the end of the box, as negative
    // numbers. They are in the margin unless the box has a border or a padding.
    public static BoxStrut FindOverhang(BoxFragment box, FontProvider fonts)
    {
        var overhang = default(BoxStrut);
        if (box.Borders != default || box.Padding != default || box.Style.HasCentralBaseline)
        {
            return overhang;
        }

        var lines = box.OriginalLines;
        for (var i = 0; i < lines.Length; i += lines[i].DescendantCount + 1)
        {
            var count = lines[i].DescendantCount;
            if (count == 0)
            {
                continue;
            }

            if (lines[i + 1].Shape is { } first)
            {
                overhang.InlineStart = LayoutUnit.Min(overhang.InlineStart, fonts.FindInk(first).Offset.Inline);
            }

            if (lines[i + count].Shape is { } last)
            {
                overhang.InlineEnd = LayoutUnit.Min(overhang.InlineEnd, last.SnappedWidth - fonts.FindInk(last).InlineEnd);
            }
        }

        return overhang;
    }

    // Finds the place of the box in its line, and the area that the following lines have to avoid.
    // The offset is that of the line.
    public static ExclusionArea Place(LineInfo line, LinePart part, List<LineChild> children, LineMetrics lineMetrics, ConstraintSpace space, FlowOffset lineOffset)
    {
        var child = children.Find(static child => child.Item?.Kind is InlineItemKind.InitialLetter)!;
        var box = child.Result!.Box;
        var size = box.GetSize(space.Direction);
        var isFlipped = space.Direction.HasFlippedLines;
        var margins = part.Margins.FlipBlock(isFlipped);
        var letter = InitialLetter.Find(box.Style)!.Value;
        var lineHeight = line.Style.GetLineHeight(line.Content.Fonts.GetMetrics(line.Style));
        var blockOffset = FindBlockOffset(box, size.Block, letter, line.Style, line.Content.Fonts, lineHeight) + margins.BlockStart;
        if (letter.Size >= letter.Sink)
        {
            // The part above the first line moves the text down, but not the letter.
            line.InitialLetterAdjustment = LayoutUnit.FromPixels(lineHeight.ToSingle() * (letter.Size - letter.Sink));
        }

        var adjustedOffset = blockOffset - line.InitialLetterAdjustment;
        if (isFlipped)
        {
            adjustedOffset = lineHeight - adjustedOffset - size.Block;
        }

        var inlineOffset = child.Rect.Offset.Inline;
        child.Rect = new LogicalRect(new LogicalOffset(inlineOffset, adjustedOffset - lineMetrics.Ascent), child.Rect.Size);

        // The box keeps its number of lines even if the letter is less high.
        var blockSize = letter.Size < letter.Sink
            ? LayoutUnit.Max(size.Block, (lineHeight * letter.Sink) - blockOffset)
            : size.Block;
        var outerSize = new LogicalSize((size.Inline + margins.InlineSum).ClampNegativeToZero(), (blockSize + margins.BlockSum).ClampNegativeToZero());
        var outerOffset = blockOffset - margins.BlockStart + line.InitialLetterOffset;
        var lineStart = space.Direction.IsRightToLeft
            ? lineOffset.Line + inlineOffset + size.Inline - outerSize.Inline + margins.InlineEnd
            : lineOffset.Line + inlineOffset - margins.InlineStart;
        var start = new FlowOffset(lineStart, lineOffset.Block + LayoutUnit.Min(outerOffset, LayoutUnit.Zero));
        var end = new FlowOffset(lineStart + outerSize.Inline, lineOffset.Block + outerOffset + outerSize.Block);
        var rect = new FlowRect(start, end);
        line.InitialLetterBlockSize = rect.BlockSize;
        var side = space.Direction.IsRightToLeft
            ? FloatSide.Right
            : FloatSide.Left;
        return new ExclusionArea(rect, side, true);
    }

    // The place of the box from the start of the area that it needs. The baseline of the letter is
    // that of the last line beside it, or the letter is in the middle if the lines run down.
    private static LayoutUnit FindBlockOffset(
        BoxFragment box,
        LayoutUnit blockSize,
        InitialLetter letter,
        ComputedStyle paragraph,
        FontProvider fonts,
        LayoutUnit lineHeight)
    {
        var height = LayoutUnit.FromPixels(lineHeight.ToSingle() * letter.Size);
        if (paragraph.HasCentralBaseline && box.Style.Text.TextOrientation is not CssValueKeyword.Sideways)
        {
            return (height - blockSize) / 2;
        }

        var baseline = box.FirstBaseline ?? LayoutUnit.Zero;
        var ascent = paragraph.Direction.HasFlippedLines
            ? blockSize - baseline
            : baseline;
        var metrics = fonts.GetMetrics(paragraph).GetLineMetrics(paragraph.HasCentralBaseline);
        metrics.Add(metrics.GetLeading(lineHeight));
        return height - ascent - metrics.Descent;
    }
}
