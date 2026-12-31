// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Balancing;

// The available width of each line in a paragraph. This is only possible to know in advance if all
// lines have the same height, and if nothing but floating boxes at the start reduces the width.
internal sealed class ParagraphWidths
{
    private readonly LayoutUnit _limitedWidth;
    private readonly int _limitedLineCount;

    // The width below the floating boxes
    public LayoutUnit FullWidth { get; }

    public bool HasFloats => _limitedLineCount > 0;

    private ParagraphWidths(LayoutUnit fullWidth, LayoutUnit limitedWidth, int limitedLineCount)
    {
        FullWidth = fullWidth;
        _limitedWidth = limitedWidth;
        _limitedLineCount = limitedLineCount;
    }

    // The first area is that of the next line, and the last one does not have a limit. Returns null
    // if the widths are not known.
    public static ParagraphWidths? Create(InlineContent content, List<FreeArea> areas, int areaIndex, LineContinuation? start)
    {
        const int MaximumAreaCount = 2;
        var areaCount = areas.Count - areaIndex;
        var hasFloats = content.Items.Exists(static item => item.Kind is InlineItemKind.Float);
        if (areaCount == 1 && !hasFloats)
        {
            return new ParagraphWidths(GetWidth(areas[^1]), default, 0);
        }

        if (areaCount > MaximumAreaCount || areas[areaIndex].Shapes is not null)
        {
            return null;
        }

        var block = content.Block.Style;
        var line = new InlineBoxState(content.Fonts, block, block.HasCentralBaseline);
        line.AddTextMetrics();
        if (!HasEqualLines(content, line.Metrics, start))
        {
            return null;
        }

        if (areaCount == 1)
        {
            return new ParagraphWidths(GetWidth(areas[^1]), default, 0);
        }

        var lineHeight = line.Metrics.Height;
        if (lineHeight <= LayoutUnit.Zero)
        {
            return null;
        }

        var height = areas[^1].Rect.BlockStart - areas[areaIndex].Rect.BlockStart;
        var limitedLineCount = float.ConvertToInteger<int>(MathF.Ceiling(height.ToSingle() / lineHeight.ToSingle()));
        return new ParagraphWidths(GetWidth(areas[^1]), GetWidth(areas[areaIndex]), limitedLineCount);
    }

    public LayoutUnit GetWidth(int line)
    {
        return line < _limitedLineCount
            ? _limitedWidth
            : FullWidth;
    }

    private static LayoutUnit GetWidth(FreeArea area)
    {
        return area.Rect.LineEnd - area.Rect.LineStart;
    }

    private static bool HasEqualLines(InlineContent content, LineMetrics lineMetrics, LineContinuation? start)
    {
        var font = content.Fonts.GetMetrics(content.Block.Style);
        var isAtStart = start is null;
        for (var i = start?.Position.Item ?? 0; i < content.Items.Count; i++)
        {
            var item = content.Items[i];
            switch (item.Kind)
            {
                case InlineItemKind.Text:
                    if (item.Length > 0 && HasOtherFonts(item, font) && !FitsInLine(content, item, lineMetrics))
                    {
                        return false;
                    }

                    break;
                case InlineItemKind.OpenTag:
                    if (item.Style.Box.VerticalAlign is not { IsKeyword: true, Keyword: CssValueKeyword.Baseline })
                    {
                        return false;
                    }

                    break;
                case InlineItemKind.CloseTag:
                case InlineItemKind.Control:
                case InlineItemKind.Absolute:
                case InlineItemKind.BidiControl:
                case InlineItemKind.OpenRubyColumn:
                case InlineItemKind.CloseRubyColumn:
                case InlineItemKind.RubyPlaceholder:
                    break;
                case InlineItemKind.Float:
                    if (!isAtStart)
                    {
                        return false;
                    }

                    break;
                case InlineItemKind.Atomic:
                case InlineItemKind.BlockInInline:
                case InlineItemKind.InitialLetter:
                case InlineItemKind.ListMarker:
                    return false;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }

            isAtStart &= item.IsEmpty;
        }

        return true;
    }

    private static bool HasOtherFonts(InlineItem item, FontMetrics font)
    {
        foreach (var part in item.Shape!.Parts)
        {
            if (part.Run.Metrics is { } metrics && !metrics.IsEqual(font))
            {
                return true;
            }
        }

        return false;
    }

    private static bool FitsInLine(InlineContent content, InlineItem item, LineMetrics lineMetrics)
    {
        var text = new InlineBoxState(content.Fonts, item.Style, content.Block.Style.HasCentralBaseline);
        text.AddTextMetrics();
        if (text.CountsAllFonts)
        {
            text.AddFonts(item.Shape!);
        }

        return text.Metrics.Ascent <= lineMetrics.Ascent && text.Metrics.Descent <= lineMetrics.Descent;
    }
}
