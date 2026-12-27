// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Inline;

// The content of one line, before its parts have a place.
internal sealed class LineInfo
{
    private readonly InlineContent _content;

    public List<LinePart> Parts { get; } = [];

    // The style of the block. The first line can have another one.
    public ComputedStyle Style { get; }

    public InlinePosition Start { get; }

    // The number of the first item that belongs to the next line. The item can also be in both.
    public int EndItem { get; set; }

    // The next line, or null if this is the last one.
    public LineContinuation? Next { get; set; }

    public LayoutUnit AvailableWidth { get; set; }

    public LayoutUnit Width { get; set; }

    // The width of the spaces that hang over the end of the line.
    public LayoutUnit HangingWidth { get; private set; }

    public LayoutUnit TextIndent { get; set; }

    // The position in the formatting context
    public FlowOffset Offset { get; set; }

    public CssValueKeyword TextAlign { get; private set; } = CssValueKeyword.Left;

    // The direction of the paragraph, which can differ from that of the block.
    public bool IsRightToLeft { get; set; }

    public byte BaseBidiLevel => IsRightToLeft
        ? (byte)1
        : (byte)0;

    // The end of the text that becomes wider with "text-align: justify".
    public int JustifiedEnd { get; private set; }

    public bool IsFirstLine { get; }

    // Whether the line is the last one before a forced break or before the end of the block.
    public bool IsLastLine { get; set; }

    public bool HasForcedBreak { get; set; }

    // Whether nothing is visible, so the line does not need any room.
    public bool IsEmpty { get; set; }

    // Whether the line is as high as usual although nothing is in it, such as in an empty text field.
    public bool HasHeightIfEmpty { get; set; }

    public bool IsBlockInInline { get; set; }

    public LayoutResult? BlockInInline { get; set; }

    // Whether the line is wider than the available space.
    public bool HasOverflow { get; set; }

    // Whether spaces at the end of the line stay there.
    public bool HasTrailingSpaces { get; set; }

    // Whether the width of the last letters matters.
    public bool NeedsExactEnd { get; }

    public LayoutUnit VisibleWidth => Width - HangingWidth;

    // The first character after the line
    public int EndText
    {
        get
        {
            if (Next is not null)
            {
                return Next.Position.Text;
            }

            return EndItem > 0 && EndItem < _content.Items.Count
                ? _content.Items[EndItem].Start
                : _content.Text.Length;
        }
    }

    public LineInfo(InlineContent content, ComputedStyle style, InlinePosition start, bool isFirstLine)
    {
        _content = content;
        Style = style;
        Start = start;
        IsFirstLine = isFirstLine;
        NeedsExactEnd = FindNeedForExactEnd();
    }

    // The sum of the widths of all parts
    public LayoutUnit ComputeWidth()
    {
        var width = TextIndent;
        foreach (var part in Parts)
        {
            width += part.InlineSize;
        }

        return width;
    }

    public void UpdateTextAlign()
    {
        TextAlign = FindTextAlign();
        if (HasTrailingSpaces)
        {
            HangingWidth = ComputeHangingWidth();
            return;
        }

        HangingWidth = LayoutUnit.Zero;
        JustifiedEnd = FindVisibleEnd();
    }

    private static bool IsHangingSpace(char character)
    {
        return character is ' ' or '\t' or '\u3000';
    }

    // The property "text-align-last" is for the last line of a paragraph. Justified text ends with a line that is not justified.
    private CssValueKeyword FindTextAlign()
    {
        var textAlign = Style.Text.TextAlign;
        if (!IsLastLine)
        {
            return textAlign;
        }

        var lastAlign = Style.Text.TextAlignLast;
        if (lastAlign is not CssValueKeyword.Auto)
        {
            return lastAlign;
        }

        return textAlign is CssValueKeyword.Justify
            ? CssValueKeyword.Start
            : textAlign;
    }

    private bool FindNeedForExactEnd()
    {
        var isRightToLeft = Style.Direction.IsRightToLeft;
        return NeedsExactEndFor(Style.Text.TextAlign, isRightToLeft)
            || NeedsExactEndFor(Style.Text.TextAlignLast, isRightToLeft);
    }

    private static bool NeedsExactEndFor(CssValueKeyword textAlign, bool isRightToLeft)
    {
        switch (textAlign)
        {
            case CssValueKeyword.Auto:
            case CssValueKeyword.Start:
                return false;
            case CssValueKeyword.End:
            case CssValueKeyword.Center:
            case CssValueKeyword.WebkitCenter:
            case CssValueKeyword.Justify:
                return true;
            case CssValueKeyword.Left:
            case CssValueKeyword.WebkitLeft:
                return isRightToLeft;
            case CssValueKeyword.Right:
            case CssValueKeyword.WebkitRight:
                return !isRightToLeft;
            default:
                throw new ArgumentOutOfRangeException(nameof(textAlign), textAlign, "The alignment is not defined.");
        }
    }

    private int FindVisibleEnd()
    {
        for (var i = Parts.Count - 1; i >= 0; i--)
        {
            if (Parts[i].Item.Kind is InlineItemKind.Text or InlineItemKind.Control or InlineItemKind.Atomic)
            {
                return Parts[i].End;
            }
        }

        return Start.Text;
    }

    // Also finds the end of the text before the spaces.
    private LayoutUnit ComputeHangingWidth()
    {
        var width = LayoutUnit.Zero;
        for (var i = Parts.Count - 1; i >= 0; i--)
        {
            var part = Parts[i];
            if (part.Item.EndCollapse is SpaceCollapse.Opaque)
            {
                continue;
            }

            var spaceWidth = LayoutUnit.Zero;
            var hasOnlySpaces = false;
            var end = part.End;
            if (part.Item.Kind is InlineItemKind.Control || part.HasOnlyHangingSpaces)
            {
                spaceWidth = part.InlineSize;
                hasOnlySpaces = true;
            }
            else if (part.Item.Kind is InlineItemKind.Text)
            {
                if (part.Length == 0)
                {
                    continue;
                }

                while (end > part.Start && IsHangingSpace(_content.Text[end - 1]))
                {
                    end--;
                }

                if (end == part.Start)
                {
                    spaceWidth = part.InlineSize;
                    hasOnlySpaces = true;
                }
                else if (end < part.End)
                {
                    spaceWidth = LayoutUnit.FromPixels(part.Shape!.GetWidthFrom(end));
                }
            }

            if (spaceWidth.IsZero)
            {
                if (hasOnlySpaces)
                {
                    continue;
                }

                JustifiedEnd = end;
                return width;
            }

            var style = part.Item.Style;
            if (style.CollapsesSpaces)
            {
                width += spaceWidth;
            }
            else if (style.HangsSpaces && !style.BreaksSpaces)
            {
                // At the end of a paragraph, only spaces outside of the available area hang.
                if (width.IsZero && (HasForcedBreak || IsLastLine))
                {
                    var hangingWidth = LayoutUnit.Min(spaceWidth, Width - AvailableWidth).ClampNegativeToZero();
                    hasOnlySpaces &= hangingWidth == spaceWidth;
                    width += hangingWidth;
                }
                else
                {
                    width += spaceWidth;
                }
            }
            else if (hasOnlySpaces)
            {
                end = part.Item.End;
                hasOnlySpaces = false;
            }

            if (!hasOnlySpaces)
            {
                JustifiedEnd = end;
                return width;
            }
        }

        JustifiedEnd = Start.Text;
        return width;
    }
}
