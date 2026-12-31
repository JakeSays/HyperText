// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// A part of the inline content of a block: a piece of text with the same style, a box, or the start
// or end of an element.
internal sealed class InlineItem
{
    // The style in the first line if it differs from that of the node, or null
    private ComputedStyle? _lineStyle;

    public InlineItemKind Kind { get; }

    public InlineTextKind TextKind { get; set; }

    // The characters in the text of the whole block
    public int Start { get; set; }

    public int End { get; set; }

    public int Length => End - Start;

    // The number of the item in the content of the block
    public int Index { get; set; }

    public LayoutNode Node { get; }

    public ComputedStyle Style => _lineStyle ?? Node.Style;

    public SpaceCollapse EndCollapse { get; set; }

    // Whether the space at the end stands for a line break in the source.
    public bool IsEndCollapsibleNewline { get; set; }

    // Whether the item exists only to allow a line break.
    public bool IsGeneratedBreak { get; set; }

    // Whether the item does not make a line visible.
    public bool IsEmpty { get; set; }

    // Whether the item can also be in a block that does not have lines.
    public bool IsBlockLevel { get; set; }

    // Whether an inline element needs a box, because its text alone does not show its effect on the
    // line.
    public bool NeedsFragment { get; set; }

    // Even numbers stand for text from left to right.
    public byte BidiLevel { get; set; }

    public ShapedText? Shape { get; set; }

    public bool IsRightToLeft => (BidiLevel & 1) != 0;

    public bool IsForcedBreak => TextKind is InlineTextKind.ForcedBreak;

    public bool IsFloatOrAbsolute => Kind is InlineItemKind.Float or InlineItemKind.Absolute;

    public bool IsSingleCollapsibleSpace => Kind is InlineItemKind.Text && EndCollapse is SpaceCollapse.Collapsible && Length == 1;

    public bool IsImage => Kind is InlineItemKind.Atomic && Node is LayoutReplaced;

    public LayoutBox Box => (LayoutBox)Node;

    public InlineItem(InlineItemKind kind, int start, int end, LayoutNode node)
    {
        Kind = kind;
        Start = start;
        End = end;
        Node = node;
        switch (kind)
        {
            case InlineItemKind.Text:
            case InlineItemKind.Control:
            case InlineItemKind.Atomic:
            case InlineItemKind.InitialLetter:
            case InlineItemKind.BlockInInline:
                break;
            case InlineItemKind.OpenTag:
                IsEmpty = IsEmptyEdge(CssLogicalSide.InlineStart);
                NeedsFragment = ((LayoutInline)node).NeedsFragment;
                break;
            case InlineItemKind.CloseTag:
                IsEmpty = IsEmptyEdge(CssLogicalSide.InlineEnd);
                break;
            case InlineItemKind.Float:
            case InlineItemKind.Absolute:
                IsBlockLevel = true;
                IsEmpty = true;
                break;
            case InlineItemKind.ListMarker:
            case InlineItemKind.BidiControl:
            case InlineItemKind.OpenRubyColumn:
            case InlineItemKind.CloseRubyColumn:
            case InlineItemKind.RubyPlaceholder:
                IsEmpty = true;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined.");
        }
    }

    // Creates an item for the rest of the text of this one, and shortens this one.
    public InlineItem Split(int offset)
    {
        var rest = (InlineItem)MemberwiseClone();
        rest.Start = offset;
        rest.Shape = null;
        End = offset;
        Shape = null;
        return rest;
    }

    // Creates the same item for the first line, where it has another style, and where
    // "text-transform" can change the number of characters.
    public InlineItem CreateForFirstLine(ComputedStyle style, int start, int end)
    {
        var item = (InlineItem)MemberwiseClone();
        item._lineStyle = style;
        item.Start = start;
        item.End = end;
        if (Kind is InlineItemKind.OpenTag)
        {
            item.NeedsFragment |= ((LayoutInline)Node).NeedsFragmentFor(style);
        }

        return item;
    }

    public override string ToString()
    {
        return $"{Kind} {Start}-{End}";
    }

    private bool IsEmptyEdge(CssLogicalSide side)
    {
        var style = Style;
        var physicalSide = style.Direction.Resolve(side);
        var borders = BoxEdges.ComputeBorders(style);
        var border = side is CssLogicalSide.InlineStart
            ? borders.InlineStart
            : borders.InlineEnd;
        if (!border.IsZero || !style.GetPadding(physicalSide).IsWithoutEffect)
        {
            return false;
        }

        // In old documents, a margin alone does not make a line visible.
        return style.GetMargin(physicalSide).IsWithoutEffect || Node.Tree.HasQuirkyLines;
    }
}
