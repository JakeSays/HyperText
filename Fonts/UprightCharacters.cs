// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// Finds the characters that stay upright in vertical lines while the others are turned. See
// https://www.unicode.org/reports/tr50/.
internal static class UprightCharacters
{
    // Everything before this character is Latin text, except for a few signs that the list
    // contains.
    private const char FirstListed = '\u00A7';

    // The first accent
    private const char FirstMark = '\u0300';

    private static readonly Lazy<CharacterRanges> Characters = new(static () => CharacterRanges.Load(typeof(UprightCharacters).Assembly, "UprightCharacters.txt"));

    // Splits a part of a text where the orientation changes. Accents and the parts of an emoji stay
    // together with the character before them.
    public static List<TextRun> Split(string text, TextRun run)
    {
        var parts = new List<TextRun>();
        var start = run.Start;
        var isUpright = IsUpright(EmojiScanner.GetCharacter(text, start, run.End));
        var index = start;
        while (index < run.End)
        {
            var character = EmojiScanner.GetCharacter(text, index, run.End);
            var isNextUpright = IsUpright(character);
            if (isNextUpright != isUpright)
            {
                parts.Add(run.Slice(start, index, isUpright));
                start = index;
                isUpright = isNextUpright;
            }

            index += EmojiScanner.GetLength(character);
            if (index < run.End && text[index] >= FirstMark)
            {
                var first = index - EmojiScanner.GetLength(character);
                index = first + TextElements.FindLength(text.AsSpan(first, run.End - first));
            }
        }

        parts.Add(run.Slice(start, run.End, isUpright));
        return parts;
    }

    private static bool IsUpright(int character)
    {
        return character >= FirstListed && Characters.Value.Contains(character);
    }
}
