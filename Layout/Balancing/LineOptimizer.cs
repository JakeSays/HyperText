// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Balancing;

// Finds the best ends for the lines of a paragraph, similar to the algorithm of Donald Knuth for
// TeX. Every possible way to divide the text has a score, which depends on the free space in the
// lines, on hyphens, and on whether a single word is in the last line.
internal sealed class LineOptimizer
{
    private const float Infinity = float.MaxValue;
    private const float OverflowScore = 1e12f;
    private const float LastLineFactor = 4;
    private const float LastWordPenalty = 10000;

    private readonly ParagraphWidths _widths;
    private readonly bool _isBalanced;
    private readonly bool _isJustified;
    private readonly float _zoom;
    private readonly float _hyphenPenalty;
    private readonly float _linePenalty;
    private readonly LayoutUnit _indent;

    public LineOptimizer(InlineContent content, ParagraphWidths widths, LayoutUnit indent, bool isBalanced)
    {
        _widths = widths;
        _indent = indent;
        _isBalanced = isBalanced;
        var style = content.Block.Style;
        _zoom = style.EffectiveZoom;
        _isJustified = style.Text.TextAlign is CssValueKeyword.Justify;

        // These numbers are those of Android. In justified text, a hyphen is better than wide
        // spaces, and the number of lines does not matter.
        var area = widths.FullWidth.ClampNegativeToZero().ToSingle() * style.Font.FontSize / _zoom;
        if (_isJustified)
        {
            _hyphenPenalty = area / 2;
        }
        else
        {
            _hyphenPenalty = area * 2;
            _linePenalty = _hyphenPenalty * 2;
        }
    }

    // The lines are the usual ones, each as full as possible. Returns null if nothing else is
    // possible or better.
    public List<LineEnd>? FindEnds(List<LineInfo> lines, LineBreaker breaker)
    {
        var candidates = new LineEndCandidates(_hyphenPenalty);
        if (!candidates.AddLines(lines, breaker))
        {
            return null;
        }

        // With a single place for a break besides the start and the end, all lines are certain.
        const int MinimumCandidateCount = 5;
        if (candidates.Count < MinimumCandidateCount)
        {
            return null;
        }

        candidates.AddPenaltyBeforeLastWord(LastWordPenalty * _zoom);
        var scores = ComputeScores(candidates);
        var ends = new List<LineEnd>();
        for (var i = scores.Count - 1; i > 0; i = scores[i].Previous)
        {
            ends.Add(candidates[i].End);
        }

        // As in Chrome, the number of lines has to stay the same.
        if (ends.Count != lines.Count)
        {
            return null;
        }

        ends.Reverse();
        return ends;
    }

    // Finds the best start of a line for each candidate as its end. The score includes all lines
    // before.
    private List<LineScore> ComputeScores(LineEndCandidates candidates)
    {
        var scores = new List<LineScore>(candidates.Count) { new(0, 0, 0) };
        var firstStart = 0;
        for (var end = 1; end < candidates.Count; end++)
        {
            var candidate = candidates[end];
            var isLast = end == candidates.Count - 1;
            var best = Infinity;
            var bestStart = 0;
            var line = scores[firstStart].LineCount;
            var availableWidth = GetAvailableWidth(line);
            var startEdge = candidate.EndPosition - availableWidth.ToSingle();

            // The free space only becomes larger with each further start, so all later ones are
            // worse than this.
            var bestPossible = 0f;
            for (var start = firstStart; start < end; start++)
            {
                var startScore = scores[start];
                if (startScore.LineCount != line)
                {
                    line = startScore.LineCount;
                    var width = GetAvailableWidth(line);
                    if (width != availableWidth)
                    {
                        availableWidth = width;
                        startEdge = candidate.EndPosition - availableWidth.ToSingle();
                        bestPossible = 0;
                    }
                }

                if (startScore.Score + bestPossible >= best)
                {
                    continue;
                }

                var freeSpace = candidates[start].NextPosition - startEdge;
                var lineScore = ScoreLine(freeSpace, isLast, candidates[start].Penalty);
                if (freeSpace < 0)
                {
                    firstStart = start + 1;
                }
                else if (!isLast || _isBalanced)
                {
                    bestPossible = lineScore;
                }
                else
                {
                    bestPossible = 0;
                }

                var score = startScore.Score + lineScore;
                if (score <= best)
                {
                    best = score;
                    bestStart = start;
                }
            }

            scores.Add(new LineScore(best + candidate.Penalty + _linePenalty, bestStart, scores[bestStart].LineCount + 1));
        }

        return scores;
    }

    // Free space in the last line only counts for balanced lines. A hyphen before the last line is
    // worse than one elsewhere.
    private float ScoreLine(float freeSpace, bool isLast, float startPenalty)
    {
        if (freeSpace < 0)
        {
            return OverflowScore;
        }

        return isLast && !_isBalanced
            ? LastLineFactor * startPenalty
            : freeSpace * freeSpace / _zoom;
    }

    private LayoutUnit GetAvailableWidth(int line)
    {
        var width = _widths.GetWidth(line);
        if (line == 0)
        {
            width -= _indent;
        }

        return width.ClampNegativeToZero().AddPart();
    }
}
