// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Frozen;

namespace HyperText.Layout.Text;

// Finds the language of a text with ideographs from the value of the attribute "lang".
internal static class AsianLanguages
{
    // The number of letters in the code of a script, such as "Hant"
    private const int ScriptLength = 4;

    // The codes of all other scripts that Chromium distinguishes
    private static readonly FrozenSet<string> OtherScripts =
        ("arab aran armn bali batk beng blis bopo brah brai bugi buhd cans cham cher cirt copt cprt cyrl cyrs deva dsrt egyd egyh egyp ethi geok geor "
            + "glag goth grek gujr guru hani hano hebr hmng hung inds ital java kali khar khmr knda laoo latf latg latn lepc limb lina linb mand maya "
            + "mero mlym mong mymr nkoo ogam orkh orya osma perm phag phnx plrd qaai roro runr sara shaw sinh sylo syrc syre syrj syrn tagb tale talu "
            + "taml telu teng tfng tglg thaa thai tibt ugar vaii visp xpeo xsux yiii zxxx zyyy")
        .Split(' ')
        .ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    // The most specific part of the name decides, so parts are removed from the end until one of
    // them is known.
    public static AsianLanguage Find(string language)
    {
        var name = language.AsSpan();
        while (!name.IsEmpty)
        {
            if (FindName(name) is var result && result is not AsianLanguage.None)
            {
                return result;
            }

            var separator = name.LastIndexOfAny('-', '_');
            if (separator < 0)
            {
                break;
            }

            var part = name[(separator + 1)..];
            if (part.Length == ScriptLength && FindScript(part) is var script && script is not AsianLanguage.None)
            {
                return script;
            }

            // Chinese in Latin letters, as in "zh-Latn", does not contain any ideographs.
            if (IsOtherScript(part))
            {
                return AsianLanguage.None;
            }

            name = name[..separator];
        }

        return AsianLanguage.None;
    }

    // Whether a part of the name of a language is the code of a script with letters instead of
    // ideographs.
    public static bool IsOtherScript(ReadOnlySpan<char> part)
    {
        return part.Length == ScriptLength && OtherScripts.GetAlternateLookup<ReadOnlySpan<char>>().Contains(part);
    }

    private static AsianLanguage FindName(ReadOnlySpan<char> name)
    {
        const int MaximumLength = 6;
        if (name.Length > MaximumLength)
        {
            return AsianLanguage.None;
        }

        var lowerName = (Span<char>)stackalloc char[MaximumLength];
        var length = name.ToLowerInvariant(lowerName);
        lowerName.Replace('_', '-');
        return lowerName[..length] switch
        {
            "ja" => AsianLanguage.Japanese,
            "ko" => AsianLanguage.Korean,
            "zh" => AsianLanguage.SimplifiedChinese,
            "cdo" => AsianLanguage.SimplifiedChinese,
            "cjy" => AsianLanguage.SimplifiedChinese,
            "cmn" => AsianLanguage.SimplifiedChinese,
            "cpx" => AsianLanguage.SimplifiedChinese,
            "czh" => AsianLanguage.SimplifiedChinese,
            "czo" => AsianLanguage.SimplifiedChinese,
            "gan" => AsianLanguage.SimplifiedChinese,
            "hsn" => AsianLanguage.SimplifiedChinese,
            "mnp" => AsianLanguage.SimplifiedChinese,
            "wuu" => AsianLanguage.SimplifiedChinese,
            "hak" => AsianLanguage.TraditionalChinese,
            "lzh" => AsianLanguage.TraditionalChinese,
            "nan" => AsianLanguage.TraditionalChinese,
            "yue" => AsianLanguage.TraditionalChinese,
            "zh-hk" => AsianLanguage.TraditionalChinese,
            "zh-mo" => AsianLanguage.TraditionalChinese,
            "zh-tw" => AsianLanguage.TraditionalChinese,
            "zh-hak" => AsianLanguage.TraditionalChinese,
            "zh-lzh" => AsianLanguage.TraditionalChinese,
            "zh-nan" => AsianLanguage.TraditionalChinese,
            "zh-yue" => AsianLanguage.TraditionalChinese,
            _ => AsianLanguage.None,
        };
    }

    private static AsianLanguage FindScript(ReadOnlySpan<char> script)
    {
        var lowerScript = (Span<char>)stackalloc char[ScriptLength];
        script.ToLowerInvariant(lowerScript);
        return lowerScript switch
        {
            "jpan" => AsianLanguage.Japanese,
            "hira" => AsianLanguage.Japanese,
            "kana" => AsianLanguage.Japanese,
            "hrkt" => AsianLanguage.Japanese,
            "kore" => AsianLanguage.Korean,
            "hang" => AsianLanguage.Korean,
            "hans" => AsianLanguage.SimplifiedChinese,
            "hant" => AsianLanguage.TraditionalChinese,
            _ => AsianLanguage.None,
        };
    }
}
