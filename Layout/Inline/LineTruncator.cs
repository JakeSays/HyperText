// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Text;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// Cuts off a line that is too long, and puts an ellipsis or another text at its end.
internal sealed class LineTruncator
{
    private readonly List<LineChild> _children;
    private readonly LineBoxStack _boxes;
    private readonly LayoutBlock _block;
    private readonly ComputedStyle _style;
    private readonly bool _isRightToLeft;
    private readonly LayoutUnit _availableWidth;
    private readonly LineMetrics _metrics;

    // The text after the line, from the left to the right. A text with two directions consists of
    // several parts.
    private readonly List<EllipsisPart> _parts = [];

    private readonly LayoutUnit _ellipsisWidth;

    private LineTruncator(LineInfo line, LayoutBlock block, FontProvider fonts, List<LineChild> children, LineBoxStack boxes, bool isClamped)
    {
        _children = children;
        _boxes = boxes;
        _block = block;
        _style = line.Style;
        _isRightToLeft = line.IsRightToLeft;
        _availableWidth = line.AvailableWidth - line.TextIndent;
        _metrics = fonts.GetMetrics(line.Style).GetLineMetrics(boxes.HasCentralBaseline);
        var text = isClamped
            ? fonts.GetEllipsis(line.Style)
            : GetText(GetStyle(block).Box.TextOverflow, fonts, line.Style);
        AddParts(text, fonts);
        foreach (var part in _parts)
        {
            _ellipsisWidth += part.Shape.SnappedWidth;
        }
    }

    // Whether a line that does not fit into the block ends with an ellipsis.
    public static bool IsNecessary(LayoutBlock block)
    {
        if (block.IsAnonymousBlock && block.Parent is not LayoutBlock { Kind: LayoutBoxKind.Block or LayoutBoxKind.TableCell or LayoutBoxKind.TableCaption })
        {
            return false;
        }

        var style = GetStyle(block);
        return GetScroller(block).HasClippedOverflow && style.HasEllipsis && !block.IsWindowScroller && !ContainsCaret(block);
    }

    // The width is that of the line. The result can be larger, because the first letter always
    // stays visible. The last argument is true for a line that the property "-webkit-line-clamp"
    // limits, even if the line itself is not too long.
    public static LayoutUnit Truncate(
        LineInfo line,
        LayoutBlock block,
        FontProvider fonts,
        List<LineChild> children,
        LineBoxStack boxes,
        LayoutUnit width,
        bool isClamped)
    {
        return new LineTruncator(line, block, fonts, children, boxes, isClamped).Truncate(width);
    }

    // The content of a block with other blocks in it is in an anonymous one, which does not inherit
    // this property.
    private static ComputedStyle GetStyle(LayoutBlock block)
    {
        if (block.IsAnonymousBlock && !block.IsColumnContent && block.Parent is LayoutBlock parent)
        {
            return parent.ContentStyle;
        }

        return block.ContentStyle;
    }

    // The style of the box that cuts off the lines. The text of a "textarea" element is in a block
    // of its own, but the element itself scrolls.
    private static ComputedStyle GetScroller(LayoutBlock block)
    {
        return block is { PseudoElement: CssPseudoElement.InnerElement, Source: TextAreaElement, Parent: LayoutBlock area }
            ? area.ContentStyle
            : GetStyle(block);
    }

    private static bool ContainsCaret(LayoutBlock block)
    {
        if (block.Tree.CaretElement is not { } element)
        {
            return false;
        }

        return block.Source == element || (block.IsAnonymousBlock && block.Parent?.Source == element);
    }

    private static string GetText(CssValue value, FontProvider fonts, ComputedStyle style)
    {
        return value is CssStringValue text
            ? RemoveLineBreaks(text.Text)
            : fonts.GetEllipsis(style);
    }

    private static string RemoveLineBreaks(string text)
    {
        var output = new StringBuilder(text.Length);
        var isAfterBreak = false;
        foreach (var character in text)
        {
            var isBreak = character is '\n' or '\v' or '\f' or '\u0085' or '\u2028' or '\u2029';
            if (!isBreak)
            {
                output.Append(character);
            }
            else if (!isAfterBreak)
            {
                output.Append(' ');
            }

            isAfterBreak = isBreak;
        }

        return output.ToString();
    }

    private void AddParts(string text, FontProvider fonts)
    {
        if (BidiAlgorithm.IsLeftToRight(text))
        {
            _parts.Add(new EllipsisPart(text, fonts.Shape(text, 0, text.Length, _style, _isRightToLeft)));
            return;
        }

        var levels = BidiAlgorithm.ComputeLevels(text, _isRightToLeft);
        var starts = new List<int>();
        var partLevels = new List<byte>();
        for (var i = 0; i < levels.Length; i++)
        {
            if (i == 0 || levels[i] != levels[i - 1])
            {
                starts.Add(i);
                partLevels.Add(levels[i]);
            }
        }

        foreach (var index in BidiAlgorithm.FindVisualOrder([.. partLevels]))
        {
            var end = index + 1 < starts.Count
                ? starts[index + 1]
                : text.Length;
            var part = text[starts[index]..end];
            _parts.Add(new EllipsisPart(part, fonts.Shape(part, 0, part.Length, _style, int.IsOddInteger(partLevels[index]))));
        }
    }

    private LayoutUnit Truncate(LayoutUnit width)
    {
        // The search starts at the end of the text.
        var lastIndex = _children.Count - 1;
        var firstChild = FindFirstChild();
        for (var i = 0; i <= lastIndex; i++)
        {
            var index = _isRightToLeft
                ? i
                : lastIndex - i;
            var child = _children[index];
            if (!TruncateChild(child, child == firstChild, width, out var truncatedChild))
            {
                continue;
            }

            if (truncatedChild is null)
            {
                return AddEllipsis(child, width);
            }

            // The complete text still counts for the size of the element, so it only becomes
            // invisible.
            _children.Insert(index + 1, truncatedChild);
            _boxes.NotifyInserted(index + 1);
            child.IsHidden = true;
            if (_isRightToLeft)
            {
                truncatedChild.Move(new LogicalOffset(child.Rect.Size.Inline - truncatedChild.Rect.Size.Inline, LayoutUnit.Zero));
            }

            return AddEllipsis(truncatedChild, width);
        }

        return width;
    }

    private LineChild? FindFirstChild()
    {
        return _isRightToLeft
            ? _children.FindLast(static child => child.HasInflowContent)
            : _children.Find(static child => child.HasInflowContent);
    }

    // Returns true if the ellipsis has to follow this child.
    private bool TruncateChild(LineChild child, bool isFirst, LayoutUnit width, out LineChild? truncatedChild)
    {
        // The box of an empty element already exists now, but the ellipsis only follows text and
        // images.
        truncatedChild = null;
        if (!child.HasInflowContent || child.Result?.Fragment is BoxFragment { IsInlineBox: true })
        {
            return false;
        }

        var size = child.InlineSize;
        var offset = _isRightToLeft
            ? width - (child.Rect.Offset.Inline + size)
            : child.Rect.Offset.Inline;
        var freeSpace = _availableWidth - offset;
        if (freeSpace <= LayoutUnit.Zero)
        {
            // The padding of the block is visible too, so everything beyond the ellipsis has to
            // disappear.
            child.IsHidden = !isFirst;
            return false;
        }

        freeSpace -= _ellipsisWidth;
        if (freeSpace >= size)
        {
            return true;
        }

        truncatedChild = FindVisiblePart(child, isFirst, freeSpace);
        if (truncatedChild is not null || (isFirst && child.Shape is null))
        {
            return true;
        }

        child.IsHidden = !isFirst;
        return false;
    }

    // The first letter of a line stays visible in every case. The result is null if nothing else
    // fits.
    private LineChild? FindVisiblePart(LineChild child, bool isFirst, LayoutUnit freeSpace)
    {
        if (child.Shape is not { } shape || (freeSpace <= LayoutUnit.Zero && !isFirst))
        {
            return null;
        }

        var position = _isRightToLeft
            ? shape.Width - freeSpace.ToSingle()
            : freeSpace.ToSingle();
        var length = shape.FindEdge(position, !_isRightToLeft) - shape.Start;
        if (length == 0 || length == shape.Length)
        {
            if (!isFirst)
            {
                return null;
            }

            length = length == 0
                ? 1
                : length - 1;
        }

        var split = shape.Start + length;
        var part = _isRightToLeft == shape.IsRightToLeft
            ? shape.Slice(shape.Start, split)
            : shape.Slice(split, shape.End);
        return child.CreatePart(part);
    }

    private LayoutUnit AddEllipsis(LineChild lastChild, LayoutUnit width)
    {
        var offset = _isRightToLeft
            ? lastChild.Rect.Offset.Inline - _ellipsisWidth
            : lastChild.Rect.Offset.Inline + lastChild.InlineSize;
        var partOffset = offset;
        foreach (var part in _parts)
        {
            var size = new LogicalSize(part.Shape.SnappedWidth, _metrics.Height);
            var rect = new LogicalRect(new LogicalOffset(partOffset, -_metrics.Ascent), size);
            _children.Add(LineChild.CreateEllipsis(_block, _style, part.Text, part.Shape, rect));
            partOffset += size.Inline;
        }

        return LayoutUnit.Max(offset + _ellipsisWidth, width);
    }

    private readonly struct EllipsisPart
    {
        public string Text { get; }

        public ShapedText Shape { get; }

        public EllipsisPart(string text, ShapedText shape)
        {
            Text = text;
            Shape = shape;
        }
    }
}
