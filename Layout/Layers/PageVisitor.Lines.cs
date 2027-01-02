// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Boxes;
using HyperText.Layout.Decorations;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Lists;
using HyperText.Layout.Outlines;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Layers;

// The content of the lines: texts, inline elements, and the boxes between them
internal abstract partial class PageVisitor
{
    // The blocks in which the ends of lines at texts are not at the ends of the texts
    private readonly Dictionary<BoxFragment, DecorationSeries> _decorationSeries = [];

    private readonly InlineAreaFinder _inlineAreas = new();

    // The elements that draw lines at the texts of the current line
    private Dictionary<TextDecoration, DecoratingBox> _decoratingBoxes = CreateDecoratingBoxes();

    // Goes through the letters in a box or in the part of an inline element, but not through
    // anything else.
    protected void VisitLetters(BoxDecoration decoration)
    {
        if (decoration.Block is not { } block)
        {
            VisitAllPhases(decoration.Box, decoration.Offset);
            return;
        }

        var item = block.Lines[decoration.ItemIndex];
        var start = decoration.ItemIndex + 1;
        VisitItems(block, decoration.Offset, item.Rect.Offset, start, start + item.DescendantCount, PaintPhase.Foreground);
    }

    // Adds a single text of a finished page again. The style can be another one than before, but it
    // needs to have the same font.
    protected void VisitText(BoxFragment block, int index, PhysicalOffset offset, ComputedStyle style)
    {
        var line = FindLine(block, index);
        var parent = line;
        for (var i = line + 1; i < index; i++)
        {
            var item = block.Lines[i];
            if (i + item.DescendantCount < index)
            {
                i += item.DescendantCount;
            }
            else if (item.Kind is not LineItemKind.Annotation)
            {
                parent = i;
            }
        }

        FindDecoratingBoxes(block, index);
        var text = block.Lines[index];
        AddDecoratingBoxes(text.Style, text.Rect.Offset);

        // The lines of the other style are at the same places.
        var decorations = text.Style.Text.Decorations;
        for (var i = 0; i < decorations.Length; i++)
        {
            _decoratingBoxes[style.Text.Decorations[i]] = _decoratingBoxes[decorations[i]];
        }

        VisitText(block, index, new LineItem(text, style), offset, block.Lines[parent].Rect.Offset);
    }

    private static Dictionary<TextDecoration, DecoratingBox> CreateDecoratingBoxes()
    {
        return new Dictionary<TextDecoration, DecoratingBox>(ReferenceEqualityComparer.Instance);
    }

    // Goes through a range of the lines of a block. The parent is the line or the inline element
    // around the items.
    private void VisitItems(BoxFragment block, PhysicalOffset offset, PhysicalOffset parentOffset, int start, int end, PaintPhase phase)
    {
        var i = start;
        while (i < end)
        {
            var item = block.Lines[i];
            if (item.IsHidden)
            {
                i += item.DescendantCount + 1;
                continue;
            }

            switch (item.Kind)
            {
                case LineItemKind.Line:
                    StartLine(item);
                    if (item is { HasOwnStyle: true, IsEmptyLine: false } && phase is PaintPhase.Foreground && !IsTextMask)
                    {
                        VisitLineBackground(block, item, offset);
                    }

                    VisitItems(block, offset, item.Rect.Offset, i + 1, i + 1 + item.DescendantCount, phase);
                    break;
                case LineItemKind.Annotation:
                    VisitItems(block, offset, parentOffset, i + 1, i + 1 + item.DescendantCount, phase);
                    break;
                case LineItemKind.Text:
                case LineItemKind.GeneratedText:
                    if (phase is PaintPhase.Foreground)
                    {
                        VisitText(block, i, item, offset, parentOffset);
                    }

                    break;
                case LineItemKind.Box when item.Box!.IsInlineBox:
                    if (IsTextMask || !StackingRules.IsLayer(item.Node))
                    {
                        VisitInlineBox(block, offset, i, phase);
                    }

                    break;
                case LineItemKind.Box:
                    // The box has lines of its own, and the rest of this line still needs the
                    // current elements.
                    var decoratingBoxes = _decoratingBoxes;
                    _decoratingBoxes = CreateDecoratingBoxes();
                    VisitChild(item.Box!, offset + item.Rect.Offset, phase, false);
                    _decoratingBoxes = decoratingBoxes;
                    if (phase is PaintPhase.Foreground && !IsTextMask && item.Node is LayoutBlock { IsCombinedText: true })
                    {
                        VisitCombinedText(item.Node.Parent!, item.Rect.Move(offset));
                    }

                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }

            i += item.DescendantCount + 1;
        }
    }

    // The background of "::first-line". It covers the height of the letters, as if an inline
    // element was around the whole line.
    private void VisitLineBackground(BoxFragment block, LineItem line, PhysicalOffset offset)
    {
        var style = line.Style;
        if (style.Text.Visibility is not CssValueKeyword.Visible || !BackgroundImages.HasBackground(style))
        {
            return;
        }

        var metrics = Fonts.GetMetrics(style).GetLineMetrics(style.HasCentralBaseline);
        var size = line.Rect.Size;
        var rect = style.Direction.IsHorizontal
            ? new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, line.Baseline - metrics.Ascent), new PhysicalSize(size.Width, metrics.Height))
            : new PhysicalRect(new PhysicalOffset(size.Width - line.Baseline - metrics.Descent, LayoutUnit.Zero), new PhysicalSize(metrics.Height, size.Height));
        AddLineBackground(block, line, new BackgroundArea(rect.Move(line.Rect.Offset + offset), default, default));
    }

    // The lines and the emphasis mark beside combined characters. For them, the box counts like a
    // single character of the text around it.
    private void VisitCombinedText(LayoutNode node, PhysicalRect rect)
    {
        var style = node.Style;
        if ((!style.Text.Decorations.IsEmpty || style.HasEmphasisMarks) && style.Text.Visibility is CssValueKeyword.Visible)
        {
            AddCombinedText(node, TextPosition.CreateForCombinedText(rect, style.Direction));
        }
    }

    // The part of an inline element in one line, with its content
    private void VisitInlineBox(BoxFragment block, PhysicalOffset offset, int index, PaintPhase phase)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var item = block.Lines[index];
        if (phase is PaintPhase.Foreground)
        {
            AddDecoratingBoxes(item);
            VisitInlineDecoration(block, offset, index);
            if (!IsTextMask)
            {
                StartForeground(block, offset, index);
            }
        }
        else if (phase is PaintPhase.Outlines && !IsTextMask && OutlineCollector.IsVisible(item.Style) && OutlineCollector.IsFirstPart(block, index))
        {
            AddOutline(item.Node, item.Style, OutlineCollector.FindInLines(block, offset, item.Node));
        }

        VisitItems(block, offset, item.Rect.Offset, index + 1, index + 1 + item.DescendantCount, phase);
    }

    private void VisitInlineDecoration(BoxFragment block, PhysicalOffset offset, int index)
    {
        var item = block.Lines[index];
        var isVisible = item.Style.Text.Visibility is CssValueKeyword.Visible && item.Style.HasBoxDecoration;
        if (!IsTextMask && !item.Box!.HasOnlyBlock && isVisible)
        {
            AddBox(new BoxDecoration(block, index, offset, _inlineAreas.Find(block, offset, index)));
        }
    }

    // The direction of the lines is that of the block, even if an element with "display: contents"
    // has another one.
    private void VisitText(BoxFragment block, int index, LineItem item, PhysicalOffset offset, PhysicalOffset parentOffset)
    {
        AddDecoratingBoxes(item.Style, item.Rect.Offset);
        if (item.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var position = TextPosition.Create(item, block.Style.Direction, offset, parentOffset.Top);
        var isSymbol = item.Node is LayoutText { IsSymbolMarker: true };
        if (!isSymbol && item.Shape is null)
        {
            return;
        }

        var isCombined = ((LayoutBlock)block.Node).IsCombinedText;
        if (isCombined)
        {
            // For narrow glyphs, Chrome slants the text around another place.
            var left = offset.Left.ToSingle();
            if (item.Shape is { Parts: [{ Run.WidthScale: < 1 and var scale }, ..] })
            {
                left += item.Rect.Left.ToSingle() / scale;
            }

            Save();
            Transform(UprightGlyphs.FindCombinedTransform(block.Style, left, Fonts));
        }

        if (isSymbol)
        {
            var symbol = (LayoutText)item.Node;
            var place = symbol.Style.Direction.ToPhysical(ListMarkers.GetSymbolRect(symbol.Tree, symbol), item.Rect.Size);
            AddSymbol(symbol, place.Move(position.Offset));
        }
        else
        {
            AddText(new LineText(item, item.Shape!, block, index, offset, position, FindBoxes(block, index, item, position, offset)));
        }

        if (isCombined)
        {
            Restore();
        }
    }

    // The elements that draw lines at a text
    private DecoratingBox[] FindBoxes(BoxFragment block, int index, LineItem item, TextPosition position, PhysicalOffset offset)
    {
        var decorations = item.Style.Text.Decorations;
        if (decorations.IsEmpty)
        {
            return [];
        }

        var boxes = new DecoratingBox[decorations.Length];
        for (var i = 0; i < boxes.Length; i++)
        {
            boxes[i] = _decoratingBoxes[decorations[i]];
        }

        if (DecorationSeries.IsNecessary(decorations))
        {
            if (!_decorationSeries.TryGetValue(block, out var series))
            {
                series = DecorationSeries.Create(block);
                _decorationSeries.Add(block, series);
            }

            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new DecoratingBox(boxes[i], series.FindPart(index, i));
            }
        }

        return DecorationPlacer.FindBoxes(item.Style, boxes, position, offset, Fonts);
    }

    // The lines of the block itself relate to an anonymous element around the whole line.
    private void StartLine(LineItem line)
    {
        _decoratingBoxes.Clear();
        if (!line.Style.Text.Decorations.IsEmpty)
        {
            var ascent = Fonts.GetMetrics(line.Style).Ascent;
            AddDecoratingBoxes(line.Style, new PhysicalOffset(line.Rect.Left, line.Rect.Top + line.Baseline - ascent));
        }
    }

    // The lines start at the upper left corner of the text, even if the property "text-box-trim"
    // makes the box around the text smaller.
    private void AddDecoratingBoxes(LineItem item)
    {
        var offset = item.Rect.Offset;
        if (item.Box is { } box)
        {
            var left = box.Borders.Left + box.Padding.Left;
            var top = box.Borders.Top + box.Padding.Top;
            var distance = Fonts.GetMetrics(item.Style).GetTrimmedDistance(item.Style);
            offset += item.Style.Direction.IsHorizontal
                ? new PhysicalOffset(left, top - distance)
                : new PhysicalOffset(left - distance, top);
        }

        AddDecoratingBoxes(item.Style, offset);
    }

    // The first box or text in a line that has a decoration defines the place of the line for all
    // others.
    private void AddDecoratingBoxes(ComputedStyle style, PhysicalOffset offset)
    {
        foreach (var decoration in style.Text.Decorations)
        {
            if (!_decoratingBoxes.ContainsKey(decoration))
            {
                _decoratingBoxes.Add(decoration, new DecoratingBox(offset, style, Fonts));
            }
        }
    }

    // The number of the line that contains an item
    private static int FindLine(BoxFragment block, int index)
    {
        var line = index;
        while (block.Lines[line].Kind is not LineItemKind.Line)
        {
            line--;
        }

        return line;
    }

    // Repeats the steps of a line before an inline element, because the element is drawn
    // separately.
    private void FindDecoratingBoxes(BoxFragment block, int index)
    {
        var start = FindLine(block, index);
        StartLine(block.Lines[start]);
        for (var i = start + 1; i < index; i++)
        {
            var item = block.Lines[i];
            if (item.Box is null or { IsInlineBox: true })
            {
                AddDecoratingBoxes(item);
            }
        }
    }
}
