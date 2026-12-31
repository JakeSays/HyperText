// Copyright (c) 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Layout.Text;
using Buffer = HarfBuzzSharp.Buffer;

namespace HyperText.Fonts;

// Turns text into glyphs with HarfBuzz. Where a font lacks a character, the next font of the list
// is used for it.
internal sealed class TextShaper
{
    private const float PartsPerPixel = 1 << 16;
    private const char LineSeparator = '\u2028';
    private const char ParagraphSeparator = '\u2029';

    private readonly Buffer _buffer = new();
    private readonly List<Piece> _pieces = [];
    private readonly HashSet<int> _askedCharacters = [];

    // How the characters of the current text stand in their line.
    private TextOrientation _orientation;

    // The range of the current text, and which of its edges are at the edge of a line
    private int _start;
    private int _end;
    private LineEdges _edges;

    // Makes punctuation marks narrower, or null if the current part of the text does not have any.
    private PunctuationSpacing? _punctuation;

    // The parts of the last text. A paragraph usually needs several calls, one for each element in
    // it.
    private string _lastText = "";
    private List<TextRun> _lastRuns = [];

    // The last text with spaces for some separators, because a few fonts have signs for them.
    private string _visibleText = "";

    // The last text in upper or lower case. A paragraph with small capitals needs it for each group
    // of letters.
    private string _changedText = "";
    private string _changedSource = "";
    private string _changedLanguage = "";
    private LetterCase _changedCase;

    // The glyphs from earlier layouts, or null if nobody edits the document
    private ShapeCache? _cache;

    // Whether the glyphs remember their text, for a PDF file.
    private readonly bool _keepsText;
    private readonly int _maximumCachedLength;

    public TextShaper(bool keepsText, int maximumCachedLength)
    {
        _keepsText = keepsText;
        _maximumCachedLength = maximumCachedLength;
    }

    public void KeepShapes()
    {
        _cache ??= new ShapeCache(_maximumCachedLength);
    }

    public ShapedText Shape(
        string text,
        int start,
        int end,
        StyledFont font,
        TextOrientation orientation,
        bool isRightToLeft,
        LineEdges edges = LineEdges.None)
    {
        _orientation = orientation;
        _start = start;
        _end = end;
        _edges = edges;
        if (!ReferenceEquals(text, _lastText))
        {
            _lastText = text;
            _lastRuns = TextRunFinder.Find(text);
            _visibleText = text.Replace(LineSeparator, ' ').Replace(ParagraphSeparator, ' ');
        }

        if (_cache is null || !ShapeCache.IsIndependent(_visibleText, start, end, edges))
        {
            return ShapeVisibleText(_visibleText, start, end, font, isRightToLeft);
        }

        var part = _visibleText.AsSpan(start, end - start);
        if (_cache.Find(part, start, font, orientation, isRightToLeft, _lastRuns) is { } cachedShape)
        {
            return cachedShape;
        }

        var shape = ShapeVisibleText(_visibleText, start, end, font, isRightToLeft);
        _cache.Add(part.ToString(), shape, font, orientation, _lastRuns);
        return shape;
    }

    private ShapedText ShapeVisibleText(string text, int start, int end, StyledFont font, bool isRightToLeft)
    {
        _pieces.Clear();
        foreach (var run in _lastRuns)
        {
            var part = run.Slice(Math.Max(run.Start, start), Math.Min(run.End, end), _orientation is TextOrientation.Upright);
            if (part.Start >= part.End)
            {
                continue;
            }

            if (_orientation is not TextOrientation.Mixed)
            {
                ShapeRun(text, part, font, isRightToLeft);
                continue;
            }

            foreach (var turnedPart in UprightCharacters.Split(text, part))
            {
                ShapeRun(text, turnedPart, font, isRightToLeft);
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

    // Splits a text between letters with a capital form and all other characters, for small
    // capitals.
    private static List<TextRange> SplitCases(string text, List<TextRange> ranges)
    {
        var parts = new List<TextRange>();
        foreach (var range in ranges)
        {
            var start = range.Start;
            bool? hasCapital = null;
            var length = 1;
            for (var i = start; i < range.End; i += length)
            {
                var character = EmojiScanner.GetCharacter(text, i, range.End);
                length = EmojiScanner.GetLength(character);
                if (UnicodeFunctions.Default.GetCombiningClass(character) != UnicodeCombiningClass.NotReordered)
                {
                    // An accent belongs to the letter before it.
                    continue;
                }

                // Half of a pair does not have a capital form.
                var isNextWithCapital = Rune.TryCreate(character, out var rune) && CaseMapping.ChangesInUpperCase(rune);
                if (hasCapital is { } isLastWithCapital && isLastWithCapital != isNextWithCapital)
                {
                    parts.Add(new TextRange(start, i, isLastWithCapital));
                    start = i;
                }

                hasCapital = isNextWithCapital;
            }

            parts.Add(new TextRange(start, range.End, hasCapital ?? false));
        }

        return parts;
    }

    private static string ChangeCase(string text, LetterCase letterCase, string language)
    {
        return letterCase switch
        {
            LetterCase.Unchanged => text,
            LetterCase.Upper => CaseMapping.ToUpper(text, language),
            LetterCase.Lower => CaseMapping.ToLower(text, language),
            _ => throw new ArgumentOutOfRangeException(nameof(letterCase), letterCase, "The case is not defined."),
        };
    }

    // Adds a part of the text to the buffer of HarfBuzz.
    private void AddText(string text, TextRange range, LetterCase letterCase, string language)
    {
        if (letterCase is LetterCase.Unchanged)
        {
            _buffer.AddUtf16(text.AsSpan(), range.Start, range.End - range.Start);
            return;
        }

        if (!ReferenceEquals(text, _changedSource) || letterCase != _changedCase || language != _changedLanguage)
        {
            _changedText = ChangeCase(text, letterCase, language);
            _changedSource = text;
            _changedCase = letterCase;
            _changedLanguage = language;
        }

        if (_changedText.Length == text.Length)
        {
            _buffer.AddUtf16(_changedText.AsSpan(), range.Start, range.End - range.Start);
            return;
        }

        // The capital of some characters consists of several ones. The German sharp "s" becomes
        // "SS", for example, and both letters belong to the same place in the text. The empty parts
        // contain the characters before and after the range, on which the form of a letter can
        // depend.
        _buffer.AddUtf16(text.AsSpan(), range.Start, 0);
        var length = 1;
        for (var i = range.Start; i < range.End; i += length)
        {
            length = EmojiScanner.GetLength(EmojiScanner.GetCharacter(text, i, range.End));
            foreach (var character in ChangeCase(text.Substring(i, length), letterCase, language).EnumerateRunes())
            {
                _buffer.Add((uint)character.Value, (uint)i);
            }
        }

        _buffer.AddUtf16(text.AsSpan(), range.End, 0);
    }

    // Shapes characters with the same script and orientation.
    private void ShapeRun(string text, TextRun run, StyledFont font, bool isRightToLeft)
    {
        var style = font.EmojiStyle;
        if (style is EmojiStyle.Any && HasSelectors(text.AsSpan(run.Start, run.End - run.Start)))
        {
            style = EmojiStyle.Selected;
        }

        _punctuation = font.AllowsNarrowPunctuation && AsianPunctuation.CanChange(text.AsSpan(run.Start, run.End - run.Start))
            ? new PunctuationSpacing(text)
            : null;
        var pending = new List<TextRange> { new(run.Start, run.End) };
        pending = ShapeWithAllFonts(text, run, pending, font, style, isRightToLeft);
        if (pending.Count > 0 && style is not EmojiStyle.Any)
        {
            // The wrong form is better than nothing.
            pending = ShapeWithAllFonts(text, run, pending, font, EmojiStyle.Any, isRightToLeft);
        }

        // The first font has a sign for missing characters.
        if (pending.Count > 0)
        {
            Shape(text, run, pending, font, font.Primary, EmojiStyle.Any, isRightToLeft, true);
        }
    }

    // Whether the text contains characters that choose between the forms of others.
    private static bool HasSelectors(ReadOnlySpan<char> text)
    {
        const char FirstSelector = '\uFE00';
        const char LastSelector = '\uFE0F';

        // The first half of the selectors for ideographs
        const char SelectorSurrogate = '\uDB40';
        return text.ContainsAnyInRange(FirstSelector, LastSelector) || text.Contains(SelectorSurrogate);
    }

    // Uses the fonts of the style, and then others of the system. The result contains everything
    // that all of them lack.
    private List<TextRange> ShapeWithAllFonts(
        string text,
        TextRun run,
        List<TextRange> pending,
        StyledFont font,
        EmojiStyle style,
        bool isRightToLeft)
    {
        _askedCharacters.Clear();
        for (var i = 0; i < font.FamilyCount && pending.Count > 0; i++)
        {
            if (font.GetFamily(i) is { } family)
            {
                pending = Shape(text, run, pending, font, family, style, isRightToLeft, false);
            }
            else
            {
                RequestFont(text, pending, font.GetCandidate(i));
            }
        }

        _askedCharacters.Clear();
        while (pending.Count > 0 && FindMissingCharacter(text, pending) is { } character)
        {
            _askedCharacters.Add(character);
            var isPicture = font.EmojiStyle switch
            {
                EmojiStyle.Picture => run.IsEmoji || EmojiScanner.IsEmoji(character),
                EmojiStyle.Text => run.IsEmoji && HasSelectors(text.AsSpan(run.Start, run.End - run.Start)),
                EmojiStyle.Any or EmojiStyle.Selected or EmojiStyle.Recommended => run.IsEmoji,
                _ => throw new InvalidOperationException($"The style {font.EmojiStyle} is not defined."),
            };
            if (font.FindFallback(character, isPicture) is { } fallback)
            {
                pending = Shape(text, run, pending, font, fallback, style, isRightToLeft, false);
            }
        }

        return pending;
    }

    // Requests the file of a font if it is for any of the characters. Only the first font for a
    // character is necessary, so a character that has already led to a request does not count.
    private void RequestFont(string text, List<TextRange> ranges, FontCandidate font)
    {
        var isNecessary = false;
        foreach (var range in ranges)
        {
            for (var i = range.Start; i < range.End; i++)
            {
                var character = EmojiScanner.GetCharacter(text, i, range.End);
                if (font.IsFor(character))
                {
                    isNecessary |= _askedCharacters.Add(character);
                }

                if (character > char.MaxValue)
                {
                    i++;
                }
            }
        }

        if (isNecessary)
        {
            font.Request();
        }
    }

    // The next character that the search for a font did not have yet, or null if all of them were
    // tried. A letter leads to a better font than a sign or a punctuation mark before it, because
    // the font for the sign alone often lacks the letter or has another design.
    private int? FindMissingCharacter(string text, List<TextRange> ranges)
    {
        var first = default(int?);
        foreach (var range in ranges)
        {
            for (var i = range.Start; i < range.End; i++)
            {
                var character = EmojiScanner.GetCharacter(text, i, range.End);
                if (!_askedCharacters.Contains(character))
                {
                    var isBest = first is null
                        ? LikelyScripts.IsLetter(character)
                        : LikelyScripts.Find(character) is not null;
                    if (isBest)
                    {
                        return character;
                    }

                    first ??= character;
                }

                if (character > char.MaxValue)
                {
                    i++;
                }
            }
        }

        return first;
    }

    // Returns the ranges for which the font lacks characters.
    private List<TextRange> Shape(
        string text,
        TextRun run,
        List<TextRange> ranges,
        StyledFont font,
        SizedFont sizedFont,
        EmojiStyle style,
        bool isRightToLeft,
        bool isLast)
    {
        var missing = new List<TextRange>();
        var capitals = font.GetCapitals(sizedFont.Face, run.Script);
        var parts = capitals is { SplitsCases: true }
            ? SplitCases(text, ranges)
            : ranges;
        foreach (var range in parts)
        {
            _buffer.ClearContents();
            _buffer.Direction = FindDirection(run.IsUpright, isRightToLeft);
            SetLanguage(text.AsSpan(range.Start, range.End - range.Start), run, font);
            AddText(text, range, capitals?.FindCase(range.HasCapital) ?? LetterCase.Unchanged, font.LanguageName);
            var usedFont = capitals?.IsSmall(range.HasCapital) is true
                ? font.GetSmallFont(sizedFont)
                : sizedFont;
            var capitalFeatures = capitals?.FindFeatures(range.HasCapital) ?? CssValueKeyword.Normal;
            usedFont.GetShapingFont(style).Shape(_buffer, FindFeatures(range, run, font, usedFont, capitalFeatures));
            AddGlyphs(text, range, usedFont, run, FindPose(font, run), isRightToLeft, isLast, missing);
            if (missing.Count > 0 || range.Start != parts[^1].Start)
            {
                _punctuation?.KeepKinds();
            }
        }

        return missing;
    }

    // The rules of HarfBuzz for Korean text combine the single letters of a syllable. For whole
    // syllables they are not necessary, and in the version of HarfBuzzSharp they switch off the
    // feature "calt" in addition, which adjusts the spaces between words in some fonts. In Chrome,
    // the feature is on.
    private void SetLanguage(ReadOnlySpan<char> text, TextRun run, StyledFont font)
    {
        var hasOnlySyllables = run.Script == Script.Hangul && !HasSingleLetters(text);
        _buffer.Script = hasOnlySyllables
            ? Script.Common
            : run.Script;
        _buffer.Language = hasOnlySyllables
            ? font.KoreanLanguage
            : font.Language;
    }

    // Whether a Korean text contains parts of syllables or the marks for their tone.
    private static bool HasSingleLetters(ReadOnlySpan<char> text)
    {
        return text.ContainsAnyInRange('\u1100', '\u11FF')
            || text.ContainsAnyInRange('\u302E', '\u302F')
            || text.ContainsAnyInRange('\uA960', '\uA97F')
            || text.ContainsAnyInRange('\uD7B0', '\uD7FF');
    }

    private Feature[] FindFeatures(TextRange range, TextRun run, StyledFont font, SizedFont sizedFont, CssValueKeyword capitals)
    {
        var features = sizedFont.Features.GetFeatures(_orientation, capitals);
        if (_punctuation is null)
        {
            return features;
        }

        var edges = LineEdges.None;
        if (range.Start == _start)
        {
            edges |= _edges & (LineEdges.StartsLine | LineEdges.TrimsStart);
        }

        if (range.End == _end)
        {
            edges |= _edges & LineEdges.TrimsEnd;
        }

        var sizes = sizedFont.GetPunctuationSizes(run.IsUpright, font.Language, font.LanguageName);
        return _punctuation.AddFeatures(range.Start, range.End, sizedFont, sizes, features, edges, run.IsUpright);
    }

    private static Direction FindDirection(bool isUpright, bool isRightToLeft)
    {
        if (isUpright)
        {
            return isRightToLeft
                ? Direction.BottomToTop
                : Direction.TopToBottom;
        }

        return isRightToLeft
            ? Direction.RightToLeft
            : Direction.LeftToRight;
    }

    private GlyphPose FindPose(StyledFont font, TextRun run)
    {
        if (_orientation is TextOrientation.Horizontal)
        {
            return GlyphPose.Turned;
        }

        if (run.IsUpright)
        {
            return font.HasNegativeSlant
                ? GlyphPose.UprightSlanted
                : GlyphPose.Upright;
        }

        return font.HasNegativeSlant
            ? GlyphPose.TurnedSlanted
            : GlyphPose.Turned;
    }

    // Splits the result where the font starts or stops to have glyphs. The glyphs of a cluster
    // always stay together.
    private void AddGlyphs(
        string text,
        TextRange range,
        SizedFont font,
        TextRun run,
        GlyphPose pose,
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

            _pieces.Add(new Piece(characters.Start, CreateRun(font, run, pose, infos[start..end], places[start..end])));
        }
    }

    private static bool IsMissing(string text, GlyphInfo glyph, SizedFont font)
    {
        const char IdeographicSpace = '\u3000';
        return glyph.Codepoint is 0 or GlyphFinder.WrongForm
            || (glyph.Codepoint == font.SpaceGlyph && text[(int)glyph.Cluster] == IdeographicSpace);
    }

    // The characters of some neighboring glyphs. In text from right to left, the first character
    // has the last glyph.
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

    // In HarfBuzz, the distance to a glyph below is negative.
    private GlyphRun CreateRun(
        SizedFont font,
        TextRun run,
        GlyphPose pose,
        ReadOnlySpan<GlyphInfo> glyphs,
        ReadOnlySpan<GlyphPosition> positions)
    {
        var shapedGlyphs = new ShapedGlyph[glyphs.Length];
        GlyphOffset[]? offsets = null;
        for (var i = 0; i < glyphs.Length; i++)
        {
            var isSafe = (glyphs[i].GlyphFlags & GlyphFlags.UnsafeToBreak) == 0 && _punctuation?.IsConnected((int)glyphs[i].Cluster) is not true;
            var advance = run.IsUpright
                ? -positions[i].YAdvance
                : positions[i].XAdvance;
            shapedGlyphs[i] = new ShapedGlyph((ushort)glyphs[i].Codepoint, advance, (int)glyphs[i].Cluster, isSafe);
            if (positions[i].XOffset != 0 || positions[i].YOffset != 0)
            {
                offsets ??= new GlyphOffset[glyphs.Length];
                offsets[i] = new GlyphOffset(positions[i].XOffset / PartsPerPixel, -positions[i].YOffset / PartsPerPixel);
            }
        }

        var text = _keepsText
            ? _lastText
            : null;
        return new GlyphRun(font, font.Metrics, IsCursive(run.Script), shapedGlyphs, offsets, IsIdeographic(run.Script), text, pose);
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

        // Whether these are letters with a capital form. This is only known if small capitals need
        // it.
        public bool HasCapital { get; }

        public TextRange(int start, int end, bool hasCapital = false)
        {
            Start = start;
            End = end;
            HasCapital = hasCapital;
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
