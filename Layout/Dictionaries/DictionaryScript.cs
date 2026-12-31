// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using HyperText.Layout.Text;

namespace HyperText.Layout.Dictionaries;

// A script that lacks spaces between the words, and the properties of its words. All characters are
// pairs of the first and the last one of a range.
internal sealed class DictionaryScript
{
    // The mark for an abbreviation, and the one for a repeated word. Both belong to the word before
    // them.
    public const char ThaiAbbreviation = '\u0E2F';
    public const char ThaiRepetition = '\u0E46';

    private const int UsualRootLimit = 3;
    private const int UsualPrefixLimit = 3;
    private const int UsualMinimumLength = 4;

    // The first character of all scripts here, and the last one
    private const char First = '\u0E00';
    private const char Last = '\uAA7F';

    private static readonly DictionaryScript Thai = new(
        "thaidict.dict",
        "\u0E00\u0E7F",
        "\u0E01\u0E2E\u0E40\u0E44",
        "\u0E31\u0E31\u0E40\u0E44",
        UsualMinimumLength + 1);

    private static readonly DictionaryScript Lao = new(
        "laodict.dict",
        "\u0E80\u0EFF",
        "\u0E81\u0EAE\u0EDC\u0EDD\u0EC0\u0EC4",
        "\u0EC0\u0EC4",
        UsualMinimumLength);

    private static readonly DictionaryScript Burmese = new(
        "burmesedict.dict",
        "\u1000\u109F\uA9E0\uA9FF\uAA60\uAA7F",
        "\u1000\u102A",
        "",
        UsualMinimumLength);

    private static readonly DictionaryScript Khmer = new(
        "khmerdict.dict",
        "\u1780\u17FF",
        "\u1780\u17B3",
        "\u17D2\u17D2",
        UsualMinimumLength)
    {
        RootLimit = 10,
        PrefixLimit = 5,
    };

    private readonly string _characters;
    private readonly string _wordStarts;

    // The characters that cannot be the last one of a word
    private readonly string _excludedWordEnds;

    private readonly Lazy<WordDictionary> _dictionary;

    public WordDictionary Dictionary => _dictionary.Value;

    // Shorter texts do not contain two words.
    public int MinimumLength { get; }

    // Characters that are not a word become a part of the word before them if this is shorter.
    public int RootLimit { get; private set; } = UsualRootLimit;

    // The same, but only if they do not have this many characters in common with a word.
    public int PrefixLimit { get; private set; } = UsualPrefixLimit;

    public bool HasSuffixes => this == Thai;

    private DictionaryScript(string resourceName, string characters, string wordStarts, string excludedWordEnds, int minimumLength)
    {
        _characters = characters;
        _wordStarts = wordStarts;
        _excludedWordEnds = excludedWordEnds;
        _dictionary = new Lazy<WordDictionary>(() => WordDictionary.Load(resourceName));
        MinimumLength = minimumLength;
    }

    // Whether the text can contain characters of these scripts. This is quick, and most texts do
    // not.
    public static bool CanContainWords(ReadOnlySpan<char> text)
    {
        return text.IndexOfAnyInRange(First, Last) >= 0;
    }

    // Returns null for all characters outside of the words of these scripts, for example digits.
    public static DictionaryScript? Find(char character)
    {
        var script = character switch
        {
            < First or > Last => null,
            <= '\u0E7F' => Thai,
            <= '\u0EFF' => Lao,
            >= '\u1780' and <= '\u17FF' => Khmer,
            _ => Burmese,
        };
        return script is not null && script.Contains(character)
            ? script
            : null;
    }

    public static bool IsMark(char character)
    {
        return char.GetUnicodeCategory(character)
            is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
    }

    public static bool IsSuffix(char character)
    {
        return character is ThaiAbbreviation or ThaiRepetition;
    }

    public bool Contains(char character)
    {
        return IsInRanges(_characters, character) && LineBreakClasses.Find(character) is LineBreakClass.ComplexContext;
    }

    public bool CanStartWord(char character)
    {
        return IsInRanges(_wordStarts, character);
    }

    public bool CanEndWord(char character)
    {
        return Contains(character) && !IsInRanges(_excludedWordEnds, character);
    }

    private static bool IsInRanges(string ranges, char character)
    {
        for (var i = 0; i < ranges.Length; i += 2)
        {
            if (character >= ranges[i] && character <= ranges[i + 1])
            {
                return true;
            }
        }

        return false;
    }
}
