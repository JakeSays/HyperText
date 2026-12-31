// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace HyperText.Layout.Hyphenation;

// Finds the hyphenation patterns for the language of a text. Each file is only read when the first
// text needs it.
internal static class HyphenationLanguages
{
    private const string ResourcePrefix = "hyph-";
    private const string ResourceSuffix = ".hyb";

    // As in Chrome, "en" alone selects the American patterns, and most countries select the British
    // ones.
    private const string English = "en";
    private const string AmericanEnglish = "en-us";

    // Languages with the patterns of another one. The table of Android contains the same entries.
    private static readonly FrozenDictionary<string, string> Substitutes = new Dictionary<string, string>
    {
        ["en-AS"] = AmericanEnglish,
        ["en-GU"] = AmericanEnglish,
        ["en-MH"] = AmericanEnglish,
        ["en-MP"] = AmericanEnglish,
        ["en-PR"] = AmericanEnglish,
        ["en-UM"] = AmericanEnglish,
        ["en-VI"] = AmericanEnglish,
        [English] = "en-gb",

        // The rules since 1996
        ["de"] = "de-1996",
        ["de-LI-1901"] = "de-ch-1901",
        ["no"] = "nb",
        ["mn"] = "mn-cyrl",

        // The Ethiopic script
        ["am"] = "und-ethi",
        ["byn"] = "und-ethi",
        ["gez"] = "und-ethi",
        ["ti"] = "und-ethi",
        ["wal"] = "und-ethi",

        // The patterns of most Indian languages only depend on the script.
        ["und-Beng"] = "bn",
        ["und-Deva"] = "hi",
        ["und-Gujr"] = "gu",
        ["und-Guru"] = "pa",
        ["und-Knda"] = "kn",
        ["und-Mlym"] = "ml",
        ["und-Orya"] = "or",
        ["und-Taml"] = "ta",
        ["und-Telu"] = "te",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, string> ResourceNames = FindResources();
    private static readonly ConcurrentDictionary<string, HyphenationPatterns> LoadedPatterns = new();

    // Returns null if the language does not have patterns.
    public static HyphenationPatterns? Find(string language)
    {
        var name = FindName(language);
        return ResourceNames.TryGetValue(name, out var resourceName)
            ? LoadedPatterns.GetOrAdd(resourceName, static key => HyphenationPatterns.Load(GetLanguage(key), key))
            : null;
    }

    private static FrozenDictionary<string, string> FindResources()
    {
        var names = new Dictionary<string, string>();
        foreach (var name in typeof(HyphenationLanguages).Assembly.GetManifestResourceNames())
        {
            if (name.StartsWith(ResourcePrefix, StringComparison.Ordinal) && name.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            {
                names.Add(GetLanguage(name), name);
            }
        }

        return names.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static string GetLanguage(string resourceName)
    {
        return resourceName[ResourcePrefix.Length..^ResourceSuffix.Length];
    }

    // Leaves out the last part of the language until the rest is known.
    private static string FindName(string language)
    {
        if (language.Equals(English, StringComparison.OrdinalIgnoreCase))
        {
            return AmericanEnglish;
        }

        var name = language;
        while (true)
        {
            if (Substitutes.TryGetValue(name, out var substitute))
            {
                return substitute;
            }

            var separator = name.LastIndexOf('-');
            if (separator <= 0 || ResourceNames.ContainsKey(name))
            {
                return name;
            }

            name = name[..separator];
        }
    }
}
