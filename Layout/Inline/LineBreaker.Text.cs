// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Inline;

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
        var part = AddItem(item);
        part.CreatesLine = true;
        if (_wraps)
        {
            if (_mode is not LineBreakMode.MinimumSize || !MeasureWords(part, item, shape))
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

        // Without glyphs, the only way is to cut the word.
        if (part.Shape is null)
        {
            HandleOverflow();
            return;
        }

        if (part.HasOnlyHangingSpaces)
        {
            _state = LineState.Trailing;
            if (item.Style.PreservesSpaces && IsSpace(_text[part.End - 1]))
            {
                // The spaces are added again as such, without their width.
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

    // Finds the part of the text that fits. Returns false if the result is too wide. The second width also has room for a hyphen.
    private bool BreakText(LinePart part, InlineItem item, ShapedText shape, LayoutUnit availableWidth, LayoutUnit widthWithHyphen)
    {
        var wrappedLineStart = _line.Start.Text > 0 && !_isAfterForcedBreak
            ? _line.Start.Text
            : -1;
        var breaker = new TextBreaker(
            shape,
            _text,
            _finder,
            Reshape,
            wrappedLineStart,
            !NeedsExactEnd(item),
            _canBreakWords && !_breaksWords);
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
                // The text would fit without its hyphen.
                availableWidth -= hyphenSize;
                TakeHyphenAway();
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

        ShapedText Reshape(int start, int end)
        {
            return _letterSpacing.Apply(_content.Fonts.Shape(_text, start, end, item.Style, item.IsRightToLeft), _text, false);
        }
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

    // Finds the longest word without creating a line for each. Returns false if this is not possible.
    private bool MeasureWords(LinePart part, InlineItem item, ShapedText shape)
    {
        var start = part.Start;
        var end = item.End;
        if (_line.TextIndent < LayoutUnit.Zero || _position < _line.TextIndent)
        {
            return false;
        }

        // The first word belongs to the word before it, so it is not possible to put all words in one part.
        if (!_line.TextIndent.IsZero || _position != _line.TextIndent)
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
                var wordSize = shape.GetWidth(start, visibleEnd);
                if (canBreakAfter && _text[visibleEnd - 1] == SoftHyphen)
                {
                    part.Hyphen ??= _content.CreateHyphen(item.Style);
                    wordSize += part.Hyphen.InlineSize;
                }

                size = LayoutUnit.Max(size, wordSize);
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

    // Whether the exact width of the last letters matters: their form can depend on the text that continues in the next line.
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

        // A box allows a break before it. An image that has to stay on the line has another character in the text.
        return (GetCharacter(item.End) == InlineItemsBuilder.ObjectReplacement && IsBeforeAtomicItem(item))
            || _finder.IsBreakable(item.End);
    }

    private bool IsBeforeAtomicItem(InlineItem item)
    {
        for (var i = item.Index + 1; i < _items.Count; i++)
        {
            if (_items[i].Kind is InlineItemKind.Atomic)
            {
                return true;
            }

            if (_items[i].End > item.End)
            {
                return false;
            }
        }

        return false;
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

    private LayoutUnit TakeHyphenAway()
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
            _position -= TakeHyphenAway();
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
                var stops = TabStops.Create(_content.Block.Tree, _content.Block.Style, item.Style);
                var shape = ShapedText.CreateTabs(
                    item.Start,
                    item.End,
                    item.IsRightToLeft,
                    stops.GetWidth(_position + ComputeFloatOffset()),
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
            var part = AddItem(item);
            part.CreatesLine = true;
            part.HasOnlyHangingSpaces = true;
            part.HasOnlyDirectionlessSpaces = true;
            part.CanBreakAfter = true;
            MoveAfter(item);

            // End tags after the break still belong to this line, because the next one would otherwise start with an empty box.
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
