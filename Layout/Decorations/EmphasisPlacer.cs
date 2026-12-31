// Copyright 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Decorations;

// Puts a mark for the property "text-emphasis" above or below each character of a text.
internal static class EmphasisPlacer
{
    private const float PartsPerPixel = ShapedText.AdvancePartsPerPixel;

    // The marks of a text in a line, or null if there are none. The text is that of the whole
    // block. An ellipsis does not have any marks.
    public static PlacedMarks? FindMarks(LineItem item, string text, FontProvider fonts)
    {
        var style = item.Style;
        if (style.EmphasisSign is not { } sign || item.Node is LayoutBlock || item.Shape is not { } shape)
        {
            return null;
        }

        var mark = fonts.GetEmphasisMark(style, sign);
        return Create(mark, shape, item.GeneratedText ?? text, style, FindDistance(style, mark, item.MarkDistance, fonts));
    }

    // The mark beside combined characters, which count like a single character
    public static PlacedMarks? FindMarkForCombinedText(ComputedStyle style, FontProvider fonts)
    {
        if (style.EmphasisSign is not { } sign)
        {
            return null;
        }

        // As in Chrome, the mark is at the place for a Hiragana letter, because nearly every font
        // with ideographs contains this letter.
        const string Letter = "\u3042";
        var mark = fonts.GetEmphasisMark(style, sign);
        var shape = fonts.Shape(Letter, 0, Letter.Length, style, false);
        return Create(mark, shape, Letter, style, FindDistance(style, mark, default, fonts));
    }

    // The distances of the marks from the start of the text. The list is empty if none of the
    // characters has a mark. The numbers of the characters refer to the given text.
    public static List<float> FindMiddles(ShapedText shape, string text)
    {
        return HasOnlyLatinCharacters(text)
            ? FindGlyphMiddles(shape, text)
            : FindCharacterMiddles(shape, text);
    }

    private static PlacedMarks? Create(EmphasisMark mark, ShapedText shape, string text, ComputedStyle style, float distance)
    {
        if (mark.Font is null)
        {
            return null;
        }

        var middles = FindMiddles(shape, text);
        return middles.Count == 0
            ? null
            : new PlacedMarks(mark, middles, LetterSpacing.GetLetterDistance(style), distance);
    }

    // The distance between the baselines of the text and of its marks. A negative one is upward.
    private static float FindDistance(ComputedStyle style, EmphasisMark mark, LineMetrics textDistance, FontProvider fonts)
    {
        var metrics = fonts.GetMetrics(style);
        return style.HasEmphasisBelow
            ? (metrics.Descent + textDistance.Descent + mark.Metrics.Ascent).ToCeiling()
            : (-metrics.Ascent - textDistance.Ascent - mark.Metrics.Descent).ToFloor();
    }

    // Spaces and nearly all punctuation marks do not have a mark.
    public static bool CanHaveMark(Rune character)
    {
        const string PunctuationWithMark = "#%&@\u00A7\u00B6\u0609\u060A\u066A\u2030\u2031\u204A\u204B\u2053\u303D\uFE5F\uFE60\uFE6A\uFE6B\uFF03\uFF05\uFF06\uFF20";
        switch (Rune.GetUnicodeCategory(character))
        {
            case UnicodeCategory.SpaceSeparator:
            case UnicodeCategory.LineSeparator:
            case UnicodeCategory.ParagraphSeparator:
            case UnicodeCategory.OtherNotAssigned:
            case UnicodeCategory.Control:
            case UnicodeCategory.Format:
                return false;
            case UnicodeCategory.DashPunctuation:
            case UnicodeCategory.OpenPunctuation:
            case UnicodeCategory.ClosePunctuation:
            case UnicodeCategory.ConnectorPunctuation:
            case UnicodeCategory.OtherPunctuation:
            case UnicodeCategory.InitialQuotePunctuation:
            case UnicodeCategory.FinalQuotePunctuation:
                return character.IsBmp && PunctuationWithMark.Contains((char)character.Value);
            default:
                return true;
        }
    }

    // As in Chromium, such a text has a mark for each glyph, so letters that share a glyph also
    // share the mark.
    private static bool HasOnlyLatinCharacters(string text)
    {
        return !text.AsSpan().ContainsAnyExceptInRange('\0', '\u00FF');
    }

    private static List<float> FindGlyphMiddles(ShapedText shape, string text)
    {
        var middles = new List<float>();
        var position = 0f;
        foreach (var part in shape.Parts)
        {
            for (var i = 0; i < part.Count; i++)
            {
                var advance = part.Glyphs[i].Advance / PartsPerPixel;
                if (CanHaveMark(new Rune(text[part.GetCharacter(i)])))
                {
                    middles.Add(position + (advance / 2));
                }

                position += advance;
            }
        }

        return middles;
    }

    // Several characters can share their glyphs. Each of them then has an equal part of the width.
    private static List<float> FindCharacterMiddles(ShapedText shape, string text)
    {
        var middles = new List<float>();
        var position = 0f;
        var groupWidth = 0f;
        var groupStart = shape.IsRightToLeft
            ? shape.End
            : shape.Start;
        for (var partIndex = 0; partIndex < shape.Parts.Length; partIndex++)
        {
            var part = shape.Parts[partIndex];
            for (var i = 0; i < part.Count; i++)
            {
                var character = part.GetCharacter(i);
                groupWidth += part.Glyphs[i].Advance / PartsPerPixel;
                if (i + 1 < part.Count && part.GetCharacter(i + 1) == character)
                {
                    continue;
                }

                // The characters of invisible glyphs belong to the next visible one. They must not
                // be counted for each glyph again.
                if (groupWidth == 0)
                {
                    continue;
                }

                var groupEnd = shape.IsRightToLeft
                    ? character
                    : FindNextCharacter(shape, partIndex, i);
                var count = TextElements.Count(text.AsSpan()[Math.Min(groupStart, groupEnd)..Math.Max(groupStart, groupEnd)]);
                if (count == 0)
                {
                    continue;
                }

                AddMiddles(middles, position, groupWidth, count, CanHaveMark(GetRune(text, character)));
                position += groupWidth;
                groupStart = groupEnd;
                groupWidth = 0;
            }
        }

        return middles;
    }

    // The first character after a glyph in text from left to right
    private static int FindNextCharacter(ShapedText shape, int partIndex, int glyphIndex)
    {
        var part = shape.Parts[partIndex];
        if (glyphIndex + 1 < part.Count)
        {
            return part.GetCharacter(glyphIndex + 1);
        }

        for (var i = partIndex + 1; i < shape.Parts.Length; i++)
        {
            if (shape.Parts[i].Count > 0)
            {
                return shape.Parts[i].GetCharacter(0);
            }
        }

        return shape.End;
    }

    private static void AddMiddles(List<float> middles, float position, float groupWidth, int count, bool hasMark)
    {
        if (!hasMark)
        {
            return;
        }

        var width = groupWidth / count;
        for (var i = 0; i < count; i++)
        {
            middles.Add(position + (width * i) + (width / 2));
        }
    }

    // Half of a surrogate pair does not have a mark.
    private static Rune GetRune(string text, int index)
    {
        return Rune.TryGetRuneAt(text, index, out var character)
            ? character
            : new Rune('\0');
    }
}
