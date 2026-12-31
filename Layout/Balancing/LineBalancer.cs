// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Balancing;

// Decides about the ends of the lines in a block with "text-wrap: balance" or "text-wrap: pretty".
// The former is for headings: all lines have about the same length. The latter only avoids a single
// word in the last line, and looks at the last lines of each paragraph.
internal sealed class LineBalancer
{
    // Longer texts would need too much time. They have the usual lines.
    public const int MaximumBalancedLineCount = 6;
    private const int MaximumPrettyLineCount = 4;

    private readonly InlineContent _content;
    private readonly bool _isBalanced;

    // Whether the scores can decide about the lines, or else only the width of the whole paragraph.
    private readonly bool _allowsScores;
    private readonly bool _allowsWidth;

    // The usual lines from the next one on
    private readonly List<LineInfo> _lines = [];

    // The best ends of the lines from the given start on. The list is empty if the usual lines are
    // good enough.
    private readonly List<LineEnd> _ends = [];
    private InlinePosition _endsStart;

    // The width of all lines in the block, or null
    private LayoutUnit? _width;

    // Whether the rest of the paragraph has its usual lines, because there is not anything to
    // improve.
    private bool _isSuspended;

    // Whether the line that is in progress changed this state.
    private bool _isPrepared;

    private int MaximumLineCount => _isBalanced
        ? MaximumBalancedLineCount
        : MaximumPrettyLineCount;

    private LineBalancer(InlineContent content, bool isBalanced)
    {
        _content = content;
        _isBalanced = isBalanced;

        // The width of a tab depends on the text before it, and the first line possibly has another
        // font than the others.
        _allowsScores = content is { HasInitialLetter: false, HasRuby: false, FirstLine: null }
            && !content.Items.Exists(item => item.Kind is InlineItemKind.Control && content.Text[item.Start] == '\t');
        _allowsWidth = !content.HasInitialLetter
            && !content.Items.Exists(static item => item.IsForcedBreak || item.Kind is InlineItemKind.BlockInInline or InlineItemKind.Float);
    }

    // Returns null if the block has the usual lines.
    public static LineBalancer? Create(InlineContent content)
    {
        return content.Block.Style.Text.TextWrapStyle switch
        {
            CssValueKeyword.Balance => new LineBalancer(content, true),
            CssValueKeyword.Pretty => new LineBalancer(content, false),
            _ => null,
        };
    }

    // Looks ahead from the start of a line. The areas from the given one on are where the line can
    // be.
    public void Prepare(
        ConstraintSpace space,
        List<FreeArea> areas,
        int areaIndex,
        LineOpportunity opportunity,
        LeadingFloats leadingFloats,
        LineContinuation? start,
        ExclusionSpace exclusionSpace)
    {
        var position = start?.Position ?? default;
        if (_isPrepared || (_isBalanced && start is null) || (_ends.Count > 0 && FindEnd(position) is null))
        {
            Reset();
        }

        if (_lines.Count > 0 && (leadingFloats.Floats.Count > 0 || areaIndex > 0 || _lines[0].Start != position))
        {
            _lines.Clear();
        }

        // The whole block is balanced at once.
        if (_isBalanced && start is not null)
        {
            return;
        }

        _isPrepared = true;
        if (_allowsScores && !_isSuspended && _ends.Count == 0 && ParagraphWidths.Create(_content, areas, areaIndex, start) is { } widths)
        {
            FindEnds(space, widths, leadingFloats, start, exclusionSpace);
        }

        if (_isBalanced && _ends.Count == 0 && _allowsWidth && areaIndex == areas.Count - 1 && opportunity.AvailableSize > LayoutUnit.Zero)
        {
            _width = BalancedWidth.Find(_content, space, opportunity.AvailableSize);
            if (_width is not null)
            {
                _lines.Clear();
            }
        }
    }

    // The line at the given start, if it is known already. The next line follows it in the list
    // then.
    public LineInfo? DequeueLine(LineContinuation? start)
    {
        if (_lines.Count == 0)
        {
            return null;
        }

        var line = _lines[0];
        if (line.Start != (start?.Position ?? default))
        {
            _lines.Clear();
            return null;
        }

        _lines.RemoveAt(0);
        return line;
    }

    // Passes the end of the line to the object that breaks it.
    public void SetEnd(LineBreaker breaker, LineContinuation? start)
    {
        if (_width is { } width)
        {
            breaker.LimitWidth(width);
        }
        else if (FindEnd(start?.Position ?? default) is { } end)
        {
            breaker.SetEnd(end);
        }
    }

    // The line has its place now, and the next one can follow.
    public void FinishLine(LineInfo line)
    {
        _isPrepared = false;
        if (IsParagraphEnd(line))
        {
            _isSuspended = false;
            _ends.Clear();
        }
    }

    // Removes the results for a line that has to be laid out again.
    public void CancelLine()
    {
        if (_isPrepared)
        {
            Reset();
        }
    }

    private static bool IsParagraphEnd(LineInfo line)
    {
        return line.IsLastLine || line.HasForcedBreak;
    }

    // Whether the usual lines have an obvious flaw: a single short word in the last one, or two
    // lines with hyphens before it.
    private static bool HasFlaw(List<LineInfo> lines, LineBreaker breaker)
    {
        const int ShortLineFactor = 3;
        var lastLine = lines[^1];
        if (lastLine.Width < lastLine.AvailableWidth / ShortLineFactor && !breaker.CanBreakInside(lastLine))
        {
            return true;
        }

        const int MinimumLineCount = 3;
        return lines.Count >= MinimumLineCount && IsHyphenated(lines[^2]) && IsHyphenated(lines[^3]);
    }

    private static bool IsHyphenated(LineInfo line)
    {
        return line.Parts.Exists(static part => part.IsHyphenated);
    }

    private void Reset()
    {
        _lines.Clear();
        _ends.Clear();
        _width = null;
        _isSuspended = false;
        _isPrepared = false;
    }

    // Finds the end of the line that starts at the given place. The line before can end after the
    // last character of an item, which is the same place as the start of the next item.
    private LineEnd? FindEnd(InlinePosition start)
    {
        LineEnd? result = null;
        var lineStart = _endsStart;
        foreach (var end in _ends)
        {
            if (lineStart.Text == start.Text && lineStart.Item <= start.Item)
            {
                result = end;
            }

            lineStart = end.Next;
        }

        return result;
    }

    private void FindEnds(ConstraintSpace space, ParagraphWidths widths, LeadingFloats leadingFloats, LineContinuation? start, ExclusionSpace exclusionSpace)
    {
        if (CreateLines(space, widths, leadingFloats, start, exclusionSpace) is not { } breaker || _lines.Count <= 1)
        {
            return;
        }

        if (!_isBalanced && !HasFlaw(_lines, breaker))
        {
            return;
        }

        var ends = new LineOptimizer(_content, widths, _lines[0].TextIndent, _isBalanced).FindEnds(_lines, breaker);
        if (ends is null || LeavesFloats(_lines[0], leadingFloats, widths, ends[0]))
        {
            return;
        }

        _ends.AddRange(ends);
        _endsStart = _lines[0].Start;

        // The usual lines are still right up to the first one with another end.
        for (var i = 0; i < ends.Count; i++)
        {
            if (_lines[i].EndPosition != ends[i].Next)
            {
                _lines.RemoveRange(i, _lines.Count - i);
                break;
            }
        }
    }

    // Creates the usual lines up to the end of the paragraph. The result is the object for the last
    // of them, or null if the end is too far away, or if the content is not suitable.
    private LineBreaker? CreateLines(ConstraintSpace space, ParagraphWidths widths, LeadingFloats leadingFloats, LineContinuation? start, ExclusionSpace exclusionSpace)
    {
        var next = _lines.Count > 0
            ? _lines[^1].Next
            : start;
        while (true)
        {
            var index = _lines.Count;
            var floats = index == 0
                ? leadingFloats
                : LeadingFloats.None;
            var opportunity = new LineOpportunity(widths.GetWidth(index));
            var breaker = new LineBreaker(_content, LineBreakMode.Content, space, opportunity, floats, next, exclusionSpace);
            var line = breaker.NextLine();
            _lines.Add(line);
            var isEnd = IsParagraphEnd(line);
            var isEmptyBesideFloats = index == 0 && line.IsEmpty && !isEnd && (leadingFloats.Floats.Count > 0 || widths.HasFloats);
            if (breaker.HasUnusedLeadingFloats || isEmptyBesideFloats)
            {
                // The next line then finds other areas.
                _lines.Clear();
                return null;
            }

            if (line.BlockInInline is { Status: not LayoutStatus.Success } || !breaker.AllowsScores)
            {
                _isSuspended = true;
                return null;
            }

            if (isEnd || _lines.Count == space.RemainingLines)
            {
                _isSuspended = true;
                return breaker;
            }

            if (_lines.Count >= MaximumLineCount)
            {
                return null;
            }

            next = line.Next;
        }
    }

    // Whether the first line would not have any content beside the floating boxes at its start, or
    // not even all of these boxes.
    private static bool LeavesFloats(LineInfo line, LeadingFloats leadingFloats, ParagraphWidths widths, LineEnd end)
    {
        if (leadingFloats.Floats.Count == 0 && !widths.HasFloats)
        {
            return false;
        }

        if (leadingFloats.Floats.Count > 0 && end.Next.Item <= leadingFloats.LastItem)
        {
            return true;
        }

        if (end.Next == line.EndPosition)
        {
            return false;
        }

        if (end.Next.Text == 0)
        {
            return true;
        }

        if (line.Parts.Find(static part => part.CreatesLine) is not { } part)
        {
            return false;
        }

        return part.Item.Length == 0
            ? end.Next.Item <= part.Item.Index
            : part.StartPosition.IsAtOrAfter(end.Next);
    }
}
