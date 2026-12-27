// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Positions;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Layers;

namespace Std.Html.Painting.Pages;

// Draws the marked parts of a page, such as the selection. The result belongs on top of the page, so that a new selection does
// not change the display list of the page itself.
internal sealed class MarkPainter
{
    private readonly DisplayListBuilder _list = new(RenderingLimits.Default);
    private readonly PageMarks _marks;
    private readonly MarkColors _colors;

    // Receives the marked rectangles in place of the list, if the caller only needs their places.
    private readonly List<PaintRect>? _rects;

    private MarkPainter(PageMarks marks, MarkColors colors, List<PaintRect>? rects)
    {
        _marks = marks;
        _colors = colors;
        _rects = rects;
    }

    // The result is null if nothing is marked.
    public static DisplayList? Paint(RenderedPage page, PageMarks marks, MarkColors colors)
    {
        if (marks.IsEmpty)
        {
            return null;
        }

        var painter = new MarkPainter(marks, colors, null);
        painter.DrawBox(page.Root, default);
        return painter._list.Build();
    }

    // The places of all marks in the page. Transformed boxes count as if they were not.
    public static List<PaintRect> FindRects(RenderedPage page, PageMarks marks)
    {
        var rects = new List<PaintRect>();
        new MarkPainter(marks, new MarkColors(PaintColor.Black, PaintColor.Black, PaintColor.Black, PaintColor.Black), rects).DrawBox(page.Root, default);
        return rects;
    }

    private void DrawBox(BoxFragment box, PhysicalOffset offset)
    {
        if (!_marks.Touches(box.Node) || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        if (_marks.ContainsImage(box.Node))
        {
            Draw(rect, MarkKind.Selection);
        }

        var hasTransform = StackingRules.HasTransform(box.Style) && !box.Node.IsAnonymous;
        var clip = BoxClips.FindOverflowClip(box, offset);
        var changesList = hasTransform || clip is not null;
        if (changesList)
        {
            _list.Save();
        }

        if (hasTransform)
        {
            _list.Transform(TransformFactory.Create(box.Style, rect));
        }

        if (clip is { } shape)
        {
            _list.Clip(shape);
        }

        foreach (var child in box.Children)
        {
            DrawBox(child.Fragment, offset + child.Offset);
        }

        DrawLines(box, offset);
        if (_marks.HasCaret(box.Node))
        {
            Draw(_marks.Caret.Move(offset), MarkKind.Caret);
        }

        if (changesList)
        {
            _list.Restore();
        }
    }

    private void DrawLines(BoxFragment box, PhysicalOffset offset)
    {
        var marks = _marks.FindMarks(box.Node);
        var line = default(LineItem);
        var lineIndex = 0;
        for (var i = 0; i < box.Lines.Length; i++)
        {
            var item = box.Lines[i];
            switch (item.Kind)
            {
                case LineItemKind.Line:
                    line = item;
                    lineIndex = i;
                    break;
                case LineItemKind.Box:
                    if (_marks.ContainsImage(item.Node))
                    {
                        Draw(ExpandToLine(item.Rect, line, item).Move(offset), MarkKind.Selection);
                    }
                    else if (item.Box is { IsInlineBox: false } atomicBox)
                    {
                        DrawBox(atomicBox, offset + item.Rect.Offset);
                    }

                    break;
                case LineItemKind.Text:
                    if (marks is not null && !item.IsHidden)
                    {
                        var isLast = IsLastText(box, i, lineIndex + line.DescendantCount);
                        DrawText(marks, (LayoutBlock)box.Node, line, item, isLast, offset);
                    }

                    break;
                case LineItemKind.GeneratedText:
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }
        }
    }

    // Whether this is the last text of the line in the order of reading.
    private static bool IsLastText(BoxFragment box, int index, int lineEnd)
    {
        var end = box.Lines[index].Characters.End;
        var i = index;
        while (i >= 1 && box.Lines[i].Kind is not LineItemKind.Line)
        {
            i--;
        }

        for (i++; i <= lineEnd; i++)
        {
            if (box.Lines[i].Kind is LineItemKind.Text && box.Lines[i].Characters.End > end)
            {
                return false;
            }
        }

        return true;
    }

    private void DrawText(List<PageMark> marks, LayoutBlock block, LineItem line, LineItem item, bool isLast, PhysicalOffset offset)
    {
        if (item.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        foreach (var mark in marks)
        {
            var start = Math.Max(mark.Range.Start, item.Characters.Start);
            var end = Math.Min(mark.Range.End, item.Characters.End);
            if (start >= end || (mark.Kind is MarkKind.Selection && item.Style.User.UserSelect is CssValueKeyword.None))
            {
                continue;
            }

            var rect = FindTextRect(block, line, item, mark, isLast).Move(offset);
            switch (mark.Kind)
            {
                case MarkKind.Misspelling when _rects is null && item.Style.Direction.IsHorizontal:
                    DrawWave(rect, item.Rect.Move(offset).Bottom, item);
                    break;
                case MarkKind.Misspelling:
                case MarkKind.Composition:
                    Draw(FindUnderline(rect, item), mark.Kind);
                    break;
                case MarkKind.Match:
                case MarkKind.CurrentMatch:
                case MarkKind.Selection:
                case MarkKind.Caret:
                    Draw(rect, mark.Kind);
                    break;
                default:
                    throw new InvalidOperationException($"The kind {mark.Kind} is not defined.");
            }
        }
    }

    // The line below a misspelled word. The bottom is that of the letters, because the line of the paragraph can be much higher.
    private void DrawWave(PhysicalRect rect, LayoutUnit bottom, LineItem item)
    {
        const float WaveLength = 4;
        const float Height = 3;
        const float ControlDistance = 2.5f;
        var scale = MathF.Max(1, MathF.Round(item.Style.EffectiveZoom));
        var end = bottom.ToSingle();
        var area = new PaintRect(rect.Left.ToSingle(), end - (Height * scale), rect.Right.ToSingle(), end);
        var middle = end - (Height * scale / 2);

        // The waves of neighbors continue each other, because all of them start at a multiple of their length.
        var start = MathF.Floor(area.Left / (WaveLength * scale)) * WaveLength * scale;
        _list.Add(new WaveStep(area, start, middle, WaveLength * scale, ControlDistance * scale, scale, _colors.GetColor(MarkKind.Misspelling)));
    }

    private static PhysicalRect FindTextRect(LayoutBlock block, LineItem line, LineItem item, PageMark mark, bool isLast)
    {
        var text = block.InlineContent.Text;
        var direction = item.Style.Direction.LineDirection;
        var rect = new LogicalRect(default, direction.ToLogical(item.Rect.Size));
        var isRightToLeft = item.Shape is { IsRightToLeft: true };
        var first = item.Shape is null || mark.Range.Start <= item.Characters.Start
            ? FindEdge(rect, isRightToLeft)
            : item.Shape.GetCaretPosition(mark.Range.Start, text);
        var last = item.Shape is null || mark.Range.End >= item.Characters.End
            ? FindEdge(rect, !isRightToLeft)
            : item.Shape.GetCaretPosition(mark.Range.End, text);
        var left = LayoutUnit.Min(first, last);
        var right = LayoutUnit.Max(first, last);

        // The end of a line is visible as a space, so that the user can see whether the line break is selected.
        var isLineEnd = isLast && mark.Range.End > item.Characters.End && !block.Style.HasClippedOverflow;
        if (mark.Kind is MarkKind.Selection && (item.IsLineBreak || isLineEnd))
        {
            var space = LayoutUnit.FromPixels(block.Tree.Fonts.GetMetrics(item.Style).SpaceWidth);
            if (isRightToLeft)
            {
                left -= space;
            }
            else
            {
                right += space;
            }
        }

        rect = new LogicalRect(new LogicalOffset(left, LayoutUnit.Zero), new LogicalSize(right - left, rect.Size.Block));
        var physicalRect = direction.ToPhysical(rect, item.Rect.Size).Move(item.Rect.Offset);
        return ExpandToLine(physicalRect, line, item);
    }

    // The line below text that the user has not confirmed yet
    private static PhysicalRect FindUnderline(PhysicalRect rect, LineItem item)
    {
        var thickness = LayoutUnit.FromPixels(MathF.Max(1, MathF.Round(item.Style.EffectiveZoom)));
        return item.Style.Direction.IsHorizontal
            ? new PhysicalRect(new PhysicalOffset(rect.Left, rect.Bottom - thickness), new PhysicalSize(rect.Size.Width, thickness))
            : new PhysicalRect(rect.Offset, new PhysicalSize(thickness, rect.Size.Height));
    }

    private static LayoutUnit FindEdge(LogicalRect rect, bool isRight)
    {
        return isRight
            ? rect.Size.Inline
            : LayoutUnit.Zero;
    }

    // Marks are as high as the line, so that nothing remains between the lines of a paragraph.
    private static PhysicalRect ExpandToLine(PhysicalRect rect, LineItem line, LineItem item)
    {
        if (item.Style.Direction.IsHorizontal)
        {
            var top = LayoutUnit.Min(rect.Top, line.Rect.Top);
            var bottom = LayoutUnit.Max(rect.Bottom, line.Rect.Bottom);
            return new PhysicalRect(new PhysicalOffset(rect.Left, top), new PhysicalSize(rect.Size.Width, bottom - top));
        }

        var left = LayoutUnit.Min(rect.Left, line.Rect.Left);
        var right = LayoutUnit.Max(rect.Right, line.Rect.Right);
        return new PhysicalRect(new PhysicalOffset(left, rect.Top), new PhysicalSize(right - left, rect.Size.Height));
    }

    private void Draw(PhysicalRect rect, MarkKind kind)
    {
        var paintRect = PaintRect.Snap(rect);
        if (_rects is not null)
        {
            _rects.Add(paintRect);
            return;
        }

        _list.Fill(paintRect, _colors.GetColor(kind));
    }
}
