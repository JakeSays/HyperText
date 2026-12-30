// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HarfBuzzSharp;

namespace HyperText.Painting.Fonts;

// Many punctuation marks and signs belong to several scripts, but most of their blocks in Unicode belong to a single one. This is a good hint for
// the choice of a font.
internal static class LikelyScripts
{
    private const string Arabic = "Arab";
    private const string Han = "Hani";
    private const string Katakana = "Kana";

    // The first and the last character of each block, and the code of its script
    private static readonly (int Start, int End, string Script)[] Blocks =
    [
        (0x0370, 0x03FF, "Grek"),
        (0x0530, 0x058F, "Armn"),
        (0x0600, 0x06FF, Arabic),
        (0x0750, 0x077F, Arabic),
        (0x0870, 0x08FF, Arabic),
        (0x0900, 0x097F, "Deva"),
        (0x0C80, 0x0CFF, "Knda"),
        (0x0E00, 0x0E7F, "Thai"),
        (0x10A0, 0x10FF, "Geor"),
        (0x3000, 0x303F, Han),
        (0x3040, 0x30FF, Katakana),
        (0xFB50, 0xFDFF, Arabic),
        (0xFE70, 0xFEFF, Arabic),
        (0x10330, 0x1034F, "Goth"),
        (0x10EC0, 0x10EFF, Arabic),
    ];

    // Whether the character belongs to a single script, in contrast to most signs.
    public static bool IsLetter(int character)
    {
        var script = UnicodeFunctions.Default.GetScript(character);
        return script != Script.Common && script != Script.Inherited && script != Script.Unknown;
    }

    // The code of the script as in ISO 15924, or null if nothing tells one.
    public static string? Find(int character)
    {
        if (IsLetter(character))
        {
            return UnicodeFunctions.Default.GetScript(character).ToString();
        }

        foreach (var (start, end, blockScript) in Blocks)
        {
            if (character >= start && character <= end)
            {
                return blockScript;
            }
        }

        return null;
    }
}
