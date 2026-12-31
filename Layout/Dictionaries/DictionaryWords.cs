// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Dictionaries;

// Finds the words in a text that lacks spaces, one after the other. ICU divides the whole text at
// once, but this class only handles the part that a caller needs.
internal sealed class DictionaryWords : IWordFinder
{
    // A word is good enough if two others can follow it.
    private const int LookAheadCount = 3;

    private readonly int _end;
    private readonly WordCandidates[] _candidates = new WordCandidates[LookAheadCount];
    private int _wordCount;
    private int _position;

    // The script of the text at the position, and the end of the part with this script. It is null
    // between such parts.
    private DictionaryScript? _script;
    private int _scriptEnd;

    // Whether the first part of the text can consist of a single short word, because another one
    // precedes it.
    private bool _canStartShort;

    private DictionaryWords(int start, int end, bool canStartShort)
    {
        _position = start;
        _end = end;
        _canStartShort = canStartShort;
        for (var i = 0; i < LookAheadCount; i++)
        {
            _candidates[i] = new WordCandidates();
        }
    }

    // Returns null if the part of the text does not have characters of such a script. The start can
    // be between two words of a longer part.
    public static DictionaryWords? Create(ReadOnlySpan<char> text, int start, int end, bool canStartBetweenWords = false)
    {
        if (DictionaryScript.CanContainWords(text[start..end]))
        {
            for (var i = start; i < end; i++)
            {
                if (DictionaryScript.Find(text[i]) is { } script)
                {
                    return new DictionaryWords(i, end, canStartBetweenWords && i == start && start > 0 && script.Contains(text[start - 1]));
                }
            }
        }

        return null;
    }

    public int FindNext(ReadOnlySpan<char> text)
    {
        while (_script is not null || FindScript(text))
        {
            _position += FindWord(text, _script!);
            if (_position < _scriptEnd)
            {
                return _position;
            }

            _script = null;
        }

        return _end;
    }

    // Moves to the next part of the text with several words. Returns false if there is not any.
    private bool FindScript(ReadOnlySpan<char> text)
    {
        while (_position < _end)
        {
            if (DictionaryScript.Find(text[_position]) is not { } script)
            {
                _position++;
                continue;
            }

            _scriptEnd = _position + 1;
            while (_scriptEnd < _end && script.Contains(text[_scriptEnd]))
            {
                _scriptEnd++;
            }

            var canBeShort = _canStartShort;
            _canStartShort = false;
            if (canBeShort || _scriptEnd - _position >= script.MinimumLength)
            {
                _script = script;
                return true;
            }

            _position = _scriptEnd;
        }

        return false;
    }

    // The length of the word at the position. It can consist of a word of the dictionary and other
    // characters.
    private int FindWord(ReadOnlySpan<char> text, DictionaryScript script)
    {
        var word = GetCandidates(0);
        var length = 0;
        if (word.Find(text, script.Dictionary, _position, _scriptEnd) > 0)
        {
            FindBestWord(text, script, word);
            length = word.BestLength;
            _wordCount++;
        }

        if (_position + length < _scriptEnd && length < script.RootLimit)
        {
            length = AddUnknownCharacters(text, script, length);
        }

        while (_position + length < _scriptEnd && DictionaryScript.IsMark(text[_position + length]))
        {
            length++;
        }

        return script.HasSuffixes
            ? AddSuffixes(text, script, length)
            : length;
    }

    private WordCandidates GetCandidates(int distance)
    {
        return _candidates[(_wordCount + distance) % LookAheadCount];
    }

    // Prefers the word after which the most other words can follow.
    private void FindBestWord(ReadOnlySpan<char> text, DictionaryScript script, WordCandidates word)
    {
        if (word.CurrentEnd >= _scriptEnd)
        {
            return;
        }

        var second = GetCandidates(1);
        var third = GetCandidates(2);
        do
        {
            if (second.Find(text, script.Dictionary, word.CurrentEnd, _scriptEnd) == 0)
            {
                continue;
            }

            word.PreferCurrent();
            if (second.CurrentEnd >= _scriptEnd)
            {
                return;
            }

            do
            {
                if (third.Find(text, script.Dictionary, second.CurrentEnd, _scriptEnd) > 0)
                {
                    return;
                }
            }
            while (second.MovePrevious());
        }
        while (word.MovePrevious());
    }

    // If the dictionary does not contain a word at this place, the next characters belong to this
    // word up to a place where another one probably starts.
    private int AddUnknownCharacters(ReadOnlySpan<char> text, DictionaryScript script, int length)
    {
        var next = GetCandidates(0);
        if (next.Find(text, script.Dictionary, _position + length, _scriptEnd) > 0 || (length > 0 && next.PrefixLength >= script.PrefixLimit))
        {
            return length;
        }

        var newLength = length + 1;
        while (_position + newLength < _scriptEnd)
        {
            var end = _position + newLength;
            if (script.CanEndWord(text[end - 1])
                && script.CanStartWord(text[end])
                && GetCandidates(1).Find(text, script.Dictionary, end, _scriptEnd) > 0)
            {
                break;
            }

            newLength++;
        }

        if (length == 0)
        {
            _wordCount++;
        }

        return newLength;
    }

    private int AddSuffixes(ReadOnlySpan<char> text, DictionaryScript script, int length)
    {
        var end = _position + length;
        if (length == 0
            || end >= _scriptEnd
            || GetCandidates(0).Find(text, script.Dictionary, end, _scriptEnd) > 0
            || !DictionaryScript.IsSuffix(text[end]))
        {
            return length;
        }

        if (text[end] == DictionaryScript.ThaiAbbreviation && !DictionaryScript.IsSuffix(text[end - 1]))
        {
            end++;
        }

        if (end < _scriptEnd && text[end] == DictionaryScript.ThaiRepetition && text[end - 1] != DictionaryScript.ThaiRepetition)
        {
            end++;
        }

        return end - _position;
    }
}
