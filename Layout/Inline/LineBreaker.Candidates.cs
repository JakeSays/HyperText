// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Balancing;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Finds all places where the lines of a paragraph can end, for "text-wrap: balance" and "text-wrap:
// pretty", and ends a line at such a place.
internal sealed partial class LineBreaker
{
    // Where the line has to end, whatever its width is, or null
    private LineEnd? _end;

    // Replaces the available width if it is not null.
    private LayoutUnit? _widthLimit;

    // Whether the line only has content whose possible line ends are known in advance.
    public bool AllowsScores { get; private set; } = true;

    // Whether another width leads to a line that is only shorter or longer.
    public bool AllowsBalancing { get; private set; } = true;

    // Whether the line ended before all floating boxes at its start had their place.
    public bool HasUnusedLeadingFloats => _leadingFloatIndex < _leadingFloats.Floats.Count;

    // Ends the next line at the given place.
    public void SetEnd(LineEnd end)
    {
        _end = end;
        LimitWidth(LayoutUnit.NearlyMaximum);
    }

    // Reduces the available width of the next line. Its content still aligns with the original one.
    public void LimitWidth(LayoutUnit width)
    {
        _widthLimit = width;
        UpdateAvailableWidth();
    }

    // Whether a finished line could also end earlier.
    public bool CanBreakInside(LineInfo line)
    {
        var parts = line.Parts;
        for (var i = 0; i < parts.Count - 1; i++)
        {
            if (parts[i].CanBreakAfter && parts.FindIndex(i + 1, static part => part.Item.Kind is not InlineItemKind.Float and not InlineItemKind.Absolute) >= 0)
            {
                return true;
            }
        }

        return parts.Exists(CanBreakInside);
    }

    // Adds every possible line end in a text. The text also contains the spaces at the end of the
    // line, which are not in the part.
    public void FindCandidates(LinePart part, LineInfo line, LineEndCandidates candidates)
    {
        var item = part.Item;
        if (item.Length == 0)
        {
            candidates.AddSpaces(!part.CanBreakAfter && candidates.IsWithinWord, new InlinePosition(item.Index, item.End), candidates.Position);
            candidates.SetLast(item, item.End);
            return;
        }

        var shape = item.Shape!;
        var start = part.Start;
        var end = int.Max(part.End, int.Min(item.End, line.EndText));
        var isFirst = candidates.LastItem is null;
        if (!isFirst)
        {
            if (candidates.LastEnd >= end)
            {
                return;
            }

            start = int.Max(candidates.LastEnd, item.Start);
        }

        var origin = candidates.Position - GetDistance(shape, start);
        if (!isFirst && IsSpace(_text[start]))
        {
            while (start < end && IsSpace(_text[start]))
            {
                start++;
            }

            var next = new InlinePosition(item.Index, start);
            if (start == end)
            {
                candidates.AddSpaces(!part.CanBreakAfter, next, origin + GetDistance(shape, start));
                candidates.SetLast(item, end);
                return;
            }

            candidates.AddSpaces(!_wraps, next, origin + GetDistance(shape, start));
        }

        candidates.SetLast(item, end);
        if (start < _finder.Start)
        {
            _finder.Start = start;
        }

        SetStyle(item.Style);
        while (start < end)
        {
            start = FindCandidate(part, start, end, origin, candidates);
        }
    }

    // The distance between the start of a text and a character
    private static float GetDistance(ShapedText shape, int character)
    {
        var position = shape.GetPosition(character).ToSingle();
        return shape.IsRightToLeft
            ? -position
            : position;
    }

    private bool CanBreakInside(LinePart part)
    {
        if (part.Item.Kind is not InlineItemKind.Text || !part.CanBreakInside || part.Length == 0)
        {
            return false;
        }

        SetStyle(part.Item.Style);
        if (!_wraps)
        {
            return false;
        }

        if (part.Start < _finder.Start)
        {
            _finder.Start = part.Start;
        }

        return _finder.FindNext(part.Start + 1, part.End) < part.End;
    }

    // Adds the end of the word that starts at the given character, and all places where the word
    // can break. The result is the start of the next word.
    private int FindCandidate(LinePart part, int start, int end, float origin, LineEndCandidates candidates)
    {
        var item = part.Item;
        var shape = item.Shape!;
        var next = _wraps
            ? _finder.FindNext(start + 1, int.Min(end + 1, _text.Length))
            : end + 1;
        if (next > end && part.CanBreakAfter)
        {
            next = end;
        }

        if (next > end)
        {
            // The word continues in the next item.
            var itemEnd = new InlinePosition(item.Index, end);
            var itemPosition = origin + GetDistance(shape, end);
            candidates.Add(true, new LineEnd(itemEnd, itemEnd, false), itemPosition, itemPosition);
            return end;
        }

        var isWithinWord = next == end && !part.CanBreakAfter;
        var visibleEnd = next;
        while (visibleEnd > start && IsSpace(_text[visibleEnd - 1]))
        {
            visibleEnd--;
        }

        if (visibleEnd > start)
        {
            AddHyphenatedCandidates(part, start, visibleEnd, origin, candidates);
        }

        // The last letters can have another form if the line ends after them.
        var safeEnd = isWithinWord
            ? visibleEnd
            : int.Max(shape.FindPreviousSafeBreak(visibleEnd), start);
        var endPosition = origin + GetDistance(shape, safeEnd);
        if (safeEnd < visibleEnd)
        {
            endPosition += Reshape(item, safeEnd, visibleEnd, LineEdges.None).Width;
        }

        var isHyphenated = visibleEnd == part.End
            ? part.IsHyphenated
            : visibleEnd > start && _text[visibleEnd - 1] == SoftHyphen && !isWithinWord;
        var penalty = 0f;
        if (isHyphenated)
        {
            endPosition += GetHyphenAdvance(part);
            penalty = candidates.HyphenPenalty;
        }

        var lineEnd = new LineEnd(new InlinePosition(item.Index, next), new InlinePosition(item.Index, visibleEnd), isHyphenated);
        candidates.Add(isWithinWord, lineEnd, origin + GetDistance(shape, next), endPosition, penalty);
        return next;
    }

    private void AddHyphenatedCandidates(LinePart part, int start, int end, float origin, LineEndCandidates candidates)
    {
        if (_hyphenator?.FindAll(_text.AsSpan(start..end)) is not { Count: > 0 } places)
        {
            return;
        }

        // The last place is the first one in the list.
        var hyphenAdvance = GetHyphenAdvance(part);
        for (var i = places.Count - 1; i >= 0; i--)
        {
            var character = start + places[i];
            var place = new InlinePosition(part.Item.Index, character);
            var position = origin + GetDistance(part.Item.Shape!, character);
            candidates.Add(false, new LineEnd(place, place, true), position, position + hyphenAdvance, candidates.HyphenPenalty);
        }
    }

    // As in Chrome, the hyphen makes a line from right to left shorter.
    private float GetHyphenAdvance(LinePart part)
    {
        var advance = (part.Hyphen ?? _content.CreateHyphen(part.Item.Style)).InlineSize.ToSingle();
        return part.Item.IsRightToLeft
            ? -advance
            : advance;
    }

    // Adds text up to the end of the line, or up to the end of the item if the line goes on after
    // it.
    private void HandleTextUpTo(LineEnd end, LinePart part, InlineItem item, ShapedText shape)
    {
        var isLastPart = item.Index >= end.VisibleEnd.Item;
        if (isLastPart)
        {
            part.End = int.Clamp(end.VisibleEnd.Text, part.Start, item.End);
        }

        if (part.Length > 0)
        {
            part.Shape = CreateTextBreaker(item, shape).ShapeLine(part.Start, part.End);
            part.InlineSize = part.Shape.SnappedWidth.ClampNegativeToZero();
            if (end.IsHyphenated)
            {
                AddHyphen(_line.Parts.IndexOf(part));
            }
        }

        part.CanBreakAfter = true;
        _trailingSpace = TrailingSpaceState.None;
        _position += part.InlineSize;
        MoveAfter(part);
        if (part.End < item.End)
        {
            HandleTrailingSpaces(item, shape);
        }
        else if (isLastPart)
        {
            _state = LineState.Trailing;
        }
    }
}
