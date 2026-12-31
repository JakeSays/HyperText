// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HarfBuzzSharp;
using HyperText.Layout.Text;
using SkiaSharp;
using Buffer = HarfBuzzSharp.Buffer;

namespace HyperText.Fonts;

// Where a font has the visible parts of punctuation marks. In Japanese for example, a comma is in a
// corner of its square, and in Taiwan in the middle.
internal sealed class PunctuationSizes
{
    private const float PartsPerPixel = 1 << 16;

    // Full stops and commas, a colon, a semicolon, two opening quotation marks and two closing ones
    private const string Characters = "\u3001\u3002\uFF0C\uFF0E\uFF1A\uFF1B\u201C\u2018\u201D\u2019";
    private const int DotCount = 4;
    private const int ColonIndex = 4;
    private const int SemicolonIndex = 5;
    private const int OpenQuoteIndex = 6;
    private const int CloseQuoteIndex = 8;
    private const int QuoteCount = 2;

    private readonly PunctuationKind _dotKind;
    private readonly PunctuationKind _colonKind;
    private readonly PunctuationKind _semicolonKind;
    private readonly bool _hasWideQuotes;

    // Whether the font has narrow forms of the characters.
    public bool HasNarrowForms { get; }

    // Whether the font itself knows which characters become narrow beside others.
    public bool HasContextualSpacing { get; }

    public PunctuationSizes(SizedFont font, bool isUpright, Language language, string languageName)
    {
        var typeface = font.Face.Typeface;
        HasNarrowForms = FontFile.HasPlacementFeature(typeface, GetNarrowFeature(isUpright));
        if (!HasNarrowForms)
        {
            return;
        }

        HasContextualSpacing = FontFile.HasPlacementFeature(typeface, GetContextualFeature(isUpright));
        using var buffer = new Buffer();
        buffer.Language = language;
        buffer.Script = FindScript(AsianLanguages.Find(languageName));
        buffer.Direction = isUpright
            ? Direction.TopToBottom
            : Direction.LeftToRight;
        buffer.AddUtf16(Characters);
        font.ShapeWithAllCharacters(buffer);

        // Each character needs one glyph.
        var glyphs = buffer.GetGlyphInfoSpan();
        HasNarrowForms = glyphs.Length == Characters.Length;
        for (var i = 0; i < glyphs.Length && HasNarrowForms; i++)
        {
            HasNarrowForms = glyphs[i].Cluster == i;
        }

        if (!HasNarrowForms)
        {
            return;
        }

        var sizes = MeasureGlyphs(font.SkiaFont, glyphs, buffer.GetGlyphPositionSpan(), isUpright);
        _dotKind = FindKind(sizes.AsSpan(0, DotCount));
        _colonKind = FindKind(sizes.AsSpan(ColonIndex, 1));
        _semicolonKind = FindKind(sizes.AsSpan(SemicolonIndex, 1));

        // Japanese fonts usually have the narrow quotation marks of Latin text, and Chinese ones
        // have wide ones.
        _hasWideQuotes = FindKind(sizes.AsSpan(OpenQuoteIndex, QuoteCount)) is PunctuationKind.Open
            && FindKind(sizes.AsSpan(CloseQuoteIndex, QuoteCount)) is PunctuationKind.Close;
    }

    public static string GetNarrowFeature(bool isUpright)
    {
        return isUpright
            ? "vhal"
            : "halt";
    }

    public static string GetContextualFeature(bool isUpright)
    {
        return isUpright
            ? "vchw"
            : "chws";
    }

    // The class of a character in this font. The result is never one of the classes for which the
    // font decides.
    public PunctuationKind GetKind(char character)
    {
        var kind = AsianPunctuation.GetKind(character);
        switch (kind)
        {
            case PunctuationKind.Dot:
                return _dotKind;
            case PunctuationKind.Colon:
                return _colonKind;
            case PunctuationKind.Semicolon:
                return _semicolonKind;
            case PunctuationKind.OpenQuote:
                return _hasWideQuotes
                    ? PunctuationKind.Open
                    : PunctuationKind.NarrowOpen;
            case PunctuationKind.CloseQuote:
                return _hasWideQuotes
                    ? PunctuationKind.Close
                    : PunctuationKind.NarrowClose;
            case PunctuationKind.Other:
            case PunctuationKind.Open:
            case PunctuationKind.Close:
            case PunctuationKind.Middle:
            case PunctuationKind.NarrowOpen:
            case PunctuationKind.NarrowClose:
                return kind;
            default:
                throw new ArgumentOutOfRangeException(nameof(character), kind, "The class of the character is not defined.");
        }
    }

    // As in Chrome, Chinese is the default.
    private static Script FindScript(AsianLanguage language)
    {
        return language switch
        {
            AsianLanguage.Japanese => Script.Parse("Hrkt"),
            AsianLanguage.Korean => Script.Hangul,
            AsianLanguage.None => Script.Han,
            AsianLanguage.SimplifiedChinese => Script.Han,
            AsianLanguage.TraditionalChinese => Script.Han,
            _ => throw new ArgumentOutOfRangeException(nameof(language), language, "The language is not defined."),
        };
    }

    // The visible part of each glyph in the direction of the line
    private static GlyphExtent[] MeasureGlyphs(SKFont font, ReadOnlySpan<GlyphInfo> glyphs, ReadOnlySpan<GlyphPosition> positions, bool isUpright)
    {
        var indices = new ushort[glyphs.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            indices[i] = (ushort)glyphs[i].Codepoint;
        }

        var bounds = new SKRect[glyphs.Length];
        font.GetGlyphWidths(indices, [], bounds, null);
        var extents = new GlyphExtent[glyphs.Length];
        for (var i = 0; i < glyphs.Length; i++)
        {
            // In HarfBuzz, distances to a place below are negative.
            var offset = isUpright
                ? -positions[i].YOffset / PartsPerPixel
                : positions[i].XOffset / PartsPerPixel;
            extents[i] = isUpright
                ? new GlyphExtent(indices[i], -positions[i].YAdvance / PartsPerPixel, bounds[i].Top + offset, bounds[i].Bottom + offset)
                : new GlyphExtent(indices[i], positions[i].XAdvance / PartsPerPixel, bounds[i].Left + offset, bounds[i].Right + offset);
        }

        return extents;
    }

    // The class of several glyphs, if all of them are alike. Missing ones do not matter.
    private static PunctuationKind FindKind(ReadOnlySpan<GlyphExtent> extents)
    {
        PunctuationKind? result = null;
        var advance = 0f;
        foreach (var extent in extents)
        {
            if (extent.Glyph == 0)
            {
                continue;
            }

            if (result is null)
            {
                result = extent.FindKind();
                advance = extent.Advance;
            }
            else if (extent.Advance != advance || extent.FindKind() != result)
            {
                return PunctuationKind.Other;
            }
        }

        return result ?? PunctuationKind.Other;
    }

    private readonly struct GlyphExtent
    {
        private readonly float _start;
        private readonly float _end;

        public ushort Glyph { get; }

        public float Advance { get; }

        public GlyphExtent(ushort glyph, float advance, float start, float end)
        {
            Glyph = glyph;
            Advance = advance;
            _start = start;
            _end = end;
        }

        public PunctuationKind FindKind()
        {
            var half = Advance / 2;
            if (_end <= half)
            {
                return PunctuationKind.Close;
            }

            if (_start >= half)
            {
                return PunctuationKind.Open;
            }

            return _end - _start <= half && _start >= half / 2
                ? PunctuationKind.Middle
                : PunctuationKind.Other;
        }
    }
}
