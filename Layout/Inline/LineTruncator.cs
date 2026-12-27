// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Text;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Layout.Inline;

// Cuts off a line that is too long, and puts an ellipsis or another text at its end.
internal sealed class LineTruncator
{
    private readonly List<LineChild> _children;
    private readonly LineBoxStack _boxes;
    private readonly LayoutBlock _block;
    private readonly bool _isRightToLeft;
    private readonly LayoutUnit _availableWidth;
    private readonly LineMetrics _metrics;
    private readonly string _text;
    private readonly ShapedText _shape;

    private LayoutUnit EllipsisWidth => _shape.SnappedWidth;

    private LineTruncator(LineInfo line, LayoutBlock block, FontProvider fonts, List<LineChild> children, LineBoxStack boxes)
    {
        _children = children;
        _boxes = boxes;
        _block = block;
        _isRightToLeft = line.IsRightToLeft;
        _availableWidth = line.AvailableWidth - line.TextIndent;
        _metrics = fonts.GetMetrics(line.Style).GetLineMetrics(boxes.HasCentralBaseline);
        _text = GetText(GetStyle(block).Box.TextOverflow, fonts, line.Style);
        _shape = fonts.Shape(_text, 0, _text.Length, line.Style, _isRightToLeft);
    }

    // Whether a line that does not fit into the block ends with an ellipsis.
    public static bool IsNecessary(LayoutBlock block)
    {
        if (block.IsAnonymousBlock && block.Parent is not LayoutBlock { Kind: LayoutBoxKind.Block or LayoutBoxKind.TableCell or LayoutBoxKind.TableCaption })
        {
            return false;
        }

        var style = GetStyle(block);
        return style.HasClippedOverflow
            && style.Box.TextOverflow is CssStringValue or CssKeywordValue { Keyword: CssValueKeyword.Ellipsis }
            && !block.IsWindowScroller;
    }

    // The width is that of the line. The result can be larger, because the first letter always stays visible.
    public static LayoutUnit Truncate(
        LineInfo line,
        LayoutBlock block,
        FontProvider fonts,
        List<LineChild> children,
        LineBoxStack boxes,
        LayoutUnit width)
    {
        return new LineTruncator(line, block, fonts, children, boxes).Truncate(width);
    }

    // The content of a block with other blocks in it is in an anonymous one, which does not inherit this property.
    private static ComputedStyle GetStyle(LayoutBlock block)
    {
        return block.IsAnonymousBlock
            ? block.Parent!.Style
            : block.Style;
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

            // The complete text still counts for the size of the element, so it only becomes invisible.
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
        truncatedChild = null;
        if (!child.HasInflowContent)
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
            // The padding of the block is visible too, so everything beyond the ellipsis has to disappear.
            child.IsHidden = !isFirst;
            return false;
        }

        freeSpace -= EllipsisWidth;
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

    // The first letter of a line stays visible in every case. The result is null if nothing else fits.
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
            ? lastChild.Rect.Offset.Inline - EllipsisWidth
            : lastChild.Rect.Offset.Inline + lastChild.InlineSize;
        var rect = new LogicalRect(new LogicalOffset(offset, -_metrics.Ascent), new LogicalSize(EllipsisWidth, _metrics.Height));
        _children.Add(LineChild.CreateEllipsis(_block, _text, _shape, rect));
        return LayoutUnit.Max(offset + EllipsisWidth, width);
    }
}
