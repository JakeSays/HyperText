// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Inline;

// Text with annotations. The base text and the annotation of each column are lines of their own,
// and only one break is possible for both of them.
internal sealed partial class LineBreaker
{
    private void HandleOpenRubyColumn(InlineItem item)
    {
        if (HasEmptyRubyColumn(item.Index) || !HandleRuby())
        {
            AddItem(item);
            MoveAfter(item);
            return;
        }

        HandleOverflowIfNecessary();
    }

    // Whether the column only consists of placeholders.
    private bool HasEmptyRubyColumn(int index)
    {
        return _items[index + 1].Kind is InlineItemKind.RubyPlaceholder
            && (_items[index + 2].Kind is InlineItemKind.CloseRubyColumn
                || (_items[index + 2].Kind is InlineItemKind.RubyPlaceholder && _items[index + 3].Kind is InlineItemKind.CloseRubyColumn));
    }

    // Returns null if the column does not have an annotation.
    private RubyContinuation? FindRuby(int columnItem)
    {
        var annotationStart = -1;
        var depth = 0;
        for (var i = columnItem + 1; i < _items.Count; i++)
        {
            var item = _items[i];
            if (item.Kind is InlineItemKind.OpenRubyColumn)
            {
                depth++;
            }
            else if (item.Kind is InlineItemKind.CloseRubyColumn)
            {
                if (depth > 0)
                {
                    depth--;
                    continue;
                }

                return annotationStart < 0
                    ? null
                    : new RubyContinuation(columnItem, annotationStart, new InlinePosition(annotationStart, _items[annotationStart].Start), annotationStart, i);
            }
            else if (depth == 0 && item is { Kind: InlineItemKind.OpenTag, Node: LayoutInline { IsRubyAnnotation: true } })
            {
                annotationStart = i;
            }
        }

        throw new InvalidOperationException("The ruby column does not have an end.");
    }

    // Adds a ruby column, or as much of it as fits. The width is that of an earlier attempt, and
    // the base text now has to be narrower. Returns false if the column does not have an
    // annotation.
    private bool HandleRuby(LayoutUnit? earlierWidth = null)
    {
        // Going back can set the field again.
        var start = _ruby;
        _ruby = null;
        if ((start ?? FindRuby(_current.Item)) is not { } ruby)
        {
            return false;
        }

        var baseStart = start is null
            ? new InlinePosition(_current.Item + 1, CurrentItem.End)
            : _current;
        var annotationStyle = _items[ruby.AnnotationStartItem].Node.Style;
        var baseLine = BreakRubyLine(baseStart, ruby.BaseEndItem, LineBreakMode.MaximumSize, null, _trailingSpace, true);
        baseLine.Style = _style;
        baseLine.Role = LineRole.RubyBase;
        baseLine.UpdateTextAlign();
        var annotation = BreakRubyLine(ruby.AnnotationPosition, ruby.AnnotationEndItem, LineBreakMode.MaximumSize, null, TrailingSpaceState.Leading, false);
        annotation.Style = annotationStyle;
        var width = LayoutUnit.Max(baseLine.Width, annotation.Width);
        var availableWidth = RemainingWidth.ClampNegativeToZero();
        var overhang = RubyOverhangs.Measure(width, baseLine, annotation, _line, _line.Parts.Count);
        var startOverhang = RubyOverhangs.LimitStart(overhang.Start, _line, _line.Parts.Count, _style);
        var isUnbreakable = IsUnbreakable(baseLine, annotation);
        LinePart part;
        if (isUnbreakable || (earlierWidth is null && width <= availableWidth + startOverhang))
        {
            if (_mode is LineBreakMode.Content)
            {
                // The purpose of the lines so far was only their width.
                baseLine = BreakRubyLine(baseStart, ruby.BaseEndItem, LineBreakMode.Content, null, _trailingSpace, true);
                annotation = BreakRubyLine(ruby.AnnotationPosition, ruby.AnnotationEndItem, LineBreakMode.Content, null, TrailingSpaceState.Leading, false);
                annotation.Style = annotationStyle;
            }

            part = AddRubyColumn(baseLine, annotation, ruby, start, width);
            part.CanBreakInside = !isUnbreakable;
            _current = annotation.EndPosition;
            return true;
        }

        // As in Chrome, a base text with a width of zero does not have a limit the second time.
        var wholeBaseWidth = baseLine.Width;
        LayoutUnit? baseLimit = availableWidth * wholeBaseWidth / width;
        if (earlierWidth is { } previousWidth)
        {
            baseLimit = previousWidth.IsZero
                ? null
                : previousWidth - LayoutUnit.FromPixels(1);
        }

        baseLine = BreakRubyLine(baseStart, ruby.BaseEndItem, _mode, baseLimit, _trailingSpace, false);
        if (baseLine.Next is null)
        {
            // The annotation has to be complete as well, because text after the column can follow
            // in the same line.
            var mode = _mode is LineBreakMode.MinimumSize
                ? LineBreakMode.MaximumSize
                : _mode;
            annotation = BreakRubyLine(ruby.AnnotationPosition, ruby.AnnotationEndItem, mode, null, TrailingSpaceState.Leading, false);
        }
        else
        {
            var annotationLimit = earlierWidth is null
                ? availableWidth * annotation.Width / width
                : annotation.Width * baseLine.Width / wholeBaseWidth;
            annotation = BreakRubyLine(ruby.AnnotationPosition, ruby.AnnotationEndItem, _mode, annotationLimit, TrailingSpaceState.Leading, false);
        }

        annotation.Style = annotationStyle;
        part = AddRubyColumn(baseLine, annotation, ruby, start, LayoutUnit.Max(baseLine.Width, annotation.Width));
        part.CanBreakInside = true;
        if (baseLine.Next is null)
        {
            _current = annotation.EndPosition;
            return true;
        }

        _current = baseLine.EndPosition;
        part.RubyColumn!.End = ruby.MoveTo(annotation.EndPosition);
        if (earlierWidth is null)
        {
            HandleOverflowIfNecessary();
            if (_line.Parts.Count > 0)
            {
                _state = LineState.Done;
            }
        }

        return true;
    }

    // Columns within another one never break, and neither do those with a short text.
    private bool IsUnbreakable(LineInfo baseLine, LineInfo annotation)
    {
        const int MaximumBaseGlyphCount = 4;
        const int MaximumAnnotationGlyphCount = 8;
        return _endItem != _items.Count
            || !_wraps
            || baseLine.Width <= LayoutUnit.Zero
            || _content.Block.Style.Text.TextWrapStyle is CssValueKeyword.Balance or CssValueKeyword.Pretty
            || (baseLine.CountGlyphs() <= MaximumBaseGlyphCount && annotation.CountGlyphs() <= MaximumAnnotationGlyphCount);
    }

    // Creates the line for a base text or an annotation. If the limit is null, it never ends before
    // the given item.
    private LineInfo BreakRubyLine(
        InlinePosition start,
        int endItem,
        LineBreakMode mode,
        LayoutUnit? limit,
        TrailingSpaceState startSpace,
        bool keepsTrailingSpace)
    {
        return new LineBreaker(this, start, endItem, mode, limit, startSpace, keepsTrailingSpace).NextLine();
    }

    private LinePart AddRubyColumn(LineInfo baseLine, LineInfo annotation, RubyContinuation ruby, RubyContinuation? start, LayoutUnit width)
    {
        var item = _items[ruby.ColumnItem];
        var part = AddEmptyItem(item);
        part.InlineSize = width;
        baseLine.Style = _style;
        baseLine.Role = LineRole.RubyBase;
        baseLine.UpdateTextAlign();
        _line.MayHaveRubyOverhang |= baseLine.MayHaveRubyOverhang;
        annotation.Role = LineRole.RubyAnnotation;
        annotation.UpdateTextAlign();
        var isBelow = item is { Node: LayoutInline { IsRuby: true }, Style.HasRubyBelow: true };
        part.RubyColumn = new RubyColumn(baseLine, annotation, isBelow, ruby.AnnotationStartItem, start);
        part.End = annotation.EndText;
        part.CreatesLine = true;
        part.HasWaitingFloats |= HasFloats(baseLine) || HasFloats(annotation);
        part.CanBreakAfter = CanBreakAfterRubyColumn(baseLine, ruby.AnnotationEndItem);
        _position += width;
        if (baseLine.Width < width)
        {
            AddRubyOverhang(part);
        }

        _trailingSpace = TrailingSpaceState.Unknown;
        return part;
    }

    private static bool HasFloats(LineInfo line)
    {
        return line.Parts.Count > 0 && line.Parts[^1].HasWaitingFloats;
    }

    // The annotation is wider than its base text. A part of it can be above the neighboring text.
    private void AddRubyOverhang(LinePart part)
    {
        _line.MayHaveRubyOverhang = true;
        var index = _line.Parts.Count - 1;
        var column = part.RubyColumn!;
        var overhang = RubyOverhangs.Measure(part.InlineSize, column.BaseLine, column.Annotation, _line, index);
        if (overhang.End > LayoutUnit.Zero)
        {
            part.PendingEndOverhang = overhang.End;
            _mayHaveEndOverhang = true;
        }

        var startOverhang = RubyOverhangs.LimitStart(overhang.Start, _line, index, part.Item.Style);
        if (!startOverhang.IsZero)
        {
            column.BaseLine.Parts[0].Margins = new BoxStrut { InlineStart = -startOverhang };
            _position -= startOverhang;
        }
    }

    // The invisible characters around columns do not have an influence on line breaks.
    private bool CanBreakAfterRubyColumn(LineInfo baseLine, int endItem)
    {
        if (!_wraps)
        {
            return false;
        }

        if (baseLine.Next is not null)
        {
            return true;
        }

        var end = _items[endItem];
        var nextText = end.End + CountRubyControls(end);
        return IsBreakable(CutContext(_text.AsSpan(baseLine.Start.Text..baseLine.EndText), true), CutContext(_text.AsSpan(nextText), false));
    }

    // The number of invisible characters for ruby columns directly after an item
    private int CountRubyControls(InlineItem item)
    {
        for (var i = item.Index + 1; i < _endItem; i++)
        {
            if (_items[i].Length > 0 && _items[i].Kind is not InlineItemKind.OpenRubyColumn and not InlineItemKind.CloseRubyColumn)
            {
                return _items[i].Start - item.End;
            }
        }

        var end = _endItem < _items.Count
            ? _items[_endItem].Start
            : _text.Length;
        return end - item.End;
    }

    // Only the text beside the break matters. A copy of all of it for each column would need too
    // much time in a long text.
    private static string CutContext(ReadOnlySpan<char> text, bool isBeforeBreak)
    {
        const int MaximumLength = 200;
        if (text.Length <= MaximumLength)
        {
            return text.ToString();
        }

        return isBeforeBreak
            ? text[^MaximumLength..].ToString()
            : text[..MaximumLength].ToString();
    }

    private bool CanBreakBeforeRubyControls(InlineItem item, int controlCount)
    {
        if (_text[item.End] is EndOfIsolate)
        {
            return _finder.IsBreakable(item.End + controlCount);
        }

        var start = Math.Min(_finder.Start, item.End);
        return IsBreakable(CutContext(_text.AsSpan(start..item.End), true), CutContext(_text.AsSpan(item.End + controlCount), false));
    }
}
