// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Text;

// The glyphs of a text in one direction, and the positions of the characters in it.
internal sealed partial class ShapedText
{
    // The advances of glyphs have 16 more bits than whole pixels, and layout units have six.
    public const int AdvancePartsPerPixel = 1 << AdvanceBits;

    private const int AdvanceBits = 16;
    private const int LayoutUnitBits = 6;
    private const int ExtraBits = AdvanceBits - LayoutUnitBits;

    // For each character from the left to the right: the position of the left edge, whether a glyph
    // starts there, and whether the glyphs stay the same if the line breaks there.
    private LayoutUnit[]? _positions;
    private bool[]? _starts;
    private bool[]? _safeStarts;

    // The characters in the text of the whole block
    public int Start { get; }

    public int End { get; }

    public int Length => End - Start;

    public bool IsRightToLeft { get; }

    // The glyphs from the left to the right. Each part has at least one.
    public ImmutableArray<GlyphPart> Parts { get; }

    // The sum of all advances, in 65,536ths of a pixel
    public long Advance { get; }

    public float Width => Advance / (float)AdvancePartsPerPixel;

    public LayoutUnit SnappedWidth => LayoutUnit.Ceiling(Width);

    // What the painter has created for the glyphs, so that it can use this again. The layout does
    // not look at it.
    public object? Drawing { get; set; }

    // Whether the glyphs stay the same if the text begins a line.
    public bool IsStartSafeToBreak
    {
        get
        {
            if (Parts.IsEmpty)
            {
                return true;
            }

            var glyph = IsRightToLeft
                ? Parts[^1].Glyphs[^1]
                : Parts[0].Glyphs[0];
            return glyph.IsSafeToBreakBefore;
        }
    }

    public ShapedText(int start, int end, bool isRightToLeft, ImmutableArray<GlyphPart> parts)
    {
        Start = start;
        End = end;
        IsRightToLeft = isRightToLeft;
        Parts = parts;
        foreach (var part in parts)
        {
            Debug.Assert(part.Count > 0, "A part does not have any glyph.");
            foreach (var glyph in part.Glyphs)
            {
                Advance += glyph.Advance;
            }
        }
    }

    // An empty area with the given width in place of a text
    public static ShapedText CreateSpace(int start, int end, bool isRightToLeft, float width)
    {
        var advance = (int)MathF.Round(width * AdvancePartsPerPixel);
        var glyphs = new[] { new ShapedGlyph(0, advance, start, true) };
        return new ShapedText(start, end, isRightToLeft, [new GlyphPart(GlyphRun.CreateSpace(glyphs))]);
    }

    // Each tab goes on to the next multiple of the size. Only the first one starts somewhere else.
    public static ShapedText CreateTabs(int start, int end, bool isRightToLeft, float firstAdvance, float advance)
    {
        var glyphs = new ShapedGlyph[end - start];
        for (var i = 0; i < glyphs.Length; i++)
        {
            var size = i == 0
                ? firstAdvance
                : advance;
            var character = isRightToLeft
                ? end - 1 - i
                : start + i;
            glyphs[i] = new ShapedGlyph(0, (int)MathF.Round(size * AdvancePartsPerPixel), character, true);
        }

        return new ShapedText(start, end, isRightToLeft, [new GlyphPart(GlyphRun.CreateSpace(glyphs))]);
    }

    // Puts texts together that follow each other.
    public static ShapedText Join(ShapedText first, ShapedText second)
    {
        var parts = first.IsRightToLeft
            ? second.Parts.AddRange(first.Parts)
            : first.Parts.AddRange(second.Parts);
        return new ShapedText(first.Start, second.End, first.IsRightToLeft, parts);
    }

    // The same glyphs for a text that is at another place in its block
    public ShapedText Move(int distance)
    {
        if (distance == 0)
        {
            return this;
        }

        var parts = ImmutableArray.CreateBuilder<GlyphPart>(Parts.Length);
        foreach (var part in Parts)
        {
            parts.Add(part.Move(distance));
        }

        return new ShapedText(Start + distance, End + distance, IsRightToLeft, parts.MoveToImmutable())
        {
            Drawing = Drawing,
            _positions = _positions,
            _starts = _starts,
            _safeStarts = _safeStarts,
        };
    }

    // The same glyphs for the text before "text-transform" changed the number of its characters.
    // The array contains the place of each character in that text.
    public ShapedText RestoreCharacters(string text, int start, int end, int[] origins)
    {
        var parts = ImmutableArray.CreateBuilder<GlyphPart>(Parts.Length);
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs.ToArray();
            for (var i = 0; i < glyphs.Length; i++)
            {
                glyphs[i] = glyphs[i].MoveTo(origins[part.GetCharacter(i)]);
            }

            var run = part.Run;
            var offsets = run.Offsets?.AsSpan(part.Start, part.Count).ToArray();
            var runText = run.Text is null
                ? null
                : text;
            parts.Add(new GlyphPart(run.Replace(glyphs, offsets, runText)));
        }

        return new ShapedText(start, end, IsRightToLeft, parts.MoveToImmutable());
    }

    public ShapedText Slice(int start, int end)
    {
        if (start == Start && end == End)
        {
            return this;
        }

        var parts = ImmutableArray.CreateBuilder<GlyphPart>(1);
        var left = IsRightToLeft
            ? end
            : start;
        for (var i = CountPartsBefore(left); i < Parts.Length; i++)
        {
            var slice = Parts[i].Slice(start, end, IsRightToLeft);
            if (slice.Count == 0)
            {
                break;
            }

            parts.Add(slice);
        }

        return new ShapedText(start, end, IsRightToLeft, parts.DrainToImmutable());
    }

    // The distance of a character from the left edge. For text from right to left, this is the
    // right side of the character.
    public LayoutUnit GetPosition(int character)
    {
        EnsurePositions();
        var offset = character - Start;
        if (!IsRightToLeft)
        {
            return offset < Length
                ? _positions![offset]
                : SnappedWidth;
        }

        if (offset >= Length)
        {
            return LayoutUnit.Zero;
        }

        for (var i = Length - offset - 1; i < Length; i++)
        {
            if (_starts![i])
            {
                return i + 1 < Length
                    ? _positions![i + 1]
                    : SnappedWidth;
            }
        }

        return SnappedWidth;
    }

    public LayoutUnit GetWidth(int start, int end)
    {
        var distance = GetPosition(end) - GetPosition(start);
        return IsRightToLeft
            ? -distance
            : distance;
    }

    // The exact width of the characters from the given one to the end
    public float GetWidthFrom(int character)
    {
        long advance = 0;
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs;
            for (var i = 0; i < glyphs.Length; i++)
            {
                if (part.GetCharacter(i) >= character)
                {
                    advance += glyphs[i].Advance;
                }
            }
        }

        return advance / (float)AdvancePartsPerPixel;
    }

    // The character at a distance from the left edge
    public int FindCharacter(LayoutUnit position)
    {
        EnsurePositions();
        var length = Length;
        if (position <= LayoutUnit.Zero)
        {
            return IsRightToLeft
                ? End
                : Start;
        }

        if (position.ToSingle() >= Width)
        {
            return IsRightToLeft
                ? Start
                : End;
        }

        // Find the last character that begins at or before the position.
        var low = 0;
        var high = length - 1;
        while (low < high)
        {
            var middle = low + ((high - low + 1) / 2);
            if (_positions![middle] <= position)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        if (!IsRightToLeft)
        {
            return Start + low;
        }

        return _positions![low] == position
            ? Start + length - low
            : Start + length - low - 1;
    }

    // The left or right edge of the letter at a distance from the left side, as a position between
    // two characters.
    public int FindEdge(float position, bool isLeft)
    {
        var target = (long)(position * AdvancePartsPerPixel);
        var leftEdge = IsRightToLeft
            ? End
            : Start;
        if (target <= 0)
        {
            return leftEdge;
        }

        int? character = null;
        long advance = 0;
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs;
            for (var i = 0; i < glyphs.Length; i++)
            {
                var next = part.GetCharacter(i);
                if (character is { } previous && previous != next)
                {
                    var rightEdge = IsRightToLeft
                        ? previous
                        : next;
                    if (target < advance)
                    {
                        return isLeft
                            ? leftEdge
                            : rightEdge;
                    }

                    leftEdge = rightEdge;
                }

                character = next;
                advance += glyphs[i].Advance;
            }
        }

        var lastEdge = IsRightToLeft
            ? Start
            : End;
        return isLeft && target < advance
            ? leftEdge
            : lastEdge;
    }

    // The first position from the given one on where a line can start with the same glyphs
    public int FindNextSafeBreak(int character)
    {
        EnsurePositions();
        for (var i = character - Start; i < Length; i++)
        {
            if (_safeStarts![GetVisualIndex(i)])
            {
                return Start + i;
            }
        }

        return End;
    }

    public int FindPreviousSafeBreak(int character)
    {
        if (character >= End)
        {
            return End;
        }

        EnsurePositions();
        for (var i = character - Start; i >= 0; i--)
        {
            if (_safeStarts![GetVisualIndex(i)])
            {
                return Start + i;
            }
        }

        return Start;
    }

    // Adds distances after the characters, which the function computes. The positions of the glyphs
    // do not change otherwise.
    public ShapedText AddSpacing(Func<int, bool, GlyphSpacing> getSpacing)
    {
        var parts = ImmutableArray.CreateBuilder<GlyphPart>(Parts.Length);
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs.ToArray();
            var offsets = part.Run.Offsets?.AsSpan(part.Start, part.Count).ToArray();
            for (var i = 0; i < glyphs.Length; i++)
            {
                // Only the last glyph of a character gets the spacing.
                if (i + 1 < glyphs.Length && glyphs[i].Character == glyphs[i + 1].Character)
                {
                    continue;
                }

                var spacing = getSpacing(part.GetCharacter(i), part.Run.IsCursive);
                glyphs[i] = glyphs[i].Widen(spacing.Before + spacing.After);
                if (spacing.Before != 0)
                {
                    offsets ??= new GlyphOffset[glyphs.Length];
                    offsets[i] = offsets[i].Move(spacing.Before / (float)AdvancePartsPerPixel, part.Run.IsUpright);
                }
            }

            parts.Add(part.Replace(part.Run.Replace(glyphs, offsets, part.Run.Text)));
        }

        return new ShapedText(Start, End, IsRightToLeft, parts.MoveToImmutable());
    }

    // Adds free space on the left and on the right side of the text.
    public ShapedText AddEdgeSpaces(LayoutUnit left, LayoutUnit right)
    {
        var parts = Parts;
        if (left > LayoutUnit.Zero)
        {
            var first = parts[0];
            var glyphs = first.Glyphs.ToArray();
            var offsets = first.Run.Offsets?.AsSpan(first.Start, first.Count).ToArray() ?? new GlyphOffset[glyphs.Length];

            // Only the last glyph of a character has its width.
            var index = 0;
            while (index + 1 < glyphs.Length && glyphs[index].Character == glyphs[index + 1].Character)
            {
                index++;
            }

            glyphs[index] = glyphs[index].Widen(left.RawValue << ExtraBits);
            offsets[index] = offsets[index].Move(left.ToSingle(), first.Run.IsUpright);
            parts = parts.SetItem(0, first.Replace(first.Run.Replace(glyphs, offsets, first.Run.Text)));
        }

        if (right > LayoutUnit.Zero)
        {
            var last = parts[^1];
            var glyphs = last.Glyphs.ToArray();
            glyphs[^1] = glyphs[^1].Widen(right.RawValue << ExtraBits);
            var offsets = last.Run.Offsets?.AsSpan(last.Start, last.Count).ToArray();
            parts = parts.SetItem(parts.Length - 1, last.Replace(last.Run.Replace(glyphs, offsets, last.Run.Text)));
        }

        return new ShapedText(Start, End, IsRightToLeft, parts);
    }

    // Makes all glyphs of a horizontal text narrower.
    public ShapedText Narrow(float scale)
    {
        var parts = ImmutableArray.CreateBuilder<GlyphPart>(Parts.Length);
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs.ToArray();
            for (var i = 0; i < glyphs.Length; i++)
            {
                var advance = (int)(glyphs[i].Advance * scale);
                glyphs[i] = glyphs[i].Widen(advance - glyphs[i].Advance);
            }

            var offsets = part.Run.Offsets?.AsSpan(part.Start, part.Count).ToArray();
            for (var i = 0; i < offsets?.Length; i++)
            {
                offsets[i] = new GlyphOffset(offsets[i].X * scale, offsets[i].Y);
            }

            parts.Add(part.Replace(part.Run.Narrow(glyphs, offsets, scale)));
        }

        return new ShapedText(Start, End, IsRightToLeft, parts.MoveToImmutable());
    }

    // The number of parts that are completely on the left side of the place in front of a character
    private int CountPartsBefore(int character)
    {
        var low = 0;
        var high = Parts.Length;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (Parts[middle].IsBefore(Parts[middle].Count - 1, character, IsRightToLeft))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private int GetVisualIndex(int offset)
    {
        return IsRightToLeft
            ? Length - offset - 1
            : offset;
    }

    private static LayoutUnit RoundUp(long advance)
    {
        return LayoutUnit.FromRawValue((advance + (1 << ExtraBits) - 1) >> ExtraBits);
    }

    private void EnsurePositions()
    {
        if (_positions is not null)
        {
            return;
        }

        var positions = new LayoutUnit[Length];
        _starts = new bool[Length];
        _safeStarts = new bool[Length];
        var next = 0;
        long advance = 0;
        var lastPosition = LayoutUnit.Zero;
        foreach (var part in Parts)
        {
            var glyphs = part.Glyphs;
            for (var i = 0; i < glyphs.Length; i++)
            {
                var index = GetVisualIndex(part.GetCharacter(i) - Start);
                if (next <= index)
                {
                    // Several characters can share a glyph, and then they also share its position.
                    var gapPosition = IsRightToLeft
                        ? RoundUp(advance)
                        : lastPosition;
                    positions.AsSpan(next, index - next).Fill(gapPosition);
                    lastPosition = RoundUp(advance);
                    positions[index] = lastPosition;
                    _starts[index] = true;
                    _safeStarts[index] = glyphs[i].IsSafeToBreakBefore;
                }

                advance += glyphs[i].Advance;
                next = index + 1;
            }
        }

        if (next < positions.Length)
        {
            var gapPosition = IsRightToLeft
                ? RoundUp(advance)
                : lastPosition;
            positions.AsSpan(next).Fill(gapPosition);
        }

        _positions = positions;
    }
}
