// Copyright 2016 Google Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HyperText.Parsing;

// How frequent each encoding is for a top-level domain or a language. The result of a search is one
// score per candidate, or null if nothing is known.
internal sealed class EncodingHintTable
{
    private const string ResourceName = "EncodingHints.txt";
    private const string DomainKeyword = "domain";
    private const string LanguageKeyword = "language";

    private const int MaximumDomainKeyLength = 4;
    private const char LanguageSeparator = '-';
    private const string ChineseLanguage = "zh";
    private const string TraditionalChineseLanguage = "zh-TW";

    private static readonly Lazy<EncodingHintTable> LazyInstance = new(Load);

    // The parts of a language tag that mean traditional characters.
    private static readonly string[] TraditionalChineseParts = ["Hant", "HK", "MO", "TW"];

    private readonly Dictionary<string, byte[]> _domains = [];
    private readonly Dictionary<string, byte[]> _languages = new(StringComparer.OrdinalIgnoreCase);

    public static EncodingHintTable Instance => LazyInstance.Value;

    private EncodingHintTable()
    {
    }

    public byte[]? FindDomain(string topLevelDomain)
    {
        var key = new StringBuilder();
        foreach (var character in topLevelDomain)
        {
            if (char.IsAsciiLetterOrDigit(character) && key.Length < MaximumDomainKeyLength)
            {
                key.Append(char.ToLowerInvariant(character));
            }
        }

        return _domains.GetValueOrDefault(key.ToString());
    }

    // Few regions are in the table. For all others, the hints of the language itself are the second
    // choice.
    public byte[]? FindLanguage(string tag)
    {
        if (_languages.TryGetValue(tag, out var scores))
        {
            return scores;
        }

        var language = IsTraditionalChinese(tag)
            ? TraditionalChineseLanguage
            : GetPrimaryLanguage(tag);
        return _languages.GetValueOrDefault(language);
    }

    public static string GetPrimaryLanguage(string tag)
    {
        return tag.Split(LanguageSeparator)[0];
    }

    public static bool IsTraditionalChinese(string tag)
    {
        var parts = tag.Split(LanguageSeparator);
        return parts[0].Equals(ChineseLanguage, StringComparison.OrdinalIgnoreCase)
            && parts.Any(part => TraditionalChineseParts.Contains(part, StringComparer.OrdinalIgnoreCase));
    }

    // Each line consists of a keyword, a key and the scores that are not zero, such as "domain ax
    // Ascii=157 Utf8=162".
    private static EncodingHintTable Load()
    {
        var table = new EncodingHintTable();
        foreach (var line in EncodingIndex.ReadLines(ResourceName))
        {
            var parts = line.Split(' ');
            var scores = ReadScores(parts.AsSpan(2));
            switch (parts[0])
            {
                case DomainKeyword:
                    table._domains.Add(parts[1], scores);
                    break;
                case LanguageKeyword:
                    table._languages.Add(parts[1], scores);
                    break;
                default:
                    throw new InvalidDataException($"The line '{line}' in {ResourceName} is not valid.");
            }
        }

        return table;
    }

    private static byte[] ReadScores(ReadOnlySpan<string> parts)
    {
        var scores = new byte[EncodingCandidateInfo.Count];
        foreach (var part in parts)
        {
            var separator = part.IndexOf('=');
            var candidate = Enum.Parse<EncodingCandidate>(part.AsSpan(0, separator));
            scores[(int)candidate] = byte.Parse(part.AsSpan(separator + 1), CultureInfo.InvariantCulture);
        }

        return scores;
    }
}
