// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Text;

// The properties "letter-spacing" and "word-spacing".
internal readonly struct LetterSpacing
{
    private readonly int _letterSpacing;
    private readonly int _wordSpacing;

    public bool IsNone => _letterSpacing == 0 && _wordSpacing == 0;

    private LetterSpacing(float letterSpacing, float wordSpacing)
    {
        _letterSpacing = (int)MathF.Round(letterSpacing * ShapedText.AdvancePartsPerPixel);
        _wordSpacing = (int)MathF.Round(wordSpacing * ShapedText.AdvancePartsPerPixel);
    }

    public static LetterSpacing Create(ComputedStyle style)
    {
        return new LetterSpacing(
            Resolve(style.Font.LetterSpacing, style.Font.FontSize),
            Resolve(style.Font.WordSpacing, style.Font.FontSize));
    }

    // The width of a space with all distances. The width of a tab can be a multiple of it.
    public static float GetSpaceWidth(ComputedStyle style, float spaceWidth)
    {
        return spaceWidth + GetLetterDistance(style) + Resolve(style.Font.WordSpacing, style.Font.FontSize);
    }

    public static float GetLetterDistance(ComputedStyle style)
    {
        return Resolve(style.Font.LetterSpacing, style.Font.FontSize);
    }

    // A space at the start of the text only gets the distance between words if the block does not
    // remove such spaces.
    public ShapedText Apply(ShapedText shape, string text, bool allowsFirstSpace)
    {
        if (IsNone)
        {
            return shape;
        }

        var letterSpacing = _letterSpacing;
        var wordSpacing = _wordSpacing;
        return shape.AddSpacing(GetSpacing);

        GlyphSpacing GetSpacing(int index, bool isCursive)
        {
            var character = text[index];
            var isSpace = character is ' ' or '\n' or '\u00A0';
            var spacing = 0;
            if (isSpace || (!isCursive && !IsInvisible(character)))
            {
                spacing += letterSpacing;
            }

            if (isSpace && (allowsFirstSpace || index > 0 || character == '\u00A0'))
            {
                spacing += wordSpacing;
            }

            return new GlyphSpacing(0, spacing);
        }
    }

    private static float Resolve(StyleLength spacing, float fontSize)
    {
        return spacing.IsKeyword
            ? 0
            : spacing.ToSingle(fontSize);
    }

    // The characters that browsers ignore by default, and a few others that never have a width. As
    // in Chrome, control characters count as visible. See
    // https://www.unicode.org/reports/tr44/#Default_Ignorable_Code_Point.
    private static bool IsInvisible(char character)
    {
        return character is
            '\f' or
            '\r' or
            '\u00AD' or
            '\u034F' or
            '\u061C' or
            '\u115F' or
            '\u1160' or
            '\u17B4' or
            '\u17B5' or
            (>= '\u180B' and <= '\u180F') or
            (>= '\u200B' and <= '\u200F') or
            (>= '\u202A' and <= '\u202E') or
            (>= '\u2060' and <= '\u206F') or
            '\u3164' or
            (>= '\uFE00' and <= '\uFE0F') or
            '\uFEFF' or
            '\uFFA0' or
            (>= '\uFFF0' and <= '\uFFF8') or
            '\uFFFC';
    }
}
