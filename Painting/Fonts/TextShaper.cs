// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using Std.Html.Layout.Text;
using Buffer = HarfBuzzSharp.Buffer;

namespace Std.Html.Painting.Fonts;

// Turns text into glyphs with HarfBuzz. Where a font lacks a character, the next font of the list is used for it.
internal sealed class TextShaper
{
    private const float PartsPerPixel = 1 << 16;
    private const char EmojiSelector = '\uFE0F';
    private const char LineSeparator = '\u2028';
    private const char ParagraphSeparator = '\u2029';

    private readonly Buffer _buffer = new();
    private readonly List<Piece> _pieces = [];
    private readonly HashSet<int> _askedCharacters = [];

    // The parts of the last text. A paragraph usually needs several calls, one for each element in it.
    private string _lastText = "";
    private List<TextRun> _lastRuns = [];

    // The last text with spaces for some separators, because a few fonts have signs for them.
    private string _visibleText = "";

    // The glyphs from earlier layouts, or null if nobody edits the document
    private ShapeCache? _cache;

    public void KeepShapes()
    {
        _cache ??= new ShapeCache();
    }

    public ShapedText Shape(string text, int start, int end, StyledFont font, bool isRightToLeft)
    {
        if (!ReferenceEquals(text, _lastText))
        {
            _lastText = text;
            _lastRuns = TextRunFinder.Find(text);
            _visibleText = text.Replace(LineSeparator, ' ').Replace(ParagraphSeparator, ' ');
        }

        if (_cache is null || !ShapeCache.IsIndependent(_visibleText, start, end))
        {
            return ShapeVisibleText(_visibleText, start, end, font, isRightToLeft);
        }

        var part = _visibleText.AsSpan(start, end - start);
        if (_cache.Find(part, start, font, isRightToLeft, _lastRuns) is { } cachedShape)
        {
            return cachedShape;
        }

        var shape = ShapeVisibleText(_visibleText, start, end, font, isRightToLeft);
        _cache.Add(part.ToString(), shape, font, _lastRuns);
        return shape;
    }

    private ShapedText ShapeVisibleText(string text, int start, int end, StyledFont font, bool isRightToLeft)
    {
        _pieces.Clear();
        var usesSmallCapitals = font.UsesSmallCapitals;
        var capitalText = usesSmallCapitals
            ? text.ToUpperInvariant()
            : text;
        foreach (var run in _lastRuns)
        {
            var part = new TextRun(Math.Max(run.Start, start), Math.Min(run.End, end), run.Script, run.IsEmoji);
            if (part.Start >= part.End)
            {
                continue;
            }

            if (!usesSmallCapitals || run.IsEmoji)
            {
                ShapeRun(text, part, font, isRightToLeft);
                continue;
            }

            foreach (var casePart in SplitCases(text, capitalText, part, font.HasSmallUppercase))
            {
                ShapeRun(casePart.IsSmall ? capitalText : text, casePart, font, isRightToLeft);
            }
        }

        // The pieces are from left to right.
        _pieces.Sort(static (left, right) => left.Start.CompareTo(right.Start));
        if (isRightToLeft)
        {
            _pieces.Reverse();
        }

        var parts = ImmutableArray.CreateBuilder<GlyphPart>(_pieces.Count);
        foreach (var piece in _pieces)
        {
            parts.Add(new GlyphPart(piece.Glyphs));
        }

        return new ShapedText(start, end, isRightToLeft, parts.MoveToImmutable());
    }

    // Splits a text between letters that become small capital ones and all others.
    private static List<TextRun> SplitCases(string text, string capitalText, TextRun run, bool hasSmallUppercase)
    {
        var parts = new List<TextRun>();
        var start = run.Start;
        var isSmall = IsSmall(start);
        for (var i = run.Start + 1; i < run.End; i++)
        {
            if (IsSmall(i) == isSmall)
            {
                continue;
            }

            parts.Add(new TextRun(start, i, run.Script, false, isSmall));
            start = i;
            isSmall = !isSmall;
        }

        parts.Add(new TextRun(start, run.End, run.Script, false, isSmall));
        return parts;

        bool IsSmall(int index)
        {
            return text[index] != capitalText[index] || (hasSmallUppercase && char.IsUpper(text[index]));
        }
    }

    private void ShapeRun(string text, TextRun run, StyledFont font, bool isRightToLeft)
    {
        // The mark after a character asks for a colorful picture, even if a font for text has a simple form of it.
        var needsColor = run.IsEmoji && text.AsSpan(run.Start, run.End - run.Start).Contains(EmojiSelector);
        var pending = new List<TextRange> { new(run.Start, run.End) };
        for (var i = 0; i < font.FamilyCount && pending.Count > 0; i++)
        {
            var family = font.GetFamily(i, run.IsSmall);
            if (!needsColor || family.Face.HasColors)
            {
                pending = Shape(text, run, pending, font, family, isRightToLeft, false);
            }
        }

        _askedCharacters.Clear();
        while (pending.Count > 0 && FindMissingCharacter(text, pending) is { } character)
        {
            _askedCharacters.Add(character);
            if (font.FindFallback(character, run.IsEmoji, run.IsSmall) is { } fallback)
            {
                pending = Shape(text, run, pending, font, fallback, isRightToLeft, false);
            }
        }

        // Without any colorful font, the simple form is better than nothing.
        for (var i = 0; needsColor && i < font.FamilyCount && pending.Count > 0; i++)
        {
            pending = Shape(text, run, pending, font, font.GetFamily(i, run.IsSmall), isRightToLeft, false);
        }

        // The first font has a sign for missing characters.
        if (pending.Count > 0)
        {
            Shape(text, run, pending, font, font.Primary, isRightToLeft, true);
        }
    }

    // The next character that the search for a font did not have yet, or null if all of them were tried.
    private int? FindMissingCharacter(string text, List<TextRange> ranges)
    {
        foreach (var range in ranges)
        {
            for (var i = range.Start; i < range.End; i++)
            {
                var character = EmojiScanner.GetCharacter(text, i, range.End);
                if (!_askedCharacters.Contains(character))
                {
                    return character;
                }

                if (character > char.MaxValue)
                {
                    i++;
                }
            }
        }

        return null;
    }

    // Returns the ranges for which the font lacks characters.
    private List<TextRange> Shape(
        string text,
        TextRun run,
        List<TextRange> ranges,
        StyledFont font,
        SizedFont sizedFont,
        bool isRightToLeft,
        bool isLast)
    {
        var missing = new List<TextRange>();
        foreach (var range in ranges)
        {
            _buffer.ClearContents();
            _buffer.Direction = isRightToLeft
                ? Direction.RightToLeft
                : Direction.LeftToRight;
            _buffer.Script = run.Script;
            _buffer.Language = font.Language;
            _buffer.AddUtf16(text.AsSpan(), range.Start, range.End - range.Start);
            sizedFont.ShapingFont.Shape(_buffer, font.Features);
            AddGlyphs(text, range, sizedFont, run.Script, isRightToLeft, isLast, missing);
        }

        return missing;
    }

    // Splits the result into parts with and without glyphs. The glyphs of a cluster always stay together.
    private void AddGlyphs(
        string text,
        TextRange range,
        SizedFont font,
        Script script,
        bool isRightToLeft,
        bool isLast,
        List<TextRange> missing)
    {
        var glyphs = _buffer.GetGlyphInfoSpan();
        var positions = _buffer.GetGlyphPositionSpan();
        var partStart = 0;
        var isPartComplete = true;
        var index = 0;
        while (index < glyphs.Length)
        {
            var clusterStart = index;
            var isComplete = true;
            while (index < glyphs.Length && glyphs[index].Cluster == glyphs[clusterStart].Cluster)
            {
                isComplete &= isLast || !IsMissing(text, glyphs[index], font);
                index++;
            }

            if (clusterStart > 0 && isComplete != isPartComplete)
            {
                AddPart(partStart, clusterStart, isPartComplete, glyphs, positions);
                partStart = clusterStart;
            }

            isPartComplete = isComplete;
        }

        if (partStart < glyphs.Length)
        {
            AddPart(partStart, glyphs.Length, isPartComplete, glyphs, positions);
        }

        void AddPart(int start, int end, bool hasGlyphs, ReadOnlySpan<GlyphInfo> infos, ReadOnlySpan<GlyphPosition> places)
        {
            var characters = FindCharacters(range, infos, start, end, isRightToLeft);
            if (!hasGlyphs)
            {
                missing.Add(characters);
                return;
            }

            _pieces.Add(new Piece(characters.Start, CreateRun(font, script, infos[start..end], places[start..end])));
        }
    }

    private static bool IsMissing(string text, GlyphInfo glyph, SizedFont font)
    {
        const char IdeographicSpace = '\u3000';
        return glyph.Codepoint == 0 || (glyph.Codepoint == font.SpaceGlyph && text[(int)glyph.Cluster] == IdeographicSpace);
    }

    // The characters of some neighboring glyphs. In text from right to left, the first character has the last glyph.
    private static TextRange FindCharacters(TextRange range, ReadOnlySpan<GlyphInfo> glyphs, int start, int end, bool isRightToLeft)
    {
        if (isRightToLeft)
        {
            var next = start == 0
                ? range.End
                : (int)glyphs[start - 1].Cluster;
            return new TextRange((int)glyphs[end - 1].Cluster, next);
        }

        var last = end == glyphs.Length
            ? range.End
            : (int)glyphs[end].Cluster;
        return new TextRange((int)glyphs[start].Cluster, last);
    }

    private static GlyphRun CreateRun(SizedFont font, Script script, ReadOnlySpan<GlyphInfo> glyphs, ReadOnlySpan<GlyphPosition> positions)
    {
        var shapedGlyphs = new ShapedGlyph[glyphs.Length];
        GlyphOffset[]? offsets = null;
        for (var i = 0; i < glyphs.Length; i++)
        {
            var isSafe = (glyphs[i].GlyphFlags & GlyphFlags.UnsafeToBreak) == 0;
            shapedGlyphs[i] = new ShapedGlyph((ushort)glyphs[i].Codepoint, positions[i].XAdvance, (int)glyphs[i].Cluster, isSafe);
            if (positions[i].XOffset != 0 || positions[i].YOffset != 0)
            {
                offsets ??= new GlyphOffset[glyphs.Length];
                offsets[i] = new GlyphOffset(positions[i].XOffset / PartsPerPixel, -positions[i].YOffset / PartsPerPixel);
            }
        }

        return new GlyphRun(font, font.Metrics, IsCursive(script), shapedGlyphs, offsets, IsIdeographic(script));
    }

    private static bool IsIdeographic(Script script)
    {
        return script == Script.Han
            || script == Script.Hiragana
            || script == Script.Katakana
            || script == Script.Hangul
            || script == Script.Bopomofo;
    }

    private static bool IsCursive(Script script)
    {
        return script == Script.Arabic
            || script == Script.HanifiRohingya
            || script == Script.Mandaic
            || script == Script.Mongolian
            || script == Script.Nko
            || script == Script.PhagsPa
            || script == Script.Syriac;
    }

    private readonly struct TextRange
    {
        public int Start { get; }

        public int End { get; }

        public TextRange(int start, int end)
        {
            Start = start;
            End = end;
        }
    }

    private readonly struct Piece
    {
        public int Start { get; }

        public GlyphRun Glyphs { get; }

        public Piece(int start, GlyphRun glyphs)
        {
            Start = start;
            Glyphs = glyphs;
        }
    }
}
