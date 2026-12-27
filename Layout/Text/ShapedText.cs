// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Text;

// The glyphs of a text in one direction, and the positions of the characters in it.
internal sealed partial class ShapedText
{
    // The advances of glyphs have 16 more bits than whole pixels, and layout units have six.
    public const int AdvancePartsPerPixel = 1 << AdvanceBits;

    private const int AdvanceBits = 16;
    private const int LayoutUnitBits = 6;
    private const int ExtraBits = AdvanceBits - LayoutUnitBits;

    // For each character from the left to the right: the position of the left edge, whether a glyph starts there, and whether a
    // break is possible there without shaping again.
    private LayoutUnit[]? _positions;
    private bool[]? _starts;
    private bool[]? _safeStarts;

    // The characters in the text of the whole block
    public int Start { get; }

    public int End { get; }

    public int Length => End - Start;

    public bool IsRightToLeft { get; }

    // The glyphs from the left to the right
    public ImmutableArray<GlyphPart> Parts { get; }

    // The sum of all advances, in 65,536ths of a pixel
    public long Advance { get; }

    public float Width => Advance / (float)AdvancePartsPerPixel;

    public LayoutUnit SnappedWidth => LayoutUnit.Ceiling(Width);

    // What the painter has created for the glyphs, so that it can use this again. The layout does not look at it.
    public object? Drawing { get; set; }

    // Whether the text can begin a line without shaping again.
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

    public ShapedText Slice(int start, int end)
    {
        if (start == Start && end == End)
        {
            return this;
        }

        var parts = ImmutableArray.CreateBuilder<GlyphPart>(Parts.Length);
        foreach (var part in Parts)
        {
            var slice = part.Slice(start, end);
            if (slice.Count > 0)
            {
                parts.Add(slice);
            }
        }

        return new ShapedText(start, end, IsRightToLeft, parts.DrainToImmutable());
    }

    // The distance of a character from the left edge. For text from right to left, this is the right side of the character.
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

    // The width of the characters from the given one to the end, without rounding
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

    // The left or right edge of the letter at a distance from the left side, as a position between two characters.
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

    // The first position from the given one on where a line can start without shaping again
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

    // Adds distances after the characters, which the function computes. The positions of the glyphs do not change otherwise.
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
                    offsets[i] = new GlyphOffset(offsets[i].X + (spacing.Before / (float)AdvancePartsPerPixel), offsets[i].Y);
                }
            }

            parts.Add(part.Replace(new GlyphRun(part.Run.Font, part.Run.Metrics, part.Run.IsCursive, glyphs, offsets, part.Run.IsIdeographic)));
        }

        return new ShapedText(Start, End, IsRightToLeft, parts.MoveToImmutable());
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
                    // Characters without a glyph share the position of the one that has it.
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
