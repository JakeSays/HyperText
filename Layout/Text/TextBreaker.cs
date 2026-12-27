// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Text;

// Cuts a shaped text at the end of a line. The letters beside the cut can look different from those in the whole text, so they
// are shaped again.
internal readonly ref struct TextBreaker
{
    private const char SoftHyphen = '\u00AD';

    private readonly ShapedText _shape;
    private readonly string _text;
    private readonly LineBreakFinder _finder;

    // Shapes a range of characters.
    private readonly Func<int, int, ShapedText> _reshape;

    // The start of a line that is not the first one of its paragraph, or a negative number.
    private readonly int _wrappedLineStart;

    // Whether spaces at the end do not need to have their exact width.
    private readonly bool _keepsEndAtSpace;

    // Whether to stop if nothing fits on the line, instead of a break at the next opportunity.
    private readonly bool _stopsAtOverflow;

    public TextBreaker(
        ShapedText shape,
        string text,
        LineBreakFinder finder,
        Func<int, int, ShapedText> reshape,
        int wrappedLineStart,
        bool keepsEndAtSpace,
        bool stopsAtOverflow)
    {
        _shape = shape;
        _text = text;
        _finder = finder;
        _reshape = reshape;
        _wrappedLineStart = wrappedLineStart;
        _keepsEndAtSpace = keepsEndAtSpace;
        _stopsAtOverflow = stopsAtOverflow;
    }

    public TextBreakResult Break(int start, LayoutUnit availableSpace)
    {
        var end = _shape.End;
        if (start == _shape.Start && availableSpace >= _shape.SnappedWidth && _shape.IsStartSafeToBreak)
        {
            return Finish(_shape, end, false);
        }

        // The start of the line up to the first safe position is shaped again.
        var startPosition = _shape.GetPosition(start);
        ShapedText? lineStart = null;
        var firstSafe = start == _wrappedLineStart
            ? _shape.FindNextSafeBreak(start)
            : start;
        if (firstSafe != start)
        {
            lineStart = _reshape(start, firstSafe);
            var oldWidth = Flip(_shape.GetPosition(firstSafe) - startPosition);
            var difference = oldWidth - lineStart.SnappedWidth;
            if (!difference.IsZero)
            {
                availableSpace = (availableSpace + difference).ClampNegativeToZero();
            }
        }

        var endPosition = startPosition + Flip(availableSpace);
        var candidate = _shape.FindCharacter(endPosition);
        if (candidate >= end)
        {
            return Finish(ShapeToEnd(start, lineStart, firstSafe), end, false);
        }

        // Find the break opportunity before the end of the space, or else the first one after it.
        candidate = Math.Max(candidate, start);
        var isOverflowing = false;
        Opportunity opportunity;
        if (!IsBreakableSpace(_text[candidate]) || _finder.BreaksAfterEverySpace)
        {
            opportunity = FindPrevious(candidate, start);
            isOverflowing = opportunity.Position <= start;
            if (isOverflowing)
            {
                if (_stopsAtOverflow)
                {
                    return new TextBreakResult(null, end, false, true, false);
                }

                opportunity = FindNext(Math.Max(candidate, start + 1), end);
            }
        }
        else
        {
            opportunity = FindNext(Math.Max(candidate, start + 1), end);
            if (opportunity.Position > candidate && !(opportunity.VisibleEnd <= candidate))
            {
                var previous = FindPrevious(candidate, start);
                if (previous.Position > start)
                {
                    opportunity = previous;
                }
                else
                {
                    isOverflowing = true;
                    if (_stopsAtOverflow)
                    {
                        return new TextBreakResult(null, end, false, true, false);
                    }
                }
            }

            // Only spaces are left, and they hang over the end of the line.
            if (opportunity.VisibleEnd <= start)
            {
                var spaceEnd = Math.Min(end, opportunity.Position);
                return new TextBreakResult(_shape.Slice(start, spaceEnd), spaceEnd, false, false, true);
            }
        }

        var reshapesEnd = true;
        if (opportunity.Position >= end)
        {
            if (isOverflowing)
            {
                return Finish(ShapeToEnd(start, lineStart, firstSafe), end, true);
            }

            var visibleEnd = end < opportunity.VisibleEnd
                ? null
                : opportunity.VisibleEnd;
            if (IsBreakableSpace(_text[end - 1]))
            {
                visibleEnd = FindVisibleEnd(end - 1);
            }

            opportunity = new Opportunity(end, visibleEnd);
            reshapesEnd = false;
        }

        if (_keepsEndAtSpace && reshapesEnd)
        {
            reshapesEnd = !IsBreakableSpace(_text[opportunity.Position - 1]);
        }

        opportunity = RemoveSpaces(opportunity, start);
        if (firstSafe >= opportunity.Position)
        {
            return Finish(_reshape(start, opportunity.Position), opportunity.Position, isOverflowing);
        }

        ShapedText? lineEnd = null;
        var lastSafe = opportunity.Position;
        while (reshapesEnd)
        {
            opportunity = RemoveSpaces(opportunity, start);
            lastSafe = _shape.FindPreviousSafeBreak(opportunity.Position);
            if (lastSafe == opportunity.Position)
            {
                break;
            }

            if (lastSafe < firstSafe)
            {
                lastSafe = start;
                lineStart = null;
            }

            lineEnd = _reshape(lastSafe, opportunity.Position);
            if (isOverflowing || lineEnd.Width <= Flip(endPosition - _shape.GetPosition(lastSafe)).ToSingle())
            {
                break;
            }

            // The end became wider. Try the opportunity before this one.
            lineEnd = null;
            opportunity = FindPrevious(opportunity.Position - 1, start);
            if (opportunity.Position > start)
            {
                continue;
            }

            isOverflowing = true;
            opportunity = FindPrevious(candidate, start);
            if (opportunity.Position <= start)
            {
                opportunity = FindNext(Math.Max(candidate, start + 1), end);
                if (opportunity.Position >= end)
                {
                    return Finish(ShapeToEnd(start, lineStart, firstSafe), end, true);
                }
            }
        }

        if (lineEnd is null)
        {
            lastSafe = opportunity.Position;
        }

        var result = lineStart;
        if (lastSafe > firstSafe)
        {
            var middle = _shape.Slice(firstSafe, lastSafe);
            result = result is null
                ? middle
                : ShapedText.Join(result, middle);
        }

        if (lineEnd is not null)
        {
            result = result is null
                ? lineEnd
                : ShapedText.Join(result, lineEnd);
        }

        return Finish(result!, opportunity.Position, isOverflowing);
    }

    private static bool IsBreakableSpace(char character)
    {
        return LineBreakFinder.IsBreakableSpace(character)
            || (character > '\u00FF' && char.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator && character != '\u202F');
    }

    private TextBreakResult Finish(ShapedText shape, int position, bool isOverflowing)
    {
        return new TextBreakResult(shape, position, _text[position - 1] == SoftHyphen, isOverflowing, false);
    }

    private ShapedText ShapeToEnd(int start, ShapedText? lineStart, int firstSafe)
    {
        var end = _shape.End;
        if (lineStart is null)
        {
            return _shape.Slice(start, end);
        }

        return firstSafe >= end
            ? lineStart
            : ShapedText.Join(lineStart, _shape.Slice(firstSafe, end));
    }

    private Opportunity FindPrevious(int position, int start)
    {
        return CreateOpportunity(_finder.FindPrevious(position, start), start);
    }

    private Opportunity FindNext(int position, int end)
    {
        return CreateOpportunity(_finder.FindNext(position, end), -1);
    }

    private Opportunity CreateOpportunity(int position, int start)
    {
        return position > 0 && position != start && IsBreakableSpace(_text[position - 1])
            ? new Opportunity(position, FindVisibleEnd(position - 1))
            : new Opportunity(position, null);
    }

    // The end of the text before the spaces
    private int FindVisibleEnd(int position)
    {
        while (position > 0 && IsBreakableSpace(_text[position - 1]))
        {
            position--;
        }

        return position;
    }

    // Spaces at the end of the line are not a part of the result, unless each of them can be the end.
    private Opportunity RemoveSpaces(Opportunity opportunity, int start)
    {
        return !_finder.BreaksAfterEverySpace && opportunity.VisibleEnd is { } visibleEnd
            ? new Opportunity(Math.Max(start + 1, visibleEnd), visibleEnd)
            : opportunity;
    }

    private LayoutUnit Flip(LayoutUnit distance)
    {
        return _shape.IsRightToLeft
            ? -distance
            : distance;
    }

    private readonly struct Opportunity
    {
        public int Position { get; }

        // The end of the text before the spaces at the end, or null if there are none.
        public int? VisibleEnd { get; }

        public Opportunity(int position, int? visibleEnd)
        {
            Position = position;
            VisibleEnd = visibleEnd;
        }
    }
}
