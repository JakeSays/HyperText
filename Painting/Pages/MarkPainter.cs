// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Planes;
using HyperText.Layout.Positions;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Layers;
using HyperText.Painting.Svg;
using HyperText.Style;

namespace HyperText.Painting.Pages;

// Draws the marked parts of a page, such as the selection. The result belongs on top of the page,
// so that a new selection does not change the display list of the page itself.
internal sealed class MarkPainter
{
    private readonly DisplayListBuilder _list = new(RenderingLimits.Default);
    private readonly RenderedPage _page;
    private readonly PageMarks _marks;
    private readonly MarkColors _colors;

    // Receives the marked rectangles in place of the list, if the caller only needs their places.
    private readonly List<PaintRect>? _rects;

    // The colors of the document for selected content
    private readonly SelectionStyles _selectionStyles;

    // Draws texts on top of their mark. Most pages do not need it.
    private DocumentPainter? _texts;

    // Draws the marks in SVG images.
    private SvgMarkPainter? _shapes;

    private MarkPainter(RenderedPage page, PageMarks marks, MarkColors colors, List<PaintRect>? rects)
    {
        _page = page;
        _marks = marks;
        _colors = colors;
        _rects = rects;
        _selectionStyles = new SelectionStyles(page.Tree.Engine);
    }

    // The result is null if nothing is marked.
    public static DisplayList? Paint(RenderedPage page, PageMarks marks, MarkColors colors)
    {
        if (marks.IsEmpty)
        {
            return null;
        }

        var painter = new MarkPainter(page, marks, colors, null);
        painter.DrawBox(page.Root, default, PlaneTransform.Container);
        return painter._list.Build();
    }

    // The places of all marks in the page. Transformed boxes count as if they were not.
    public static List<PaintRect> FindRects(RenderedPage page, PageMarks marks)
    {
        var rects = new List<PaintRect>();
        var colors = new MarkColors(PaintColor.Black, PaintColor.Black, PaintColor.Black, PaintColor.Black);
        new MarkPainter(page, marks, colors, rects).DrawBox(page.Root, default, PlaneTransform.Container);
        return rects;
    }

    // Draws the marks of the HTML in an SVG image. The current coordinates are those of its box.
    public void DrawForeignObject(SvgForeignObject element)
    {
        DrawBox(element.Box, element.Offset, PlaneTransform.Container);
    }

    // The current coordinates are those on the outer plane.
    private void DrawBox(BoxFragment box, PhysicalOffset offset, PlaneTransform outerPlane)
    {
        if (!_marks.Touches(box.Node) || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var plane = outerPlane.Enter(box, offset);
        if (plane.IsSingular && _rects is null)
        {
            return;
        }

        var matrix = plane.FindMatrixTo(outerPlane);
        var rect = new PhysicalRect(offset, box.Size);
        if (_marks.ContainsBox(box.Node))
        {
            DrawSelectedBox(rect, box.Node);
        }

        var clip = BoxClips.FindOverflowClip(box, offset);
        var changesList = !matrix.IsIdentity || clip is not null;
        if (changesList)
        {
            _list.Save();
        }

        _list.Transform(matrix);
        if (clip is { } shape)
        {
            _list.Clip(shape);
        }

        var innerPlane = plane.SharesSpace
            ? plane
            : plane.StartFromPlane();
        foreach (var child in box.Children)
        {
            DrawBox(child.Fragment, offset + child.Offset, innerPlane);
        }

        DrawLines(box, offset, innerPlane);
        if (box.Node is LayoutReplaced { Source: SvgRootElement svg })
        {
            _shapes ??= new SvgMarkPainter(this, _list, _page, _marks, _colors, _selectionStyles, _rects);
            _shapes.Draw(svg, PaintRect.Snap(rect.Shrink(box.Borders + box.Padding)).TopLeft);
        }

        if (_marks.HasCaret(box.Node))
        {
            var caret = _marks.Caret.Move(offset);
            Draw(caret, MarkKind.Caret);
            if (_marks.IsCaretBehindText && _rects is null)
            {
                DrawTexts(box, offset, caret);
            }
        }

        if (changesList)
        {
            _list.Restore();
        }
    }

    // Draws the letters in an area again, because the caret covers them.
    private void DrawTexts(BoxFragment block, PhysicalOffset offset, PhysicalRect area)
    {
        for (var i = 0; i < block.Lines.Length; i++)
        {
            var item = block.Lines[i];
            if (item is { Kind: LineItemKind.Text or LineItemKind.GeneratedText, IsHidden: false } && item.Rect.Move(offset).Intersects(area))
            {
                DrawText(block, i, offset, area, item.Style);
            }
        }
    }

    // Draws the letters of a text in an area again.
    private void DrawText(BoxFragment block, int index, PhysicalOffset offset, PhysicalRect area, ComputedStyle style)
    {
        var rect = PaintRect.Snap(area);
        var color = _page.IsRecolored
            ? _page.FindTextColor(PaintColor.Create(style.TextColor), rect.Center)
            : default(PaintColor?);
        _texts ??= DocumentPainter.CreateForTexts(_list, _page);
        _list.Save();
        _list.Clip(rect);
        _texts.DrawText(block, index, offset, style, color);
        _list.Restore();
    }

    // The colors of the document for selected content, or null for the usual ones. After a change
    // of all colors for a dark window, they do not fit.
    private SelectionStyle? FindSelectionStyle(LayoutNode node)
    {
        return _page.IsRecolored || _rects is not null
            ? null
            : _selectionStyles.Find(node.Source);
    }

    // Draws the mark of an image or of the cell of a table.
    private void DrawSelectedBox(PhysicalRect rect, LayoutNode node)
    {
        if (FindSelectionStyle(node) is not { HasColors: true } style)
        {
            Draw(rect, MarkKind.Selection);
            return;
        }

        var color = PaintColor.Create(style.BackgroundColor.Resolve(style.TextColor ?? node.Style.TextColor));
        _list.Fill(PaintRect.Snap(rect), SelectionStyles.MakeTransparent(color));
    }

    private void DrawSelectedText(BoxFragment block, int index, PhysicalOffset offset, PhysicalRect rect, SelectionStyle selection)
    {
        var item = block.Lines[index];
        if (selection.HasColors)
        {
            _list.Fill(PaintRect.Snap(rect), PaintColor.Create(selection.BackgroundColor.Resolve(selection.TextColor ?? item.Style.TextColor)));
        }
        else
        {
            Draw(rect, MarkKind.Selection);
        }

        // The usual color lets the user see the letters behind it.
        if (selection.HasColors || selection.ChangesText)
        {
            DrawText(block, index, offset, rect, _selectionStyles.CreateTextStyle(item.Style, selection));
        }
    }

    private void DrawLines(BoxFragment box, PhysicalOffset offset, PlaneTransform plane)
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
                case LineItemKind.Annotation:
                    line = item;
                    lineIndex = i;
                    break;
                case LineItemKind.Box:
                    if (_marks.ContainsBox(item.Node))
                    {
                        DrawSelectedBox(ExpandToLine(item.Rect, line, item).Move(offset), item.Node);
                    }
                    else if (item.Box is { IsInlineBox: false } atomicBox)
                    {
                        DrawBox(atomicBox, offset + item.Rect.Offset, plane);
                    }

                    break;
                case LineItemKind.Text:
                    if (marks is not null && !item.IsHidden)
                    {
                        var isLast = IsLastText(box, i, lineIndex + line.DescendantCount);
                        DrawMarks(marks, box, line, i, isLast, offset);
                    }

                    break;
                case LineItemKind.GeneratedText:
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }
        }
    }

    // Whether this is the last text of the line in the order of reading. An annotation does not end
    // a line.
    private static bool IsLastText(BoxFragment box, int index, int lineEnd)
    {
        var end = box.Lines[index].Characters.End;
        var i = index;
        while (i >= 1 && box.Lines[i].Kind is not (LineItemKind.Line or LineItemKind.Annotation))
        {
            i--;
        }

        if (box.Lines[i].Kind is LineItemKind.Annotation)
        {
            return false;
        }

        for (i++; i <= lineEnd && box.Lines[i].Kind is not LineItemKind.Annotation; i++)
        {
            if (box.Lines[i].Kind is LineItemKind.Text && box.Lines[i].Characters.End > end)
            {
                return false;
            }
        }

        return true;
    }

    // Draws the marks of a text. The index is that of the text in the lines of the box.
    private void DrawMarks(List<PageMark> marks, BoxFragment box, LineItem line, int index, bool isLast, PhysicalOffset offset)
    {
        var item = box.Lines[index];
        if (item.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        foreach (var mark in marks)
        {
            var start = Math.Max(mark.Range.Start, item.Characters.Start);
            var end = Math.Min(mark.Range.End, item.Characters.End);
            if (start >= end || (mark.Kind is MarkKind.Selection && !item.Style.IsSelectable))
            {
                continue;
            }

            var rect = FindTextRect((LayoutBlock)box.Node, line, item, mark, isLast).Move(offset);
            switch (mark.Kind)
            {
                case MarkKind.Selection when FindSelectionStyle(item.Node) is { } selection:
                    DrawSelectedText(box, index, offset, rect, selection);
                    break;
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

    // The line below a misspelled word. The bottom is that of the letters, because the line of the
    // paragraph can be much higher.
    private void DrawWave(PhysicalRect rect, LayoutUnit bottom, LineItem item)
    {
        const float WaveLength = 4;
        const float Height = 3;
        const float ControlDistance = 2.5f;
        var scale = MathF.Max(1, MathF.Round(item.Style.EffectiveZoom));
        var end = bottom.ToSingle();
        var area = new PaintRect(rect.Left.ToSingle(), end - (Height * scale), rect.Right.ToSingle(), end);
        var middle = end - (Height * scale / 2);

        // The waves of neighbors continue each other, because all of them start at a multiple of
        // their length.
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

        // The end of a line is visible as a space, so that the user can see whether the line break
        // is selected.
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
