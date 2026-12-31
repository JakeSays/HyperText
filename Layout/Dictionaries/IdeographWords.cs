// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Layout.Dictionaries;

// Finds the words in Chinese and Japanese text. Of all ways to divide a text into words of the
// dictionary, the one with the lowest cost wins.
internal sealed class IdeographWords : IWordFinder
{
    private const int MaximumWordLength = 20;

    // The cost of a single character that is not in the dictionary
    private const int UnknownCost = 255;

    // The usual cost of a word in the syllabary for foreign words, for each length up to 8
    // characters
    private const int MaximumKatakanaLength = 20;
    private static readonly int[] KatakanaCosts = [8192, 984, 408, 240, 204, 252, 300, 372, 480];

    private readonly List<int> _breaks = [];
    private readonly int _end;
    private int _next;

    private IdeographWords(int end)
    {
        _end = end;
    }

    // Returns null if the part of the text does not have characters of these languages.
    public static IdeographWords? Create(ReadOnlySpan<char> text, int start, int end)
    {
        IdeographWords? words = null;
        var index = start;
        while (index < end)
        {
            var length = GetCharacterLength(text, index, end);
            if (length == 0)
            {
                index++;
                continue;
            }

            var runEnd = index;
            while (runEnd < end && length > 0)
            {
                runEnd += length;
                length = GetCharacterLength(text, runEnd, end);
            }

            words ??= new IdeographWords(end);
            words.Divide(text, index, runEnd);
            index = runEnd;
        }

        return words;
    }

    public int FindNext(ReadOnlySpan<char> text)
    {
        if (_next == _breaks.Count)
        {
            return _end;
        }

        _next++;
        return _breaks[_next - 1];
    }

    // The length of an ideograph, or of a letter of the two Japanese syllabaries. The result is
    // zero for all other characters.
    private static int GetCharacterLength(ReadOnlySpan<char> text, int index, int end)
    {
        if (index >= end)
        {
            return 0;
        }

        if (char.IsHighSurrogate(text[index]) && index + 1 < end && char.IsLowSurrogate(text[index + 1]))
        {
            return IsWordCharacter(char.ConvertToUtf32(text[index], text[index + 1]))
                ? 2
                : 0;
        }

        return IsWordCharacter(text[index])
            ? 1
            : 0;
    }

    private static bool IsWordCharacter(int character)
    {
        return character
            is >= 0x4E00 and <= 0x9FFF
            or >= 0x3041 and <= 0x3096
            or >= 0x309D and <= 0x309F
            or >= 0x30A1 and <= 0x30FA
            or >= 0x30FC and <= 0x30FF
            or >= 0x3400 and <= 0x4DBF
            or >= 0x2E80 and <= 0x2E99
            or >= 0x2E9B and <= 0x2EF3
            or >= 0x2F00 and <= 0x2FD5
            or 0x3005 or 0x3007
            or >= 0x3021 and <= 0x3029
            or >= 0x3038 and <= 0x303B
            or >= 0x31F0 and <= 0x31FF
            or >= 0x32D0 and <= 0x32FE
            or >= 0x3300 and <= 0x3357
            or >= 0xF900 and <= 0xFA6D
            or >= 0xFA70 and <= 0xFAD9
            or >= 0xFF66 and <= 0xFF9F
            or >= 0x1AFF0 and <= 0x1B122
            or 0x1B132 or 0x1B155 or 0x1F200
            or >= 0x1B150 and <= 0x1B152
            or >= 0x1B164 and <= 0x1B167
            or >= 0x20000 and <= 0x3FFFD;
    }

    private static bool IsKatakana(char character)
    {
        const char MiddleDot = '\u30FB';
        return character is (>= '\u30A1' and <= '\u30FE' and not MiddleDot) or (>= '\uFF66' and <= '\uFF9F');
    }

    // Narrow marks that change the sound of the letter before them
    private static bool IsSoundMark(char character)
    {
        const char VoicedMark = '\uFF9E';
        const char SemiVoicedMark = '\uFF9F';
        return character is VoicedMark or SemiVoicedMark;
    }

    // Whether the usual form of the character before the place is a letter for foreign words.
    private static bool FollowsKatakana(ReadOnlySpan<char> text, int place)
    {
        var start = place - 1;
        while (start > 0 && IsSoundMark(text[start]))
        {
            start--;
        }

        return start >= 0
            && !char.IsSurrogate(text[start])
            && text[start..place].ToString().Normalize(NormalizationForm.FormKC) is [.., var last]
            && IsKatakana(last);
    }

    // The dictionary only contains the usual forms of characters. The places are those of the
    // characters in the original text.
    private static string Normalize(ReadOnlySpan<char> text, int start, int end, List<int> places)
    {
        var result = new StringBuilder(end - start);
        var index = start;
        while (index < end)
        {
            var next = index + GetCharacterLength(text, index, end);
            while (next < end && IsSoundMark(text[next]))
            {
                next++;
            }

            var part = text[index..next].ToString();
            if (part.IsNormalized(NormalizationForm.FormKC))
            {
                result.Append(part);
                for (var i = index; i < next; i++)
                {
                    places.Add(i);
                }
            }
            else
            {
                result.Append(part.Normalize(NormalizationForm.FormKC));
                while (places.Count < result.Length)
                {
                    places.Add(index);
                }
            }

            index = next;
        }

        places.Add(end);
        return result.ToString();
    }

    private void Divide(ReadOnlySpan<char> text, int start, int end)
    {
        var places = new List<int>(end - start + 1);
        var normalizedText = Normalize(text, start, end, places);
        var previousWords = FindBestWords(normalizedText, FollowsKatakana(text, start));
        var firstBreak = _breaks.Count;
        for (var i = previousWords[normalizedText.Length]; i > 0; i = previousWords[i])
        {
            // A character that stands for several ones cannot have a break inside.
            var place = places[i];
            if (place > start && place < end && (_breaks.Count == firstBreak || _breaks[^1] != place))
            {
                _breaks.Add(place);
            }
        }

        _breaks.Reverse(firstBreak, _breaks.Count - firstBreak);
    }

    // For each place in the text, finds the start of the last word before it in the best division
    // of the text up to there. The second argument is true if a letter for foreign words precedes
    // the text.
    private static int[] FindBestWords(string text, bool isAfterKatakana)
    {
        var dictionary = IdeographDictionary.Instance;
        var costs = new int[text.Length + 1];
        Array.Fill(costs, int.MaxValue);
        costs[0] = 0;
        var previousWords = new int[text.Length + 1];
        Span<int> lengths = stackalloc int[MaximumWordLength + 1];
        Span<int> wordCosts = stackalloc int[MaximumWordLength + 1];
        for (var i = 0; i < text.Length; i++)
        {
            if (costs[i] == int.MaxValue)
            {
                // As in ICU, this place does not have an influence on the next one.
                continue;
            }

            var characterLength = char.IsSurrogatePair(text, i)
                ? 2
                : 1;
            var word = text.AsSpan(i, int.Min(MaximumWordLength, text.Length - i));
            var count = dictionary.FindWords(word, lengths[..MaximumWordLength], wordCosts);
            if (count == 0 || lengths[0] != characterLength)
            {
                lengths[count] = characterLength;
                wordCosts[count] = UnknownCost;
                count++;
            }

            for (var j = 0; j < count; j++)
            {
                AddWord(i, lengths[j], wordCosts[j]);
            }

            // Words in this syllabary are often missing in the dictionary, so all neighboring
            // letters together can also be a word.
            var isKatakana = IsKatakana(text[i]);
            if (isKatakana && !isAfterKatakana)
            {
                var length = 1;
                while (i + length < text.Length && length < MaximumKatakanaLength && IsKatakana(text[i + length]))
                {
                    length++;
                }

                if (length < MaximumKatakanaLength)
                {
                    var cost = length < KatakanaCosts.Length
                        ? KatakanaCosts[length]
                        : KatakanaCosts[0];
                    AddWord(i, length, cost);
                }
            }

            isAfterKatakana = isKatakana;
        }

        return previousWords;

        void AddWord(int start, int length, int cost)
        {
            var newCost = costs[start] + cost;
            if (newCost < costs[start + length])
            {
                costs[start + length] = newCost;
                previousWords[start + length] = start;
            }
        }
    }
}
