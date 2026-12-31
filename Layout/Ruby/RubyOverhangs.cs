// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Ruby;

// Finds out how far an annotation can hang over the text beside its column. See
// https://drafts.csswg.org/css-ruby/#ruby-overhang. As in Chrome, all parts have their logical
// order here, because the result has an influence on the end of the line.
internal static class RubyOverhangs
{
    // The empty parts of Chinese and Japanese punctuation marks, as a part of the font size
    private const float SideOfMark = 0.5f;
    private const float SideOfMiddleMark = 0.25f;

    // The part with the given index is the column, or would be. The result does not depend on the
    // text after it.
    public static RubyOverhang Measure(LayoutUnit columnWidth, LineInfo baseLine, LineInfo annotation, LineInfo line, int index)
    {
        var alignment = baseLine.Style.Text.RubyAlign;
        var space = columnWidth - baseLine.Width;
        if (alignment is CssValueKeyword.SpaceBetween || annotation.Width != columnWidth || space <= LayoutUnit.Zero)
        {
            return default;
        }

        // As in Chrome, half of an odd number loses its fraction.
        var halfCharacter = LayoutUnit.FromPixels(annotation.Style.WholeFontSize / 2);
        if (halfCharacter.IsZero)
        {
            return default;
        }

        var inset = Justification.FindRubyInset(baseLine, space);
        if (baseLine.Style.LimitsRubyOverhang)
        {
            return inset is { } limitedInset
                ? MeasureSpaces(space, halfCharacter, limitedInset, alignment is CssValueKeyword.Start, line, index)
                : default;
        }

        if (alignment is CssValueKeyword.Start)
        {
            return new RubyOverhang(LayoutUnit.Zero, LayoutUnit.Min(space, halfCharacter));
        }

        if (inset is null)
        {
            return default;
        }

        var overhang = LayoutUnit.Min(inset.Value, halfCharacter);
        return new RubyOverhang(overhang, overhang);
    }

    // The part of the overhang that the text before the column allows
    public static LayoutUnit LimitStart(LayoutUnit overhang, LineInfo line, int index, ComputedStyle rubyStyle)
    {
        if (overhang <= LayoutUnit.Zero || index < 1)
        {
            return LayoutUnit.Zero;
        }

        var previous = line.Parts[FindPreviousContent(line.Parts, index)];
        if (rubyStyle.LimitsRubyOverhang && previous.Item.Kind is InlineItemKind.Control)
        {
            return overhang;
        }

        if (previous.Item.Kind is not InlineItemKind.Text
            || previous.Item.Style.WholeFontSize > rubyStyle.WholeFontSize
            || HasMarksOnSameSide(previous.Item.Style, rubyStyle))
        {
            return LayoutUnit.Zero;
        }

        if (!rubyStyle.LimitsRubyOverhang)
        {
            return LayoutUnit.Min(overhang, previous.InlineSize / 2);
        }

        var last = previous.End - 1;
        var hasRoom = previous.Length > 0
            && (IsSpace(line.Content.Text[last]) || !MeasureEndOfMark(line.Content, previous.Item, last).IsZero);
        return hasRoom
            ? overhang
            : LayoutUnit.Zero;
    }

    // Moves the text over which the annotation of the last column hangs. The result is the
    // distance.
    public static LayoutUnit ApplyEnd(LineInfo line, InlineItem textItem, ShapedText shape)
    {
        if (FindPreviousColumn(line.Parts, line.Parts.Count, out var hasTextBetween) is not { RubyColumn: { } column } part
            || part.PendingEndOverhang <= LayoutUnit.Zero)
        {
            return LayoutUnit.Zero;
        }

        var style = column.BaseLine.Style;
        var isControl = textItem.Kind is InlineItemKind.Control;
        if ((!style.LimitsRubyOverhang && (hasTextBetween || isControl))
            || style.WholeFontSize < textItem.Style.WholeFontSize
            || HasMarksOnSameSide(textItem.Style, style))
        {
            return LayoutUnit.Zero;
        }

        var width = LayoutUnit.FromPixels(shape.Width);
        LayoutUnit overhang;
        if (!style.LimitsRubyOverhang)
        {
            // The width of the text in this line is not known yet.
            overhang = LayoutUnit.Min(part.PendingEndOverhang, width / 2);
            part.PendingEndOverhang = LayoutUnit.Zero;
        }
        else if (isControl)
        {
            overhang = LayoutUnit.Min(width, part.PendingEndOverhang);
            part.PendingEndOverhang -= overhang;
            column.EndOverhang += overhang;
        }
        else
        {
            overhang = LayoutUnit.Min(part.PendingEndOverhang, MeasureStartSpaces(line.Content, textItem, shape, out var hasOnlySpaces));
            part.PendingEndOverhang = hasOnlySpaces
                ? part.PendingEndOverhang - overhang
                : LayoutUnit.Zero;
            column.EndOverhang += overhang;
        }

        var last = column.BaseLine.Parts[^1];
        var margins = last.Margins;
        margins.InlineEnd -= overhang;
        last.Margins = margins;
        return overhang;
    }

    private static bool IsSpace(char character)
    {
        return CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator;
    }

    private static bool HasMarksOnSameSide(ComputedStyle textStyle, ComputedStyle rubyStyle)
    {
        return textStyle.HasEmphasisMarks && textStyle.HasEmphasisBelow == rubyStyle.HasRubyBelow;
    }

    // With "ruby-overhang: spaces", an annotation only hangs over spaces and the empty parts of
    // punctuation marks.
    private static RubyOverhang MeasureSpaces(LayoutUnit space, LayoutUnit halfCharacter, LayoutUnit inset, bool isAtStart, LineInfo line, int index)
    {
        if (index == 0)
        {
            var end = isAtStart
                ? LayoutUnit.Min(space, halfCharacter)
                : inset;
            return new RubyOverhang(LayoutUnit.Zero, end);
        }

        if (isAtStart)
        {
            return new RubyOverhang(LayoutUnit.Zero, LayoutUnit.Min(space, inset * 2));
        }

        var parts = line.Parts;
        var text = line.Content.Text;
        var totalWidth = LayoutUnit.Zero;
        var spaceWidth = LayoutUnit.Zero;
        var spaceStart = 0;
        var i = FindPreviousContent(parts, index);
        for (; i >= 0; i--)
        {
            var part = parts[i];
            totalWidth += part.InlineSize;
            if (part.Item.Kind is InlineItemKind.Control)
            {
                spaceWidth += part.InlineSize;
                spaceStart = part.Start;
                continue;
            }

            if (part.Item.Kind is not InlineItemKind.Text)
            {
                break;
            }

            spaceStart = part.End;
            while (spaceStart > part.Start && IsSpace(text[spaceStart - 1]))
            {
                spaceStart--;
            }

            if (spaceStart == part.End)
            {
                break;
            }

            if (spaceStart > part.Start)
            {
                spaceWidth += LayoutUnit.FromPixels(part.Item.Shape!.Slice(spaceStart, part.End).Width);
                break;
            }

            spaceWidth += part.InlineSize;
        }

        if (i >= 0 && parts[i].Item.Kind is InlineItemKind.Text && spaceStart > parts[i].Start)
        {
            spaceWidth += MeasureEndOfMark(line.Content, parts[i].Item, spaceStart - 1);
        }

        // The annotation of the column before this one can already hang over the same spaces.
        var usedWidth = FindPreviousColumn(parts, index, out _)?.RubyColumn?.EndOverhang ?? LayoutUnit.Zero;
        var start = LayoutUnit.Min(totalWidth - usedWidth, LayoutUnit.Min(inset, spaceWidth));
        return new RubyOverhang(start, inset);
    }

    private static LayoutUnit MeasureStartSpaces(InlineContent content, InlineItem item, ShapedText shape, out bool hasOnlySpaces)
    {
        var end = item.Start;
        while (end < item.End && IsSpace(content.Text[end]))
        {
            end++;
        }

        hasOnlySpaces = end == item.End;
        return hasOnlySpaces
            ? LayoutUnit.FromPixels(shape.Width)
            : LayoutUnit.FromPixels(shape.Slice(item.Start, end).Width) + MeasureStartOfMark(content, item, shape, end);
    }

    // The empty part of a punctuation mark at the end of a text, unless the mark already is narrow
    // because of the character after it
    private static LayoutUnit MeasureEndOfMark(InlineContent content, InlineItem item, int index)
    {
        var text = content.Text;
        var style = item.Style;
        if (AsianPunctuation.IsClose(text[index]) && IsWide(item.Shape!, index, style))
        {
            var isNarrow = index + 1 < text.Length
                && style.Font.TextSpacingTrim is not CssValueKeyword.SpaceAll
                && AsianPunctuation.IsNarrowBefore(
                    content.Fonts.GetPunctuationKind(style, text[index]),
                    content.Fonts.GetPunctuationKind(style, text[index + 1]));
            if (!isNarrow)
            {
                return LayoutUnit.FromPixels(style.WholeFontSize * SideOfMark);
            }
        }

        return MeasureMiddleMark(text[index], style);
    }

    private static LayoutUnit MeasureStartOfMark(InlineContent content, InlineItem item, ShapedText shape, int index)
    {
        var text = content.Text;
        var style = item.Style;
        if (AsianPunctuation.IsOpen(text[index]) && IsWide(shape, index, style))
        {
            var isNarrow = index > 0
                && style.Font.TextSpacingTrim is not CssValueKeyword.SpaceAll
                && AsianPunctuation.IsNarrowAfter(
                    content.Fonts.GetPunctuationKind(style, text[index]),
                    content.Fonts.GetPunctuationKind(style, text[index - 1]));
            if (!isNarrow)
            {
                return LayoutUnit.FromPixels(style.WholeFontSize * SideOfMark);
            }
        }

        return MeasureMiddleMark(text[index], style);
    }

    private static LayoutUnit MeasureMiddleMark(char character, ComputedStyle style)
    {
        return AsianPunctuation.GetKind(character) is PunctuationKind.Middle
            ? LayoutUnit.FromPixels(style.WholeFontSize * SideOfMiddleMark)
            : LayoutUnit.Zero;
    }

    private static bool IsWide(ShapedText shape, int index, ComputedStyle style)
    {
        const float MinimumPart = 0.9f;
        return MathF.Abs(shape.GetWidth(index, index + 1).ToSingle()) > style.Font.FontSize * MinimumPart;
    }

    // The last part before the given one that is not a tag, or the first one
    private static int FindPreviousContent(List<LinePart> parts, int index)
    {
        var previous = index - 1;
        while (previous > 0 && parts[previous].Item.Kind is InlineItemKind.OpenTag or InlineItemKind.CloseTag)
        {
            previous--;
        }

        return previous;
    }

    // Only text can be between the columns.
    private static LinePart? FindPreviousColumn(List<LinePart> parts, int index, out bool hasTextBetween)
    {
        hasTextBetween = false;
        for (var i = index - 1; i >= 0; i--)
        {
            if (parts[i].RubyColumn is not null)
            {
                return parts[i];
            }

            switch (parts[i].Item.Kind)
            {
                case InlineItemKind.Text:
                case InlineItemKind.Control:
                    hasTextBetween = true;
                    break;
                case InlineItemKind.OpenTag:
                case InlineItemKind.CloseTag:
                case InlineItemKind.OpenRubyColumn:
                case InlineItemKind.CloseRubyColumn:
                case InlineItemKind.RubyPlaceholder:
                    break;
                case InlineItemKind.Atomic:
                case InlineItemKind.InitialLetter:
                case InlineItemKind.BlockInInline:
                case InlineItemKind.Float:
                case InlineItemKind.Absolute:
                case InlineItemKind.ListMarker:
                case InlineItemKind.BidiControl:
                    return null;
                default:
                    throw new InvalidOperationException($"The kind {parts[i].Item.Kind} is not defined.");
            }
        }

        return null;
    }
}
