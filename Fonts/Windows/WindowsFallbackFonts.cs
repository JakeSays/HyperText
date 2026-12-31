// Copyright (c) 2006, 2007, 2008, 2009, 2010, 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using HarfBuzzSharp;
using HyperText.Layout.Text;

namespace HyperText.Fonts.Windows;

// Chooses the families for characters that the fonts of a style lack. DirectWrite only decides if
// none of them has the character.
internal sealed class WindowsFallbackFonts
{
    private const string ResourceName = "WindowsFonts.txt";
    private const char CommentMark = '#';
    private const string Arabic = "Arab";
    private const string Nastaliq = "Aran";
    private const string Hebrew = "Hebr";
    private const string Han = "Hani";
    private const string Japanese = "Kana";
    private const string Korean = "Hang";
    private const string SimplifiedChinese = "Hans";
    private const string TraditionalChinese = "Hant";
    private const string ColorfulEmoji = "Zsye";
    private const string SimpleEmoji = "Zsym";
    private const string Signs = "Sign";
    private const string Formulas = "Zmth";
    private const string ManyScripts = "Wide";
    private const string ManyIdeographs = "WideHani";

    // The blocks of Unicode with signs that belong to all scripts
    private static readonly (int Start, int End, string Fonts)[] SignBlocks =
    [
        (0x2190, 0x23FF, Formulas),
        (0x25A0, 0x25FF, Formulas),
        (0x2600, 0x27BF, Signs),
        (0x27C0, 0x27FF, Formulas),
        (0x2900, 0x2AFF, Formulas),
        (0x2B00, 0x2BFF, Signs),
        (0x10330, 0x1034F, Signs),
        (0x1D400, 0x1D7FF, Formulas),
        (0x1EE00, 0x1EEFF, Formulas),
        (0x1F0A0, 0x1F0FF, Signs),
        (0x1F100, 0x1F1FF, SimpleEmoji),
        (0x1F300, 0x1F5FF, Signs),
        (0x1F600, 0x1F64F, SimpleEmoji),
        (0x1F680, 0x1F77F, Signs),
        (0x1F780, 0x1F7FF, Formulas),
    ];

    private static readonly Lazy<Dictionary<string, ImmutableArray<string>>> Families = new(Load);

    private readonly Func<string, bool> _isInstalled;

    // The language of the system. The font for ideographs depends on it if the language of the text
    // does not have any.
    private readonly string _systemLanguageName;
    private readonly AsianLanguage _systemLanguage;

    // The first installed family for each script
    private readonly Dictionary<string, string?> _installedFamilies = [];

    public WindowsFallbackFonts(Func<string, bool> isInstalled, string systemLanguage)
    {
        _isInstalled = isInstalled;
        _systemLanguageName = systemLanguage;
        _systemLanguage = AsianLanguages.Find(systemLanguage);
    }

    // The families to try, from the best one to the last one
    public List<string> FindFamilies(FallbackRequest request)
    {
        var families = new List<string>();
        var script = FindScript(request);
        if (FindFamily(request, script) is { } family)
        {
            families.Add(family);
        }

        var others = script == Han
            ? ManyIdeographs
            : ManyScripts;
        families.AddRange(Families.Value[others]);
        return families;
    }

    // The language for the search of DirectWrite. For ideographs, simplified Chinese is the best
    // guess if neither the text nor the system has one.
    public string FindLanguage(FallbackRequest request)
    {
        if (UnicodeFunctions.Default.GetScript(request.Character) != Script.Han)
        {
            return request.Language.Length > 0
                ? request.Language
                : _systemLanguageName;
        }

        if (AsianLanguages.Find(request.Language) is not AsianLanguage.None)
        {
            return request.Language;
        }

        return _systemLanguage is AsianLanguage.None
            ? "zh-Hans"
            : _systemLanguageName;
    }

    private static string FindFamilyOfPlane(int character, AsianLanguage language)
    {
        const int PlaneSize = 0x10000;
        const int FirstNewIdeograph = 0x2EBF0;
        const int LastNewIdeograph = 0x2EE5F;
        const string NewIdeographs = "SimSun-ExtG";
        return (character / PlaneSize) switch
        {
            1 => "Code2001",
            2 when character is >= FirstNewIdeograph and <= LastNewIdeograph => NewIdeographs,
            2 when language is AsianLanguage.TraditionalChinese => "PMingLiU-ExtB",
            2 => "SimSun-ExtB",
            3 => NewIdeographs,
            _ => "Lucida Sans Unicode",
        };
    }

    private static Dictionary<string, ImmutableArray<string>> Load()
    {
        using var stream = typeof(WindowsFallbackFonts).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var families = new Dictionary<string, ImmutableArray<string>>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && line[0] != CommentMark)
            {
                var separator = line.IndexOf(' ');
                families.Add(line[..separator], [.. line[(separator + 1)..].Split(", ")]);
            }
        }

        return families;
    }

    // The fonts for the block of a sign, or null if the character is not a sign
    private static string? FindSigns(int character)
    {
        foreach (var (start, end, fonts) in SignBlocks)
        {
            if (character >= start && character <= end)
            {
                return fonts;
            }
        }

        return null;
    }

    private string? FindFamily(FallbackRequest request, string? script)
    {
        const int LastOfFirstPlane = 0xFFFF;
        const string MonospaceFamily = "Courier New";
        if (request.IsEmoji || EmojiScanner.IsEmoji(request.Character) || FindSigns(request.Character) is not null)
        {
            return FindInstalled(script!);
        }

        if (request.Character <= LastOfFirstPlane)
        {
            if (request.IsMonospace && script is Arabic or Nastaliq or Hebrew)
            {
                return MonospaceFamily;
            }

            // Simplified Chinese is the best guess if neither the text nor the system has a
            // language.
            var usedScript = script == Han
                ? SimplifiedChinese
                : script;
            if (usedScript is not null && FindInstalled(usedScript) is { } family)
            {
                return family;
            }
        }

        return FindFamilyOfPlane(request.Character, _systemLanguage);
    }

    // The code of the script, or null if it is unknown
    private string? FindScript(FallbackRequest request)
    {
        const int FirstFullwidth = 0xFF01;
        const int LastFullwidth = 0xFF5E;
        var character = request.Character;
        if (request.IsEmoji)
        {
            return ColorfulEmoji;
        }

        if (EmojiScanner.IsEmoji(character))
        {
            return SimpleEmoji;
        }

        if (FindSigns(character) is { } signs)
        {
            return signs;
        }

        if (character is >= FirstFullwidth and <= LastFullwidth)
        {
            return FindScriptOfIdeographs(request.Language);
        }

        var script = LikelyScripts.Find(character);
        return script switch
        {
            Han => FindScriptOfIdeographs(request.Language),
            Arabic when FontScripts.Find(request.Language) is FontScript.Nastaliq => Nastaliq,
            _ => script,
        };
    }

    private string FindScriptOfIdeographs(string language)
    {
        var textLanguage = AsianLanguages.Find(language);
        var usedLanguage = textLanguage is AsianLanguage.None
            ? _systemLanguage
            : textLanguage;
        return usedLanguage switch
        {
            AsianLanguage.None => Han,
            AsianLanguage.Japanese => Japanese,
            AsianLanguage.Korean => Korean,
            AsianLanguage.SimplifiedChinese => SimplifiedChinese,
            AsianLanguage.TraditionalChinese => TraditionalChinese,
            _ => throw new InvalidOperationException($"The language {usedLanguage} is not defined."),
        };
    }

    private string? FindInstalled(string script)
    {
        if (!_installedFamilies.TryGetValue(script, out var family))
        {
            if (Families.Value.TryGetValue(script, out var candidates))
            {
                foreach (var candidate in candidates)
                {
                    if (_isInstalled(candidate))
                    {
                        family = candidate;
                        break;
                    }
                }
            }

            _installedFamilies.Add(script, family);
        }

        return family;
    }
}
