// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Layout.Text;

namespace HyperText.Painting.Fonts;

// Finds the script for a language, as far as it matters for the default fonts.
internal static class FontScripts
{
    // The languages of each script, and the code of the script itself
    private static readonly FrozenDictionary<string, FontScript> Scripts = Create(
        (FontScript.Arabic, "arab ar aeb arq ary arz azb bal bej bqi brh cja cjm ckb dcc doi dyo fa gba gbz gjk gju glk haz hnd hno khw ku kvx kxp lah "
            + "lki lrc luz mfa mvy mzn prd prs ps rmt sdh sd shi skr sus swb syr ttt ug zdj"),
        (FontScript.Nastaliq, "aran ks ur"),
        (FontScript.Cyrillic, "cyrl ab ady av ba be bg ce inh kbd kk krc kum ky lez mdf mk mn myv os ru sah sr tg tt tyv udm uk uz"),
        (FontScript.Devanagari, "deva hi kok mai mr ne sa"),
        (FontScript.Greek, "grek el"));

    // The most specific part of the language decides, so parts are removed from the end until one of them is known.
    public static FontScript Find(string language)
    {
        if (language.Length == 0)
        {
            return FontScript.Common;
        }

        switch (AsianLanguages.Find(language))
        {
            case AsianLanguage.None:
                break;
            case AsianLanguage.Japanese:
                return FontScript.Japanese;
            case AsianLanguage.Korean:
                return FontScript.Korean;
            case AsianLanguage.SimplifiedChinese:
                return FontScript.SimplifiedChinese;
            case AsianLanguage.TraditionalChinese:
                return FontScript.TraditionalChinese;
            default:
                throw new InvalidOperationException("The language is not defined.");
        }

        var parts = language.Split('-', '_');
        for (var i = parts.Length - 1; i >= 0; i--)
        {
            // The first part is the language, and all others only matter if they are a script.
            const int ScriptLength = 4;
            if ((i == 0 || parts[i].Length == ScriptLength) && Scripts.TryGetValue(parts[i], out var script))
            {
                return script;
            }

            // Arabic in Latin letters, as in "ar-Latn", looks like all other text.
            if (AsianLanguages.IsOtherScript(parts[i]))
            {
                return FontScript.Common;
            }
        }

        return FontScript.Common;
    }

    private static FrozenDictionary<string, FontScript> Create(params ReadOnlySpan<(FontScript Script, string Names)> entries)
    {
        var scripts = new Dictionary<string, FontScript>();
        foreach (var entry in entries)
        {
            foreach (var name in entry.Names.Split(' '))
            {
                scripts.Add(name, entry.Script);
            }
        }

        return scripts.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}
