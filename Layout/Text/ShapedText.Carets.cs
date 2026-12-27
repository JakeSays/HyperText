// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Text;

// The places between the letters, for the selection and the cursor
internal sealed partial class ShapedText
{
    // The place that is closest to a distance from the left edge. The text is that of the whole block.
    public int FindNearestCaret(float position, string text)
    {
        var leftEnd = IsRightToLeft
            ? End
            : Start;
        if (position <= 0)
        {
            return leftEnd;
        }

        var target = (long)(position * AdvancePartsPerPixel);
        for (var cluster = FindFirstCluster(); cluster is { } current; cluster = FindNextCluster(current))
        {
            if (target >= current.Right)
            {
                continue;
            }

            // A single glyph can show several letters, such as "fi". Each of them gets the same part of its width.
            var count = CountLetters(text, current.Start, current.End);
            var letterWidth = (current.Right - current.Left) / (float)count;
            var edge = (int)MathF.Ceiling(((target - current.Left) / letterWidth) - 0.5f);
            var letter = IsRightToLeft
                ? count - edge
                : edge;
            return SkipLetters(text, current.Start, current.End, letter);
        }

        return IsRightToLeft
            ? Start
            : End;
    }

    // The distance of a place between two letters from the left edge
    public LayoutUnit GetCaretPosition(int character, string text)
    {
        for (var cluster = FindFirstCluster(); cluster is { } current; cluster = FindNextCluster(current))
        {
            if (character < current.Start || character >= current.End)
            {
                continue;
            }

            var count = CountLetters(text, current.Start, current.End);
            var before = character == current.Start
                ? 0
                : CountLetters(text, current.Start, character);
            var part = (current.Right - current.Left) * before / count;
            var position = IsRightToLeft
                ? current.Right - part
                : current.Left + part;
            return LayoutUnit.FromPixels(position / (double)AdvancePartsPerPixel);
        }

        var isAtRight = character <= Start == IsRightToLeft;
        return isAtRight
            ? SnappedWidth
            : LayoutUnit.Zero;
    }

    private static int CountLetters(string text, int start, int end)
    {
        var count = 0;
        var index = start;
        while (index < end)
        {
            index += StringInfo.GetNextTextElementLength(text.AsSpan(index, end - index));
            count++;
        }

        return Math.Max(count, 1);
    }

    private static int SkipLetters(string text, int start, int end, int count)
    {
        var index = start;
        for (var i = 0; i < count && index < end; i++)
        {
            index += StringInfo.GetNextTextElementLength(text.AsSpan(index, end - index));
        }

        return index;
    }

    private Cluster? FindFirstCluster()
    {
        return Parts.IsEmpty
            ? null
            : FindCluster(0, 0, 0, null);
    }

    private Cluster? FindNextCluster(Cluster previous)
    {
        return previous.NextPart < Parts.Length
            ? FindCluster(previous.NextPart, previous.NextGlyph, previous.Right, previous.FirstCharacter)
            : null;
    }

    // All glyphs with the same character belong together, because the text cannot be separated there.
    private Cluster? FindCluster(int partIndex, int glyphIndex, long left, int? previousCharacter)
    {
        int? character = null;
        var right = left;
        while (partIndex < Parts.Length)
        {
            var glyphs = Parts[partIndex].Glyphs;
            if (glyphIndex >= glyphs.Length)
            {
                partIndex++;
                glyphIndex = 0;
                continue;
            }

            var nextCharacter = Parts[partIndex].GetCharacter(glyphIndex);
            if (character is { } current && current != nextCharacter)
            {
                break;
            }

            character = nextCharacter;
            right += glyphs[glyphIndex].Advance;
            glyphIndex++;
        }

        if (character is not { } first)
        {
            return null;
        }

        var next = partIndex < Parts.Length
            ? Parts[partIndex].GetCharacter(glyphIndex)
            : End;
        var end = IsRightToLeft
            ? previousCharacter ?? End
            : next;
        return new Cluster(first, end, left, right, partIndex, glyphIndex);
    }

    // The letters of one or more glyphs that belong together
    private readonly struct Cluster
    {
        public int FirstCharacter => Start;

        public int Start { get; }

        public int End { get; }

        public long Left { get; }

        public long Right { get; }

        // The glyph after this one
        public int NextPart { get; }

        public int NextGlyph { get; }

        public Cluster(int start, int end, long left, long right, int nextPart, int nextGlyph)
        {
            Start = start;
            End = end;
            Left = left;
            Right = right;
            NextPart = nextPart;
            NextGlyph = nextGlyph;
        }
    }
}
