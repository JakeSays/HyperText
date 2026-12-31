// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Text;

// The automatic space between ideographs and other letters. In contrast to the property
// "letter-spacing", it disappears at the end of a line.
internal sealed partial class ShapedText
{
    // The characters with such a space before them, relative to the start
    private HashSet<int>? _spacedCharacters;
    private int _automaticSpacing;

    public bool HasAutomaticSpacingBefore(int character)
    {
        return _spacedCharacters?.Contains(character - Start) is true;
    }

    // Adds a space before each of the characters, which are in ascending order. The last one can be
    // the end of the text.
    public ShapedText AddAutomaticSpacing(List<int> characters, float spacing)
    {
        var size = (int)(spacing * AdvancePartsPerPixel);
        var runs = CopyParts();
        var spacedCharacters = new HashSet<int>();
        foreach (var character in characters)
        {
            if (character == Start)
            {
                // The text before this one has the other direction. Behind it, the space would be
                // at the wrong place.
                AddSpacingAtStart(runs, size);
                continue;
            }

            if (FindGlyphBefore(character) is { } place)
            {
                runs[place.Part].Widen(place.Glyph, size);
                spacedCharacters.Add(character - Start);
            }
        }

        var parts = ImmutableArray.CreateBuilder<GlyphPart>(runs.Length);
        for (var i = 0; i < runs.Length; i++)
        {
            var run = Parts[i].Run;
            parts.Add(Parts[i].Replace(run.Replace(runs[i].Glyphs, runs[i].Offsets, run.Text)));
        }

        return new ShapedText(Start, End, IsRightToLeft, parts.MoveToImmutable())
        {
            _spacedCharacters = spacedCharacters,
            _automaticSpacing = size,
        };
    }

    // A part of the text that ends before an automatic space
    public ShapedText SliceWithoutLastSpacing(int start, int end)
    {
        var slice = Slice(start, end);
        var last = slice.Parts[^1];
        var glyphs = last.Glyphs.ToArray();
        glyphs[^1] = glyphs[^1].Widen(-_automaticSpacing);
        var offsets = last.Run.Offsets?.AsSpan(last.Start, last.Count).ToArray();
        var part = last.Replace(last.Run.Replace(glyphs, offsets, last.Run.Text));
        return new ShapedText(start, end, IsRightToLeft, slice.Parts.SetItem(slice.Parts.Length - 1, part));
    }

    // Goes to the next character if only the space of the given one does not fit before the
    // position.
    public int FindCharacterWithoutSpacing(int character, LayoutUnit position)
    {
        var spacing = _automaticSpacing / (float)AdvancePartsPerPixel;
        var next = GetPosition(character + 1).ToSingle();
        var fits = IsRightToLeft
            ? next >= position.ToSingle() - spacing
            : next <= position.ToSingle() + spacing;
        return fits
            ? character + 1
            : character;
    }

    private void AddSpacingAtStart(MovedGlyphs[] runs, int spacing)
    {
        if (IsRightToLeft || runs.Length == 0)
        {
            return;
        }

        var glyphs = runs[0].Glyphs;
        var last = 0;
        while (last + 1 < glyphs.Length && glyphs[last + 1].Character == glyphs[0].Character)
        {
            last++;
        }

        for (var i = 0; i <= last; i++)
        {
            runs[0].Move(i, spacing / (float)AdvancePartsPerPixel, Parts[0].Run.IsUpright);
        }

        runs[0].Widen(last, spacing);
    }

    // The glyph on the left side of the border before a character. In text from right to left, this
    // is a glyph of the character itself.
    private GlyphPlace? FindGlyphBefore(int character)
    {
        GlyphPlace? previous = null;
        for (var i = 0; i < Parts.Length; i++)
        {
            for (var j = 0; j < Parts[i].Count; j++)
            {
                var current = Parts[i].GetCharacter(j);
                var isBehind = IsRightToLeft
                    ? current < character
                    : current >= character;
                if (isBehind && previous is not null)
                {
                    return previous;
                }

                previous = new GlyphPlace(i, j);
            }
        }

        return previous;
    }

    private MovedGlyphs[] CopyParts()
    {
        var copies = new MovedGlyphs[Parts.Length];
        for (var i = 0; i < copies.Length; i++)
        {
            copies[i] = new MovedGlyphs(Parts[i]);
        }

        return copies;
    }

    private readonly struct GlyphPlace
    {
        public int Part { get; }

        public int Glyph { get; }

        public GlyphPlace(int part, int glyph)
        {
            Part = part;
            Glyph = glyph;
        }
    }

    // A copy of glyphs whose places can change
    private sealed class MovedGlyphs
    {
        public ShapedGlyph[] Glyphs { get; }

        public GlyphOffset[]? Offsets { get; private set; }

        public MovedGlyphs(GlyphPart part)
        {
            Glyphs = part.Glyphs.ToArray();
            Offsets = part.Run.Offsets?.AsSpan(part.Start, part.Count).ToArray();
        }

        public void Widen(int index, int spacing)
        {
            Glyphs[index] = Glyphs[index].Widen(spacing);
        }

        public void Move(int index, float distance, bool isUpright)
        {
            Offsets ??= new GlyphOffset[Glyphs.Length];
            Offsets[index] = Offsets[index].Move(distance, isUpright);
        }
    }
}
