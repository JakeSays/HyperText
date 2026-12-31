// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// The content of one line, before its parts have a place.
internal sealed class LineInfo
{
    public InlineContent Content { get; }

    public List<LinePart> Parts { get; } = [];

    // The style of the block. The first line can have another one, and so do the lines in a ruby
    // column.
    public ComputedStyle Style { get; set; }

    public LineRole Role { get; set; }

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

    // How far the text is below the start of the line, because a large first letter needs room
    // above it
    public LayoutUnit InitialLetterAdjustment { get; set; }

    // The same for ruby annotations and emphasis marks above the text. The number is negative if
    // the line can use free space of the line before.
    public LayoutUnit AnnotationAdjustment { get; set; }

    // How far the line starts below its usual place. The area of a large first letter can also
    // contain annotations.
    public LayoutUnit BlockStartAdjustment => AnnotationAdjustment < LayoutUnit.Zero
        ? AnnotationAdjustment + InitialLetterAdjustment
        : LayoutUnit.Max(AnnotationAdjustment, InitialLetterAdjustment);

    // The part of this distance that only results from the annotations
    public LayoutUnit AnnotationOffset => AnnotationAdjustment < LayoutUnit.Zero
        ? AnnotationAdjustment + InitialLetterAdjustment
        : (AnnotationAdjustment - InitialLetterAdjustment).ClampNegativeToZero();

    // How far a large first letter moves together with the text because of annotations
    public LayoutUnit InitialLetterOffset => AnnotationAdjustment < LayoutUnit.Zero
        ? LayoutUnit.Min(AnnotationOffset, LayoutUnit.Zero)
        : AnnotationOffset;

    // The height of the area for a first letter with the property "initial-letter", or zero
    public LayoutUnit InitialLetterBlockSize { get; set; }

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

    // Whether the line is as high as usual although nothing is in it, such as in an empty text
    // field.
    public bool HasHeightIfEmpty { get; set; }

    public bool IsBlockInInline { get; set; }

    public LayoutResult? BlockInInline { get; set; }

    // Whether the line is wider than the available space.
    public bool HasOverflow { get; set; }

    // Whether spaces at the end of the line stay there.
    public bool HasTrailingSpaces { get; set; }

    // Whether the width of the last letters matters.
    public bool NeedsExactEnd { get; }

    // Whether an annotation in the line can hang over the text beside it. The width then is not
    // simply the sum of the widths of all parts.
    public bool MayHaveRubyOverhang { get; set; }

    public LayoutUnit VisibleWidth => Width - HangingWidth;

    // The first item and character after the line
    public InlinePosition EndPosition
    {
        get
        {
            if (Next is not null)
            {
                return Next.Position;
            }

            return EndItem > 0 && EndItem < Content.Items.Count
                ? new InlinePosition(EndItem, Content.Items[EndItem].Start)
                : new InlinePosition(Content.Items.Count, Content.Text.Length);
        }
    }

    public int EndText => EndPosition.Text;

    public LineInfo(InlineContent content, InlinePosition start, bool isFirstLine)
    {
        Content = content;
        Style = content.Style;
        Start = start;
        IsFirstLine = isFirstLine;
        NeedsExactEnd = FindNeedForExactEnd();
    }

    // The first character of the text and the boxes in the line
    public int FindContentStart()
    {
        foreach (var part in Parts)
        {
            if (part.Item.Kind is InlineItemKind.Text or InlineItemKind.Control or InlineItemKind.Atomic && part.Item.Length > 0)
            {
                return part.Start;
            }

            if (part.RubyColumn is { BaseLine: var baseLine } && baseLine.FindContentStart() is var start && start != baseLine.EndText)
            {
                return start;
            }
        }

        return EndText;
    }

    // The first character after the text and the boxes in the line. A line break at the end does
    // not have to count.
    public int FindContentEnd(bool ignoresLineBreak = false)
    {
        for (var i = Parts.Count - 1; i >= 0; i--)
        {
            var part = Parts[i];
            if (ignoresLineBreak && (part.Item.IsForcedBreak || (part.Item.Kind is InlineItemKind.Text && part.Length == 0)))
            {
                continue;
            }

            if (part.Item.Kind is InlineItemKind.Text or InlineItemKind.Control or InlineItemKind.Atomic)
            {
                return part.End;
            }

            if (part.RubyColumn is { BaseLine: var baseLine } && baseLine.FindContentEnd(ignoresLineBreak) is var end && end != baseLine.Start.Text)
            {
                return end;
            }
        }

        return Start.Text;
    }

    // The number of glyphs and boxes in the line. Annotations do not count.
    public int CountGlyphs()
    {
        var count = 0;
        foreach (var part in Parts)
        {
            if (part.Shape is { } shape)
            {
                foreach (var glyphs in shape.Parts)
                {
                    count += glyphs.Count;
                }
            }
            else if (part.Result is not null)
            {
                count++;
            }
            else if (part.RubyColumn is { } column)
            {
                count += column.BaseLine.CountGlyphs();
            }
        }

        return count;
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
        JustifiedEnd = FindContentEnd();
    }

    private static bool IsHangingSpace(char character)
    {
        return character is ' ' or '\t' or '\u3000';
    }

    // The property "text-align-last" is for the last line of a paragraph. Justified text ends with
    // a line that is not justified.
    private CssValueKeyword FindTextAlign()
    {
        var textAlign = Style.Text.TextAlign;
        if (Role is LineRole.RubyBase || (Role is LineRole.RubyAnnotation && IsAnnotationJustified(textAlign)))
        {
            return CssValueKeyword.Justify;
        }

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

    // The usual value of "ruby-align" only counts if the element does not have an alignment of its
    // own.
    private bool IsAnnotationJustified(CssValueKeyword textAlign)
    {
        return Style.Text.RubyAlign is CssValueKeyword.SpaceBetween
            || (Style.Text.RubyAlign is CssValueKeyword.SpaceAround && textAlign is CssValueKeyword.Start or CssValueKeyword.Justify);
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

                while (end > part.Start && IsHangingSpace(Content.Text[end - 1]))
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
