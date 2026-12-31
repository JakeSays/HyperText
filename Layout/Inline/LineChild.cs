// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// A part of a line while the line is under construction. The positions start on the left side of
// the line, and vertically from its baseline.
internal sealed class LineChild
{
    private LogicalRect _rect;

    public LogicalRect Rect
    {
        get => _rect;
        set => _rect = value;
    }

    // The width with margins, which moves the next part.
    public LayoutUnit InlineSize { get; set; }

    // The distance from the left edge of the margin to that of the box
    public LayoutUnit MarginLeft { get; set; }

    // The text or box that this stands for, or null for an inline element.
    public InlineItem? Item { get; private set; }

    public ShapedText? Shape { get; set; }

    // The characters of a text or line break. A line break does not have glyphs.
    public TextRange Characters { get; set; }

    // The text of a hyphen or an ellipsis
    public string? GeneratedText { get; private set; }

    // The block that an ellipsis belongs to, or null for everything else, and the style of the line
    // with the ellipsis
    public LayoutBlock? EllipsisBlock { get; private set; }

    public ComputedStyle? EllipsisStyle { get; private set; }

    // Whether the part is behind an ellipsis. It still counts for the size of the elements around
    // it.
    public bool IsHidden { get; set; }

    public LayoutResult? Result { get; set; }

    // The place of a floating box in the formatting context
    public FlowOffset FlowOffset { get; set; }

    // The distance of emphasis marks from the upper and the lower edge of the text. It is negative
    // if the marks are within the font.
    public LineMetrics MarkDistance { get; set; }

    // The direction of the text, or null for the start of an element.
    public byte? BidiLevel { get; private set; }

    public bool HasOnlyDirectionlessSpaces { get; private set; }

    // Whether this is the start of an element with a visible left edge.
    public bool HasVisibleStart { get; private set; }

    // The number of the innermost element that contains this part, starting at one. Zero means that
    // there is none.
    public int BoxNumber { get; set; }

    // How many parts belong to this one, itself included.
    public int Count { get; set; }

    public bool IsText => EllipsisBlock is not null || Item?.Kind is InlineItemKind.Text or InlineItemKind.Control;

    public bool IsFloat => Item?.Kind is InlineItemKind.Float;

    public bool IsAbsolute => Item?.Kind is InlineItemKind.Absolute;

    // Whether this only marks the start or the end of a base text or of an annotation.
    public bool IsRubyPlaceholder => Item?.Kind is InlineItemKind.RubyPlaceholder;

    // The style of the text or box, or null while the box does not exist yet
    public ComputedStyle? Style => Result?.Fragment.Style ?? EllipsisStyle ?? Item?.Style;

    public bool HasContent => IsText || Result is not null;

    // Whether the part needs room in the line.
    public bool HasInflowContent => IsText || (Result is not null && !IsFloat);

    // Whether this only marks the start of an element, whose box is not finished yet.
    public bool IsPlaceholder => Item is null && Result is null && BidiLevel is null && EllipsisBlock is null;

    // Whether the part moves together with its neighbors when the order changes.
    public bool IsOpaqueForReordering => IsPlaceholder || Result?.Fragment is BoxFragment { IsInlineBox: true };

    private LineChild()
    {
    }

    public static LineChild CreateText(LinePart part, ShapedText? shape, LayoutUnit top, LayoutUnit inlineSize, LayoutUnit blockSize)
    {
        return new LineChild
        {
            Item = part.Item,
            Characters = new TextRange(part.Start, part.End),
            Shape = shape,
            InlineSize = inlineSize,
            BidiLevel = part.Item.BidiLevel,
            HasOnlyDirectionlessSpaces = part.HasOnlyDirectionlessSpaces,
            Rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, top), new LogicalSize(inlineSize, blockSize)),
        };
    }

    public static LineChild CreateGeneratedText(InlineItem item, Hyphen text, LayoutUnit top, LayoutUnit blockSize)
    {
        return new LineChild
        {
            Item = item,
            Shape = text.Shape,
            GeneratedText = text.Text,
            InlineSize = text.InlineSize,
            BidiLevel = item.BidiLevel,
            Rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, top), new LogicalSize(text.InlineSize, blockSize)),
        };
    }

    public static LineChild CreateBox(InlineItem item, LayoutResult result, LogicalOffset offset, LayoutUnit inlineSize)
    {
        return new LineChild
        {
            Item = item,
            Result = result,
            InlineSize = inlineSize,
            BidiLevel = item.BidiLevel,
            Rect = new LogicalRect(offset, default),
        };
    }

    // The place is null if the box waits until the line is complete.
    public static LineChild CreateFloat(InlineItem item, PlacedFloat? place)
    {
        return new LineChild
        {
            Item = item,
            Result = place?.Result,
            FlowOffset = place?.Offset ?? default,
            BidiLevel = item.BidiLevel,
        };
    }

    public static LineChild CreateAbsolute(InlineItem item)
    {
        return new LineChild
        {
            Item = item,
            BidiLevel = item.BidiLevel,
        };
    }

    // The start or the end of a ruby text. Its margins are negative if an annotation hangs over the
    // neighboring text.
    public static LineChild CreateRubyPlaceholder(LinePart part)
    {
        var width = part.InlineSize + part.Margins.InlineSum;
        return new LineChild
        {
            Item = part.Item,
            InlineSize = width,
            BidiLevel = part.Item.BidiLevel,
            Rect = new LogicalRect(new LogicalOffset(part.Margins.InlineStart, LayoutUnit.Zero), new LogicalSize(width, LayoutUnit.Zero)),
        };
    }

    // An invisible character that has a direction
    public static LineChild CreateMark(InlineItem item)
    {
        return new LineChild { BidiLevel = item.BidiLevel };
    }

    // The start of an element
    public static LineChild CreatePlaceholder(LayoutUnit top, LayoutUnit blockSize, bool hasVisibleStart)
    {
        return new LineChild
        {
            HasVisibleStart = hasVisibleStart,
            Rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, top), new LogicalSize(LayoutUnit.Zero, blockSize)),
        };
    }

    public static LineChild CreateInlineBox(LayoutResult result, LogicalRect rect, int count)
    {
        return new LineChild
        {
            Result = result,
            Rect = rect,
            Count = count,
        };
    }

    // The text at the end of a line that is cut off
    public static LineChild CreateEllipsis(LayoutBlock block, ComputedStyle style, string text, ShapedText shape, LogicalRect rect)
    {
        return new LineChild
        {
            EllipsisBlock = block,
            EllipsisStyle = style,
            Shape = shape,
            GeneratedText = text,
            InlineSize = rect.Size.Inline,
            Rect = rect,
        };
    }

    // The same text with fewer letters. As in Chrome, its emphasis marks are at the usual distance
    // again.
    public LineChild CreatePart(ShapedText shape)
    {
        var width = shape.SnappedWidth;
        return new LineChild
        {
            Item = Item,
            Characters = new TextRange(shape.Start, shape.End),
            Shape = shape,
            GeneratedText = GeneratedText,
            InlineSize = width,
            BidiLevel = BidiLevel,
            BoxNumber = BoxNumber,
            Rect = new LogicalRect(Rect.Offset, new LogicalSize(width, Rect.Size.Block)),
        };
    }

    public void Move(LogicalOffset distance)
    {
        _rect.Offset += distance;
    }

    // Adds free space before and after the text or box.
    public void Widen(LayoutUnit left, LayoutUnit right)
    {
        InlineSize += left + right;
        if (Shape is not null)
        {
            Shape = Shape.AddEdgeSpaces(left, right);
            _rect.Size = new LogicalSize(InlineSize, _rect.Size.Block);
        }
        else if (Result is not null)
        {
            _rect.Offset += new LogicalOffset(left, LayoutUnit.Zero);
        }
    }

    // The size of a box is that of its fragment.
    public LogicalSize GetSize(ConstraintSpace space)
    {
        return Result?.Fragment.GetSize(space.Direction) ?? _rect.Size;
    }

    public override string ToString()
    {
        return $"{Item?.Kind.ToString() ?? "Element"} {_rect}";
    }
}
