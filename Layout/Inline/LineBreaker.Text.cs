// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

internal sealed partial class LineBreaker
{
    private void HandleText(InlineItem item, ShapedText shape)
    {
        if (_state is LineState.Trailing)
        {
            HandleTrailingSpaces(item, shape);
            return;
        }

        // A space at the start of a line disappears.
        if (_trailingSpace is TrailingSpaceState.Leading && item.Style.CollapsesSpaces && _text[_current.Text] == ' ')
        {
            _current = new InlinePosition(_current.Item, _current.Text + 1);
            if (_current.Text == item.End)
            {
                HandleEmptyText(item);
                return;
            }
        }

        if (_state is LineState.Continue && !Fits)
        {
            // The line is full, but spaces never make it too wide.
            if (_wraps && IsSpace(_text[_current.Text]))
            {
                HandleTrailingSpaces(item, shape);
                if (_state is not LineState.Done)
                {
                    _state = LineState.Continue;
                    return;
                }
            }

            HandleOverflow();
            return;
        }

        RemoveHyphen();
        if (_mayHaveEndOverhang)
        {
            _position -= RubyOverhangs.ApplyEnd(_line, item, shape);
        }

        var part = AddItem(item);
        part.CreatesLine = true;
        if (_wraps)
        {
            // An inner line needs the glyphs.
            if (_mode is not LineBreakMode.MinimumSize || _parent is not null || !MeasureWords(part, item, shape))
            {
                HandleWrappingText(part, item, shape);
            }

            return;
        }

        part.Shape = shape.Slice(part.Start, part.End);
        part.InlineSize = part.Shape.SnappedWidth.ClampNegativeToZero();
        _trailingSpace = TrailingSpaceState.Unknown;
        _position += part.InlineSize;
        MoveAfter(item);
    }

    private void HandleWrappingText(LinePart part, InlineItem item, ShapedText shape)
    {
        if (_end is { } end)
        {
            HandleTextUpTo(end, part, item, shape);
            return;
        }

        var fits = BreakText(part, item, shape, RemainingWidth, RemainingWidth);
        _position += part.InlineSize;
        MoveAfter(part);
        if (fits)
        {
            if (part.End < item.End)
            {
                HandleTrailingSpaces(item, shape);
            }

            return;
        }

        // If the glyphs are not known, the only way is to cut the word.
        if (part.Shape is null)
        {
            HandleOverflow();
            return;
        }

        if (part.HasOnlyHangingSpaces)
        {
            _state = LineState.Trailing;
            if (item.Style.PreservesSpaces && IsSpace(_text[part.End - 1]) && (_parent is null || _line.Parts.Count > 1))
            {
                // The spaces are added again as such, and their width does not count then.
                Rewind(_line.Parts.Count - 1);
            }

            return;
        }

        if (_state is LineState.Overflow)
        {
            if (part.CanBreakAfter)
            {
                _state = LineState.Trailing;
            }

            return;
        }

        if (!IsAllSpaces(part.Start, part.End))
        {
            HandleOverflow();
        }
    }

    // Finds the part of the text that fits. Returns false if the result is too wide. The second
    // width also has room for a hyphen.
    private bool BreakText(LinePart part, InlineItem item, ShapedText shape, LayoutUnit availableWidth, LayoutUnit widthWithHyphen)
    {
        var breaker = CreateTextBreaker(item, shape);
        TextBreakResult result;
        LayoutUnit size;
        while (true)
        {
            result = breaker.Break(part.Start, availableWidth.ClampNegativeToZero());
            if (result.Shape is null)
            {
                part.InlineSize = widthWithHyphen + LayoutUnit.FromPixels(1);
                part.End = item.End;
                part.Shape = null;
                return false;
            }

            size = result.Shape.SnappedWidth.ClampNegativeToZero();
            part.InlineSize = size;
            if (!result.IsHyphenated)
            {
                break;
            }

            var hyphenSize = AddHyphen(_line.Parts.IndexOf(part));
            var room = widthWithHyphen - size;
            if (!result.IsOverflowing && size <= availableWidth && room >= LayoutUnit.Zero && hyphenSize > room)
            {
                // Only the hyphen does not fit.
                availableWidth -= hyphenSize;
                SubtractHyphen();
                continue;
            }

            size = part.InlineSize;
            break;
        }

        part.End = result.BreakPosition;
        part.HasOnlyHangingSpaces = result.HasOnlySpaces;
        part.HasOnlyDirectionlessSpaces = result.HasOnlySpaces;
        part.Shape = result.Shape;
        if (part.End < item.End)
        {
            part.CanBreakAfter = true;
            _trailingSpace = _finder.Mode is WordBreakMode.BreakCharacter
                ? TrailingSpaceState.Unknown
                : TrailingSpaceState.None;
        }
        else
        {
            part.CanBreakAfter = CanBreakAfter(item);
            _trailingSpace = TrailingSpaceState.Unknown;
        }

        part.CanBreakInside = !result.IsOverflowing;
        return size <= widthWithHyphen;
    }

    private TextBreaker CreateTextBreaker(InlineItem item, ShapedText shape)
    {
        var wrappedLineStart = _line.Start.Text > 0 && !_isAfterForcedBreak
            ? _line.Start.Text
            : -1;
        // Only one of these objects exists at a time, so they can share the function.
        _brokenItem = item;
        _reshape ??= Reshape;
        return new TextBreaker(
            shape,
            _text,
            _finder,
            _hyphenator,
            _reshape,
            item.Style.Font.TextSpacingTrim,
            wrappedLineStart,
            !NeedsExactEnd(item),
            _canBreakWords && !_breaksWords);
    }

    private ShapedText Reshape(int start, int end, LineEdges edges)
    {
        return Reshape(_brokenItem!, start, end, edges);
    }

    private ShapedText Reshape(InlineItem item, int start, int end, LineEdges edges)
    {
        // The base text of a ruby column starts with the style of the block, whatever the style of
        // its own is.
        var letterSpacing = item.Style == _style
            ? _letterSpacing
            : LetterSpacing.Create(item.Style);
        return letterSpacing.Apply(_content.Fonts.Shape(_text, start, end, item.Style, item.IsRightToLeft, edges), _text, false);
    }

    // A faster way for a text that does not need its exact end.
    private bool BreakAtPreviousOpportunity(LinePart part)
    {
        var position = _finder.FindPrevious(part.End - 1, part.Start);
        if (position <= part.Start)
        {
            return false;
        }

        part.End = position;
        part.Shape = part.Item.Shape!.Slice(part.Start, position);
        part.InlineSize = part.Shape.SnappedWidth.ClampNegativeToZero();
        part.CanBreakAfter = true;
        if (_trailingSpacePart == part)
        {
            _trailingSpacePart = null;
        }

        return true;
    }

    // Finds the longest word, and does not create a line for each one. Returns false if this is not
    // possible.
    private bool MeasureWords(LinePart part, InlineItem item, ShapedText shape)
    {
        var start = part.Start;
        var end = item.End;
        if (_line.TextIndent < LayoutUnit.Zero || _position < _line.TextIndent)
        {
            return false;
        }

        // The first word belongs to the word before it, so it is not possible to put all words in
        // one part.
        var isFirstWord = !_line.TextIndent.IsZero || _position != _line.TextIndent;
        if (isFirstWord)
        {
            end = start + 1;
        }

        var savedStart = _finder.Start;
        var size = LayoutUnit.Zero;
        var next = 0;
        var visibleEnd = 0;
        var canBreakAfter = false;
        while (start < end)
        {
            _finder.Start = start;
            next = _finder.FindNext(start + 1, Math.Min(item.End + 1, _text.Length));
            canBreakAfter = next <= item.End;
            if (!canBreakAfter)
            {
                if (start != part.Start && _text[next - 1] != '\n')
                {
                    // The last word continues in the next item, so it is a part of its own.
                    next = start;
                    canBreakAfter = true;
                    break;
                }

                next = item.End;
            }

            visibleEnd = next;
            while (!item.Style.BreaksSpaces && visibleEnd > start && IsSpace(_text[visibleEnd - 1]))
            {
                visibleEnd--;
            }

            if (visibleEnd > start)
            {
                var hasHyphen = canBreakAfter && _text[visibleEnd - 1] == SoftHyphen;
                var places = _hyphenator?.FindAll(_text.AsSpan(start..visibleEnd));
                if (places is { Count: > 0 } && isFirstWord)
                {
                    next = start + places[^1];
                    visibleEnd = next;
                    places = null;
                    hasHyphen = true;
                    canBreakAfter = true;
                }

                size = LayoutUnit.Max(size, MeasureWord(part, item, shape, start, visibleEnd, places, hasHyphen));
            }

            start = next;
        }

        _finder.Start = savedStart;
        var hasSpace = visibleEnd != next;
        if (item.Style.CollapsesSpaces)
        {
            part.End = visibleEnd;
            _trailingSpace = hasSpace
                ? TrailingSpaceState.Collapsed
                : TrailingSpaceState.None;
        }
        else
        {
            part.End = next;
            _trailingSpace = hasSpace
                ? TrailingSpaceState.Preserved
                : TrailingSpaceState.None;
        }

        part.InlineSize = size;
        _position += size;
        part.CanBreakAfter = canBreakAfter;
        _state = canBreakAfter
            ? LineState.Trailing
            : LineState.Overflow;
        if (next >= item.End)
        {
            MoveAfter(item);
        }
        else
        {
            _current = new InlinePosition(_current.Item, next);
        }

        return true;
    }

    // The width of the longest part of a word. The places are where it can break, from the end to
    // the start.
    private LayoutUnit MeasureWord(LinePart part, InlineItem item, ShapedText shape, int start, int end, List<int>? places, bool hasHyphen)
    {
        var placeCount = places?.Count ?? 0;
        if (hasHyphen || placeCount > 0)
        {
            part.Hyphen ??= _content.CreateHyphen(item.Style);
        }

        var size = LayoutUnit.Zero;
        var partEnd = end;
        for (var i = 0; i <= placeCount; i++)
        {
            var partStart = i < placeCount
                ? start + places![i]
                : start;
            var partSize = shape.GetWidth(partStart, partEnd);
            if (hasHyphen)
            {
                partSize += part.Hyphen!.InlineSize;
            }

            size = LayoutUnit.Max(size, partSize);
            partEnd = partStart;
            hasHyphen = true;
        }

        return size;
    }

    // Whether the exact width of the last letters matters: their form can depend on the text that
    // continues in the next line.
    private bool NeedsExactEnd(InlineItem item)
    {
        return _line.NeedsExactEnd || item.Style.HasBoxDecoration || !item.Style.Text.Decorations.IsEmpty;
    }

    private bool CanBreakAfter(InlineItem item)
    {
        if (item.Kind is not InlineItemKind.Text)
        {
            return _finder.IsBreakable(item.End);
        }

        if (_content.HasRuby && CountRubyControls(item) is > 0 and var controlCount)
        {
            return CanBreakBeforeRubyControls(item, controlCount);
        }

        // A box allows a break before it. An image that has to stay on the line has another
        // character in the text.
        if (GetCharacter(item.End) != InlineItemsBuilder.ObjectReplacement || FindAtomicAfter(item) is not { } atomicItem)
        {
            return _finder.IsBreakable(item.End);
        }

        return atomicItem.Node is not LayoutBlock { IsCombinedText: true } combinedText
            || IsBreakable(_text[item.Start..item.End], combinedText.InlineContent.Text);
    }

    private InlineItem? FindAtomicAfter(InlineItem item)
    {
        for (var i = item.Index + 1; i < _items.Count; i++)
        {
            if (_items[i].Kind is InlineItemKind.Atomic)
            {
                return _items[i];
            }

            if (_items[i].End > item.End)
            {
                return null;
            }
        }

        return null;
    }

    private bool IsAllSpaces(int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (!IsSpace(_text[i]))
            {
                return false;
            }
        }

        return true;
    }

    private LayoutUnit AddHyphen(int index)
    {
        var part = _line.Parts[index];
        _hyphenatedPart = index;
        _hasHyphens = true;
        part.Hyphen ??= _content.CreateHyphen(part.Item.Style);
        part.InlineSize += part.Hyphen.InlineSize;
        return part.Hyphen.InlineSize;
    }

    private LayoutUnit SubtractHyphen()
    {
        var part = _line.Parts[_hyphenatedPart!.Value];
        part.InlineSize -= part.Hyphen!.InlineSize;
        _hyphenatedPart = null;
        return part.Hyphen.InlineSize;
    }

    // The word continues on the same line after all.
    private void RemoveHyphen()
    {
        if (_hyphenatedPart is not null)
        {
            _position -= SubtractHyphen();
        }
    }

    // After the line became shorter, a hyphen that was removed can be at the end again.
    private void RestoreHyphen()
    {
        for (var i = _line.Parts.Count - 1; i >= 0; i--)
        {
            if (_line.Parts[i].Hyphen is not null)
            {
                AddHyphen(i);
                return;
            }

            if (_line.Parts[i].Item.Kind is InlineItemKind.Text or InlineItemKind.Atomic)
            {
                return;
            }
        }
    }

    private void HandleControl(InlineItem item)
    {
        if (item.IsForcedBreak)
        {
            HandleForcedBreak(item);
            return;
        }

        switch (_text[item.Start])
        {
            case '\t':
                var stops = TabStops.Create(_content.Block, item.Style);
                var shape = ShapedText.CreateTabs(
                    item.Start,
                    item.End,
                    item.IsRightToLeft,
                    stops.GetWidth(_position + ComputeFloatOffset() + _tabOffset),
                    stops.Width);
                HandleText(item, shape);
                break;
            case ZeroWidthSpace:
                var part = AddItem(item);
                part.CreatesLine |= !item.IsGeneratedBreak;
                part.CanBreakAfter = true;
                MoveAfter(item);
                break;
            case '\r':
            case '\f':
                HandleEmptyText(item);
                break;
            default:
                throw new InvalidOperationException("The control character is not defined.");
        }
    }

    // Tabs relate to the edge of the block, but the line can start beside a floating box.
    private LayoutUnit ComputeFloatOffset()
    {
        if (IsMeasuring)
        {
            return LayoutUnit.Zero;
        }

        var blockLeft = _space.FlowOffset.Line;
        var blockRight = blockLeft + _space.AvailableSize.Inline;
        var offset = _line.IsRightToLeft
            ? blockRight - _opportunity.Right
            : _opportunity.Left - blockLeft;
        return offset.ClampNegativeToZero();
    }

    // The item is null for a block that starts a line of its own.
    private void HandleForcedBreak(InlineItem? item)
    {
        if (HandleOverflowIfNecessary())
        {
            return;
        }

        if (item is not null)
        {
            if (_line.Parts.Count > 0
                && item.Node is LayoutText { Kind: LayoutTextKind.LineBreak }
                && ExclusionSpace.NeedsClearancePastPage(item.Style.GetClearSides(_space.Direction.IsRightToLeft)))
            {
                // The break waits for the page where the floating box ends. The text before it does
                // not have to.
                _state = LineState.Done;
                return;
            }

            var part = AddItem(item);
            part.CreatesLine = true;
            part.HasOnlyHangingSpaces = true;
            part.HasOnlyDirectionlessSpaces = true;
            part.CanBreakAfter = true;
            MoveAfter(item);

            // End tags after the break still belong to this line, because the next one would
            // otherwise start with an empty box.
            while (!IsAtEnd)
            {
                var next = CurrentItem;
                if (next.Kind is InlineItemKind.CloseTag)
                {
                    HandleCloseTag(next);
                }
                else if (next.Kind is InlineItemKind.Text && next.Length == 0)
                {
                    HandleEmptyText(next);
                }
                else
                {
                    break;
                }
            }
        }

        RemoveHyphen();
        _hasForcedBreak = true;
        _line.HasForcedBreak = true;
        _line.IsLastLine = true;
        _state = LineState.Done;
    }

    private void HandleBidiControl(InlineItem item)
    {
        var parts = _line.Parts;
        if (_text[item.Start] is EndOfIsolate or EndOfEmbedding)
        {
            var part = AddItem(item);
            if (parts.Count >= 2)
            {
                if (parts[^2].CanBreakAfter)
                {
                    parts[^2].CanBreakAfter = false;
                    part.CanBreakAfter = true;
                }
                else
                {
                    part.CanBreakAfter = _wraps && _finder.IsBreakable(part.End);
                }
            }
        }
        else if (_state is LineState.Trailing && CanBreakAfterLastPart)
        {
            MoveAfter(item);
            _state = LineState.Done;
            return;
        }
        else
        {
            var hasParts = parts.Count > 0;
            var part = AddItem(item);
            part.CanBreakAfter = hasParts && _wraps && _finder.IsBreakable(part.End);
        }

        MoveAfter(item);
    }
}
