// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Hyphenation;

namespace HyperText.Layout.Text;

// Cuts a shaped text at the end of a line. The letters beside the cut can look different from those
// in the whole text, so they are shaped again.
internal readonly ref struct TextBreaker
{
    private const char SoftHyphen = '\u00AD';

    private readonly ShapedText _shape;
    private readonly string _text;
    private readonly LineBreakFinder _finder;

    // Finds breaks within words, or null if words do not break.
    private readonly Hyphenator? _hyphenator;

    // Shapes a range of characters.
    private readonly Func<int, int, LineEdges, ShapedText> _reshape;

    // The value of the property "text-spacing-trim"
    private readonly CssValueKeyword _spacingTrim;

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
        Hyphenator? hyphenator,
        Func<int, int, LineEdges, ShapedText> reshape,
        CssValueKeyword spacingTrim,
        int wrappedLineStart,
        bool keepsEndAtSpace,
        bool stopsAtOverflow)
    {
        _shape = shape;
        _text = text;
        _finder = finder;
        _hyphenator = hyphenator;
        _reshape = reshape;
        _spacingTrim = spacingTrim;
        _wrappedLineStart = wrappedLineStart;
        _keepsEndAtSpace = keepsEndAtSpace;
        _stopsAtOverflow = stopsAtOverflow;
    }

    public TextBreakResult Break(int start, LayoutUnit availableSpace)
    {
        var end = _shape.End;
        if (start == _shape.Start && availableSpace >= _shape.SnappedWidth && !TrimsLineStart(start) && _shape.IsStartSafeToBreak)
        {
            return Finish(_shape, end, false);
        }

        // The start of the line up to the first safe position is shaped again.
        var startPosition = _shape.GetPosition(start);
        ShapedText? lineStart = null;
        var firstSafe = FindFirstSafe(start, out var startEdges);
        if (firstSafe != start)
        {
            lineStart = _reshape(start, firstSafe, startEdges);
            var oldWidth = Flip(_shape.GetPosition(firstSafe) - startPosition);
            var difference = oldWidth - lineStart.SnappedWidth;
            if (!difference.IsZero)
            {
                availableSpace = (availableSpace + difference).ClampNegativeToZero();
            }
        }

        var endPosition = startPosition + Flip(availableSpace);
        var candidate = _shape.FindCharacter(endPosition);
        if (candidate < end && _shape.HasAutomaticSpacingBefore(candidate + 1))
        {
            // The character possibly fits if the space after it does not count.
            candidate = _shape.FindCharacterWithoutSpacing(candidate, endPosition);
        }

        ShapedText? lineEnd = null;
        var lastSafe = end;
        if (candidate < end
            && _spacingTrim is not CssValueKeyword.SpaceAll
            && AsianPunctuation.IsClose(_text[candidate])
            && _finder.IsBreakable(candidate + 1))
        {
            // The next character possibly fits if the empty half of its square disappears.
            lastSafe = _shape.FindPreviousSafeBreak(candidate);
            var endEdges = LineEdges.TrimsEnd;
            if (lastSafe < firstSafe)
            {
                lastSafe = start;
                if (firstSafe != start)
                {
                    endEdges |= startEdges;
                }
            }

            lineEnd = _reshape(lastSafe, candidate + 1, endEdges);
            var widthBefore = Flip(_shape.GetPosition(lastSafe) - startPosition);
            if (widthBefore.ToSingle() + lineEnd.Width <= availableSpace.ToSingle())
            {
                candidate++;
                if (endEdges.HasFlag(LineEdges.StartsLine))
                {
                    lineStart = null;
                }
            }
            else
            {
                lineEnd = null;
            }
        }

        if (candidate >= end)
        {
            var shape = lineEnd is null
                ? ShapeToEnd(start, lineStart, firstSafe)
                : Join(lineStart, firstSafe, lastSafe, lineEnd);
            return Finish(shape, end, false);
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

                opportunity = FindNext(Math.Max(candidate, start + 1), start, end);
            }
        }
        else
        {
            opportunity = FindNext(Math.Max(candidate, start + 1), start, end);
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

        var reshapesEnd = lineEnd is null;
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

            opportunity = new Opportunity(end, visibleEnd, opportunity.IsHyphenated);
            reshapesEnd = false;
        }

        if (_keepsEndAtSpace && reshapesEnd)
        {
            reshapesEnd = !IsBreakableSpace(_text[opportunity.Position - 1]);
        }

        opportunity = RemoveSpaces(opportunity, start);
        if (firstSafe >= opportunity.Position)
        {
            var line = lineEnd ?? _reshape(start, opportunity.Position, startEdges);
            return Finish(line, opportunity.Position, isOverflowing, opportunity.IsHyphenated);
        }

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

            lineEnd = _reshape(lastSafe, opportunity.Position, LineEdges.None);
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
                opportunity = FindNext(Math.Max(candidate, start + 1), start, end);
                if (opportunity.Position >= end)
                {
                    return Finish(ShapeToEnd(start, lineStart, firstSafe), end, true);
                }
            }
        }

        if (lineEnd is null)
        {
            lastSafe = opportunity.Position;
            if (_shape.HasAutomaticSpacingBefore(lastSafe))
            {
                lastSafe = _shape.FindPreviousSafeBreak(lastSafe - 1);
                lineEnd = _shape.SliceWithoutLastSpacing(lastSafe, opportunity.Position);
            }
        }

        return Finish(Join(lineStart, firstSafe, lastSafe, lineEnd), opportunity.Position, isOverflowing, opportunity.IsHyphenated);
    }

    // The glyphs of a line whose start and end are known already
    public ShapedText ShapeLine(int start, int end)
    {
        ShapedText? lineStart = null;
        var firstSafe = FindFirstSafe(start, out var startEdges);
        if (firstSafe != start)
        {
            if (firstSafe >= end)
            {
                return _reshape(start, end, startEdges);
            }

            lineStart = _reshape(start, firstSafe, startEdges);
        }

        if (_keepsEndAtSpace && IsBreakableSpace(_text[end - 1]))
        {
            return Join(lineStart, firstSafe, end, null);
        }

        var lastSafe = Math.Max(_shape.FindPreviousSafeBreak(end), firstSafe);
        var lineEnd = lastSafe == end
            ? null
            : _reshape(lastSafe, end, LineEdges.None);
        return Join(lineStart, firstSafe, lastSafe, lineEnd);
    }

    private static bool IsBreakableSpace(char character)
    {
        return LineBreakFinder.IsBreakableSpace(character)
            || (character > '\u00FF' && char.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator && character != '\u202F');
    }

    // Whether an opening bracket at the start of the line loses the empty half of its square.
    private bool TrimsLineStart(int start)
    {
        return start == _wrappedLineStart && _spacingTrim is CssValueKeyword.SpaceFirst or CssValueKeyword.TrimStart;
    }

    // The first character from the start of the line on that does not have to be shaped again
    private int FindFirstSafe(int start, out LineEdges edges)
    {
        edges = LineEdges.StartsLine;
        if (TrimsLineStart(start) && AsianPunctuation.IsOpen(_text[start]))
        {
            edges |= LineEdges.TrimsStart;
            return _shape.FindNextSafeBreak(start + 1);
        }

        return start == _wrappedLineStart
            ? _shape.FindNextSafeBreak(start)
            : start;
    }

    private TextBreakResult Finish(ShapedText shape, int position, bool isOverflowing, bool isHyphenated = false)
    {
        return new TextBreakResult(shape, position, isHyphenated || _text[position - 1] == SoftHyphen, isOverflowing, false);
    }

    // Puts the parts of a line together. Only the middle still has the original glyphs.
    private ShapedText Join(ShapedText? lineStart, int firstSafe, int lastSafe, ShapedText? lineEnd)
    {
        var result = lineStart;
        if (lastSafe > firstSafe)
        {
            var middle = _shape.Slice(firstSafe, lastSafe);
            result = result is null
                ? middle
                : ShapedText.Join(result, middle);
        }

        if (lineEnd is null)
        {
            return result!;
        }

        return result is null
            ? lineEnd
            : ShapedText.Join(result, lineEnd);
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
        return _hyphenator is null
            ? CreateOpportunity(_finder.FindPrevious(position, start), start)
            : Hyphenate(_hyphenator, position, start, true);
    }

    private Opportunity FindNext(int position, int start, int end)
    {
        return _hyphenator is null
            ? CreateOpportunity(_finder.FindNext(position, end), -1)
            : Hyphenate(_hyphenator, position, start, false);
    }

    // Finds a break in the word at the position, or else before or after the word.
    private Opportunity Hyphenate(Hyphenator hyphenator, int position, int start, bool isBackward)
    {
        var wordEnd = _finder.FindNext(position);
        if (wordEnd != position && IsBreakableSpace(_text[wordEnd - 1]))
        {
            wordEnd = Math.Max(position, FindVisibleEnd(wordEnd - 1));
        }

        if (wordEnd == position)
        {
            return new Opportunity(position, null);
        }

        var previousBreak = _finder.FindPrevious(position, start);
        var wordStart = previousBreak;
        while (wordStart < _text.Length && LineBreakFinder.IsBreakableSpace(_text[wordStart]))
        {
            wordStart++;
        }

        if (position >= wordStart && CanHyphenate(previousBreak, wordEnd, start))
        {
            var word = _text.AsSpan(wordStart..wordEnd);
            var length = isBackward
                ? hyphenator.FindPrevious(word, position - wordStart)
                : hyphenator.FindNext(word, position - wordStart);
            if (length > 0)
            {
                return new Opportunity(wordStart + length, null, true);
            }
        }

        var offset = isBackward
            ? previousBreak
            : wordEnd;
        return new Opportunity(offset, null);
    }

    // The last word of a paragraph should not be alone in its line, and a part of it even less. At
    // the start of a line, however, it would not fit otherwise.
    private bool CanHyphenate(int wordStart, int wordEnd, int lineStart)
    {
        return wordStart <= lineStart
            || !HasOnlySpaces(wordEnd, _text.Length)
            || HasOnlySpaces(0, wordStart);
    }

    private bool HasOnlySpaces(int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (!IsBreakableSpace(_text[i]))
            {
                return false;
            }
        }

        return true;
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

    // Spaces at the end of the line are not a part of the result, unless each of them can be the
    // end.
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

        // Whether the break is within a word, so that the line needs a hyphen.
        public bool IsHyphenated { get; }

        public Opportunity(int position, int? visibleEnd, bool isHyphenated = false)
        {
            Position = position;
            VisibleEnd = visibleEnd;
            IsHyphenated = isHyphenated;
        }
    }
}
