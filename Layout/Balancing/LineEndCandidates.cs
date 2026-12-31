// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Balancing;

// Collects all possible ends of lines in a paragraph. Its lines were already created once, each one
// as full as possible.
internal sealed class LineEndCandidates
{
    private readonly List<LineEndCandidate> _candidates = [];

    public float HyphenPenalty { get; }

    // The number of the candidates. The first one is the start of the paragraph, and the last one
    // is its end.
    public int Count => _candidates.Count;

    public LineEndCandidate this[int index] => _candidates[index];

    // The distance of the current place from the start of the paragraph
    public float Position { get; private set; }

    // Whether the last candidate is only the end of an item within a word. The next one replaces
    // it.
    public bool IsWithinWord { get; private set; }

    // The last item with text or a box, and the end of its text so far
    public InlineItem? LastItem { get; private set; }

    public int LastEnd { get; private set; }

    public LineEndCandidates(float hyphenPenalty)
    {
        HyphenPenalty = hyphenPenalty;
    }

    // Returns false if this is not possible.
    public bool AddLines(List<LineInfo> lines, LineBreaker breaker)
    {
        if (lines[0].Parts.Count == 0)
        {
            return false;
        }

        var start = lines[0].Parts[0].StartPosition;
        _candidates.Add(new LineEndCandidate(new LineEnd(start, start, false), 0, 0));
        foreach (var line in lines)
        {
            if (!AddLine(line, breaker))
            {
                return false;
            }
        }

        return true;
    }

    public void Add(bool isWithinWord, LineEnd end, float nextPosition, float endPosition, float penalty = 0)
    {
        var candidate = new LineEndCandidate(end, nextPosition, endPosition, penalty);
        if (IsWithinWord)
        {
            _candidates[^1] = candidate;
        }
        else
        {
            _candidates.Add(candidate);
        }

        Position = nextPosition;
        IsWithinWord = isWithinWord;
    }

    // Spaces after the last candidate belong to it.
    public void AddSpaces(bool isWithinWord, InlinePosition next, float nextPosition)
    {
        var last = _candidates[^1];
        _candidates[^1] = new LineEndCandidate(new LineEnd(next, last.End.VisibleEnd, last.End.IsHyphenated), nextPosition, last.EndPosition, last.Penalty);
        Position = nextPosition;
        IsWithinWord = isWithinWord;
    }

    public void SetLast(InlineItem item, int end)
    {
        LastItem = item;
        LastEnd = end;
    }

    // An end that leaves a single word in the last line is much worse than all others.
    public void AddPenaltyBeforeLastWord(float penalty)
    {
        for (var i = _candidates.Count - 2; i >= 0; i--)
        {
            var candidate = _candidates[i];
            _candidates[i] = new LineEndCandidate(candidate.End, candidate.NextPosition, candidate.EndPosition, candidate.Penalty + penalty);
            if (!candidate.End.IsHyphenated)
            {
                break;
            }
        }
    }

    private bool AddLine(LineInfo line, LineBreaker breaker)
    {
        if (line.Parts.FindLast(static part => part.Item.Kind is not InlineItemKind.Absolute) is { } lastPart)
        {
            lastPart.CanBreakAfter = true;
        }

        foreach (var part in line.Parts)
        {
            // The positions have to increase, which negative margins would prevent.
            if (part.InlineSize < LayoutUnit.Zero)
            {
                return false;
            }

            AddPart(part, line, breaker);
        }

        return true;
    }

    private void AddPart(LinePart part, LineInfo line, LineBreaker breaker)
    {
        var item = part.Item;
        switch (item.Kind)
        {
            case InlineItemKind.Text:
                breaker.FindCandidates(part, line, this);
                break;
            case InlineItemKind.Control:
                AddSpaces(!part.CanBreakAfter, part.EndPosition, FindEnd(part));
                SetLast(item, part.End);
                break;
            case InlineItemKind.Absolute:
                break;
            case InlineItemKind.Atomic:
            case InlineItemKind.BidiControl:
            case InlineItemKind.BlockInInline:
            case InlineItemKind.CloseRubyColumn:
            case InlineItemKind.CloseTag:
            case InlineItemKind.Float:
            case InlineItemKind.InitialLetter:
            case InlineItemKind.ListMarker:
            case InlineItemKind.OpenRubyColumn:
            case InlineItemKind.OpenTag:
            case InlineItemKind.RubyPlaceholder:
                AddBox(part);
                break;
            default:
                throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
        }
    }

    private void AddBox(LinePart part)
    {
        var next = new InlinePosition(part.Item.Index + 1, part.End);
        var position = FindEnd(part);
        if (part.Item.Length == 0)
        {
            // Tags at the end of a line are like spaces in this regard.
            var last = _candidates[^1];
            Add(!part.CanBreakAfter, new LineEnd(next, last.End.VisibleEnd, false), position, last.EndPosition);
        }
        else
        {
            Add(!part.CanBreakAfter, new LineEnd(next, next, false), position, position);
        }

        SetLast(part.Item, part.End);
    }

    // The width of a box always counts from a whole number.
    private float FindEnd(LinePart part)
    {
        return (LayoutUnit.Ceiling(Position) + part.InlineSize).ToSingle();
    }
}
