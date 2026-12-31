// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Layout.Dictionaries;

// Finds the phrases in a Japanese text, for "word-break: auto-phrase".
internal sealed class JapanesePhrases : IWordFinder
{
    // The letters of all three scripts, as pairs of the first and the last one of a range
    private static readonly int[] Letters =
    [
        0x2E80, 0x2FD5,
        0x3005, 0x3005,
        0x3007, 0x3007,
        0x3021, 0x3029,
        0x3038, 0x303B,
        0x3041, 0x3096,
        0x309D, 0x309F,
        0x30A1, 0x30FA,
        0x30FC, 0x30FF,
        0x31F0, 0x31FF,
        0x32D0, 0x32FE,
        0x3300, 0x3357,
        0x3400, 0x4DBF,
        0x4E00, 0x9FFF,
        0xF900, 0xFAD9,
        0xFF66, 0xFF9F,
        0x16FE2, 0x16FE3,
        0x16FF0, 0x16FF6,
        0x1AFF0, 0x1AFFE,
        0x1B000, 0x1B122,
        0x1B132, 0x1B132,
        0x1B150, 0x1B152,
        0x1B155, 0x1B155,
        0x1B164, 0x1B167,
        0x1F200, 0x1F200,
        0x20000, 0x323AF,
    ];

    private readonly int _start;
    private readonly int _end;

    // The next character of the text that is not in the list yet
    private int _position;

    // The characters of the current part, and where each one is in the text. Some characters stand
    // for others, for example half-width letters.
    private readonly List<Rune> _characters = [];
    private readonly List<int> _positions = [];
    private bool _isInPart;

    // The number of the character before the next place
    private int _index;

    private JapanesePhrases(int start, int end)
    {
        _start = start;
        _position = start;
        _end = end;
    }

    // Returns null if the part of the text does not have Japanese letters.
    public static JapanesePhrases? Create(ReadOnlySpan<char> text, int start, int end)
    {
        var finder = new JapanesePhrases(start, end);
        return finder.FindPart(text)
            ? finder
            : null;
    }

    public int FindNext(ReadOnlySpan<char> text)
    {
        while (_isInPart || FindPart(text))
        {
            if (!_isInPart)
            {
                _isInPart = true;
                _characters.Clear();
                _positions.Clear();
                _index = 0;
                if (_position > _start && IsClosingMark(ReadBefore(text, _position)))
                {
                    return _position;
                }
            }

            if (FindPhraseEnd(text) is { } phraseEnd)
            {
                return phraseEnd;
            }

            _isInPart = false;
            if (_position < _end && CanFollowPhrase(ReadAfter(text, _position)))
            {
                return _position;
            }
        }

        return _end;
    }

    private static bool IsLetter(Rune character)
    {
        for (var i = 0; i < Letters.Length && character.Value >= Letters[i]; i += 2)
        {
            if (character.Value <= Letters[i + 1])
            {
                return true;
            }
        }

        return false;
    }

    private static Rune ReadAfter(ReadOnlySpan<char> text, int position)
    {
        Rune.DecodeFromUtf16(text[position..], out var character, out _);
        return character;
    }

    private static Rune ReadBefore(ReadOnlySpan<char> text, int position)
    {
        Rune.DecodeLastFromUtf16(text[..position], out var character, out _);
        return character;
    }

    private static bool IsClosingMark(Rune character)
    {
        return Rune.GetUnicodeCategory(character)
            is UnicodeCategory.ConnectorPunctuation
            or UnicodeCategory.DashPunctuation
            or UnicodeCategory.ClosePunctuation
            or UnicodeCategory.FinalQuotePunctuation
            or UnicodeCategory.OtherPunctuation;
    }

    // A phrase also ends before digits, letters of other scripts, and opening brackets.
    private static bool CanFollowPhrase(Rune character)
    {
        return Rune.IsLetter(character)
            || Rune.GetUnicodeCategory(character)
            is UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.LetterNumber
            or UnicodeCategory.InitialQuotePunctuation
            or UnicodeCategory.OpenPunctuation;
    }

    private static bool IsMark(Rune character)
    {
        const int HalfWidthVoicedMark = 0xFF9E;
        const int HalfWidthSemiVoicedMark = 0xFF9F;
        return character.Value is HalfWidthVoicedMark or HalfWidthSemiVoicedMark || Rune.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark;
    }

    // Moves to the next Japanese letter. Returns false if there is not any.
    private bool FindPart(ReadOnlySpan<char> text)
    {
        while (_position < _end)
        {
            Rune.DecodeFromUtf16(text[_position..], out var character, out var length);
            if (IsLetter(character))
            {
                return true;
            }

            _position += length;
        }

        return false;
    }

    // Returns null at the end of the part.
    private int? FindPhraseEnd(ReadOnlySpan<char> text)
    {
        Span<Rune?> window = stackalloc Rune?[PhraseModel.WindowLength];
        while (true)
        {
            var index = _index;
            _index++;
            while (_characters.Count <= index + PhraseModel.LengthBefore && ReadCharacter(text))
            {
            }

            if (index + 1 >= _characters.Count)
            {
                return null;
            }

            // Two characters with the same place in the text cannot have a break between them.
            if (_positions[index] == _positions[index + 1])
            {
                continue;
            }

            for (var i = 0; i < window.Length; i++)
            {
                var characterIndex = index + 1 - PhraseModel.LengthBefore + i;
                window[i] = characterIndex >= 0 && characterIndex < _characters.Count
                    ? _characters[characterIndex]
                    : null;
            }

            if (PhraseModel.Instance.IsPhraseEnd(window))
            {
                return _positions[index + 1];
            }
        }
    }

    // Adds the next letter with its marks to the list, in the form that the model knows. Returns
    // false at the end of the part.
    private bool ReadCharacter(ReadOnlySpan<char> text)
    {
        if (_position >= _end)
        {
            return false;
        }

        var start = _position;
        Rune.DecodeFromUtf16(text[start..], out var character, out var length);
        if (!IsLetter(character))
        {
            return false;
        }

        var end = start + length;
        while (end < _end)
        {
            Rune.DecodeFromUtf16(text[end..], out var next, out var nextLength);
            if (!IsMark(next) || !IsLetter(next))
            {
                break;
            }

            end += nextLength;
        }

        foreach (var part in text[start..end].ToString().Normalize(NormalizationForm.FormKC).EnumerateRunes())
        {
            _characters.Add(part);
            _positions.Add(start);
        }

        _position = end;
        return true;
    }
}
