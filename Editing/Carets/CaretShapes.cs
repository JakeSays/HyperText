// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Editing.Carets;

// The area of a caret with the property "caret-shape". Usually, it is a thin line before the next
// letter.
internal static class CaretShapes
{
    // The place in the box of the caret
    public static PhysicalRect Find(CaretPlace place, CssValueKeyword shape)
    {
        switch (shape)
        {
            case CssValueKeyword.Auto:
            case CssValueKeyword.Bar:
                return place.Rect;
            case CssValueKeyword.Block:
                return FindBlock(place);
            case CssValueKeyword.Underscore:
                return FindLowerEdge(place);
            default:
                throw new ArgumentOutOfRangeException(nameof(shape), shape, "The shape of the caret is not defined.");
        }
    }

    // The area of the next letter
    private static PhysicalRect FindBlock(CaretPlace place)
    {
        var width = FindZeroWidth(place.Box.Node, place.Style);
        if (place is not { Text: { } text, Box.Node: LayoutBlock block })
        {
            return Widen(place.Rect, place.Style, place.IsRightToLeft, width);
        }

        // At the end of a text, the next one supplies the letter. If the text is empty, the width
        // is that of the digit zero.
        var content = block.InlineContent.Text;
        var letterText = text;
        var character = place.Character;
        if (!text.IsLineBreak && character >= text.Characters.End && FindNext(place, text) is { } next)
        {
            letterText = next;
            character = next.Characters.Start;
        }

        var letterWidth = FindLetterWidth(letterText, content, character);
        if (letterWidth.IsZero)
        {
            letterWidth = width;
        }

        var rect = Widen(place.Rect, place.Style, text.IsRightToLeft, letterWidth);
        return place.Style.Direction.IsHorizontal
            ? new PhysicalRect(new PhysicalOffset(rect.Left, letterText.Rect.Top), new PhysicalSize(rect.Size.Width, letterText.Rect.Size.Height))
            : new PhysicalRect(new PhysicalOffset(letterText.Rect.Left, rect.Top), new PhysicalSize(letterText.Rect.Size.Width, rect.Size.Height));
    }

    // The line below the next letter, or beside it in vertical text. It is as thick as the usual
    // caret.
    private static PhysicalRect FindLowerEdge(CaretPlace place)
    {
        var rect = FindBlock(place);
        var thickness = LayoutUnit.Min(place.Rect.Size.Width, place.Rect.Size.Height);
        switch (place.Style.Text.WritingMode)
        {
            case CssValueKeyword.HorizontalTb:
                return new PhysicalRect(new PhysicalOffset(rect.Left, rect.Bottom - thickness), new PhysicalSize(rect.Size.Width, thickness));
            case CssValueKeyword.VerticalRl:
            case CssValueKeyword.VerticalLr:
            case CssValueKeyword.SidewaysRl:
                return new PhysicalRect(rect.Offset, new PhysicalSize(thickness, rect.Size.Height));
            case CssValueKeyword.SidewaysLr:
                return new PhysicalRect(new PhysicalOffset(rect.Right - thickness, rect.Top), new PhysicalSize(thickness, rect.Size.Height));
            default:
                throw new ArgumentOutOfRangeException(nameof(place), place.Style.Text.WritingMode, "The direction of the lines is not defined.");
        }
    }

    // Changes the size in the direction of the line. The edge before the next letter stays at its
    // place.
    private static PhysicalRect Widen(PhysicalRect caret, ComputedStyle style, bool isRightToLeft, LayoutUnit width)
    {
        if (style.Direction.IsHorizontal)
        {
            var left = isRightToLeft
                ? caret.Left - width
                : caret.Left;
            return new PhysicalRect(new PhysicalOffset(left, caret.Top), new PhysicalSize(width, caret.Size.Height));
        }

        var isUpward = isRightToLeft != style.Text.WritingMode is CssValueKeyword.SidewaysLr;
        var top = isUpward
            ? caret.Bottom - width
            : caret.Top;
        return new PhysicalRect(new PhysicalOffset(caret.Left, top), new PhysicalSize(caret.Size.Width, width));
    }

    // The text that directly follows another one for a reader
    private static LineItem? FindNext(CaretPlace place, LineItem text)
    {
        var lines = place.Box.Lines;
        for (var i = place.Line + 1; i < lines.Length; i++)
        {
            if (lines[i].Kind is not LineItemKind.Text || lines[i].Node != text.Node || lines[i].Characters.Start != text.Characters.Start)
            {
                continue;
            }

            var next = text.IsRightToLeft
                ? i - 1
                : i + 1;
            return next < lines.Length && lines[next].Kind is LineItemKind.Text
                ? lines[next]
                : null;
        }

        return null;
    }

    private static LayoutUnit FindLetterWidth(LineItem text, string content, int character)
    {
        if (text.Shape is not { } shape || character >= text.Characters.End)
        {
            return LayoutUnit.Zero;
        }

        var length = TextElements.FindLength(content.AsSpan()[character..text.Characters.End]);
        var width = shape.GetCaretPosition(character + length, content) - shape.GetCaretPosition(character, content);
        return LayoutUnit.Max(width, LayoutUnit.Zero - width);
    }

    private static LayoutUnit FindZeroWidth(LayoutNode node, ComputedStyle style)
    {
        return LayoutUnit.FromPixels(node.Tree.Fonts.GetMetrics(style).ZeroWidth);
    }
}
