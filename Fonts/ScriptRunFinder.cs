// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;
using HarfBuzzSharp;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// Divides a text into parts with the same script, one after the other. Punctuation and spaces
// belong to the text around them, and both brackets of a pair have the same script.
internal sealed class ScriptRunFinder
{
    // The older ones do not count anymore if there are more open brackets.
    private const int MaximumBracketCount = 32;

    // A character that all scripts with ideographs have in common
    private const int CornerBracket = 0x300C;

    // Wide forms of the usual brackets. Unicode does not list any scripts for them.
    private const string WideBrackets = "\u2329\uFE59\uFE5B\uFE5D\uFF08\uFF3B\uFF5B\uFF5F";

    // Characters that never end a Latin part. Nearly all long texts consist of them, and the exact
    // search is much slower.
    private static readonly SearchValues<char> LatinCharacters = SearchValues.Create(CreateLatinCharacters());

    private readonly string _text;
    private readonly ScriptExtensions _extensions = ScriptExtensions.Instance;

    // The scripts that fit all characters of the current part, and those of the next character
    private List<Script> _current = [Script.Common];
    private List<Script> _next = [];

    // The open brackets, and how many of them belong to the current part. The script of the latter
    // is not known yet.
    private readonly List<OpenBracket> _brackets = [];
    private int _newBracketCount;

    // The script of a part that only has characters for all scripts
    private Script _preferred = Script.Common;
    private int _position;

    public ScriptRunFinder(string text)
    {
        _text = text;
    }

    // The end of the next part and its script. After the last part, this is the end of the text.
    public int FindEnd(out Script script)
    {
        while (_position < _text.Length)
        {
            SkipLatin();
            var position = _position;
            Rune.DecodeFromUtf16(_text.AsSpan(position), out var character, out var length);
            _position += length;
            ReadScripts(character.Value, position == 0);

            var bracket = _text[position];
            var isOpen = PairedBrackets.IsOpen(bracket);
            if (isOpen)
            {
                Open(bracket);
            }
            else if (PairedBrackets.IsClose(bracket))
            {
                Close(bracket);
            }

            if (!KeepCommonScripts())
            {
                script = FindScript();
                SetBracketScripts(script, isOpen);
                (_current, _next) = (_next, _current);
                return position;
            }
        }

        script = FindScript();
        return _text.Length;
    }

    private static string CreateLatinCharacters()
    {
        const char LastLatin = '\u024F';
        const char FirstPunctuation = '\u2010';
        const char LastPunctuation = '\u2027';
        var characters = new StringBuilder();
        for (var i = '\0'; i <= LastLatin; i++)
        {
            if (!PairedBrackets.IsOpen(i) && !PairedBrackets.IsClose(i))
            {
                characters.Append(i);
            }
        }

        for (var i = FirstPunctuation; i <= LastPunctuation; i++)
        {
            characters.Append(i);
        }

        return characters.ToString();
    }

    private static bool IsNeutral(Script script)
    {
        return script == Script.Common || script == Script.Inherited;
    }

    private static bool HasIdeographs(Script script)
    {
        return script == Script.Han || script == Script.Hiragana || script == Script.Bopomofo;
    }

    // Font files treat the two Japanese syllabaries as one, so that there can be kerning between
    // them.
    private static Script FindMainScript(int character)
    {
        var script = UnicodeFunctions.Default.GetScript(character);
        return script == Script.Katakana
            ? Script.Hiragana
            : script;
    }

    private void SkipLatin()
    {
        if (_current.Count != 1 || _current[0] != Script.Latin)
        {
            return;
        }

        // The last character can depend on the one after it.
        var length = _text.AsSpan(_position).IndexOfAnyExcept(LatinCharacters);
        _position = length < 0
            ? _text.Length - 1
            : _position + int.Max(length - 1, 0);
    }

    private void ReadScripts(int character, bool isFirst)
    {
        _next.Clear();
        var scripts = _extensions.Find(character);
        if (scripts.IsEmpty)
        {
            _next.Add(FindMainScript(character));
        }
        else if (scripts[0] == Script.Inherited && !isFirst)
        {
            // Such a mark belongs to the character before it, whatever its scripts are.
            _next.Add(Script.Inherited);
        }
        else
        {
            _next.AddRange(scripts.AsSpan());
        }

        if (_next[0] != Script.Common || _position == _text.Length)
        {
            return;
        }

        // A mark after a character for all scripts limits the scripts of both.
        Rune.DecodeFromUtf16(_text.AsSpan(_position), out var mark, out _);
        scripts = _extensions.Find(mark.Value);
        if (!scripts.IsEmpty && scripts[0] == Script.Inherited)
        {
            _next.Clear();
            _next.AddRange(scripts.AsSpan()[1..]);
        }
    }

    private void Open(char bracket)
    {
        if (_brackets.Count == MaximumBracketCount)
        {
            _brackets.RemoveAt(0);
            _newBracketCount = int.Min(_newBracketCount, MaximumBracketCount - 1);
        }

        if (WideBrackets.Contains(bracket, StringComparison.Ordinal))
        {
            _next.Clear();
            _next.AddRange(_extensions.Find(CornerBracket).AsSpan());
        }

        _brackets.Add(new OpenBracket(bracket, Script.Common));
        _newBracketCount++;
    }

    private void Close(char bracket)
    {
        var partner = PairedBrackets.FindPartner(bracket);
        var index = _brackets.FindLastIndex(item => item.Character == partner);
        if (index < 0)
        {
            return;
        }

        // Text with ideographs has several scripts. The current one is better than that of the
        // opening bracket, because a new part would prevent the features of fonts for punctuation
        // marks beside each other.
        var script = _brackets[index].Script;
        if (HasIdeographs(script) && _current.FindIndex(HasIdeographs) is var ideographs and >= 0)
        {
            script = _current[ideographs];
        }

        if (script != Script.Common)
        {
            _next.Clear();
            _next.Add(script);
        }

        var removedCount = _brackets.Count - 1 - index;
        _brackets.RemoveRange(index + 1, removedCount);
        _newBracketCount = int.Max(_newBracketCount - removedCount, 0);
    }

    // Only keeps the scripts that also fit the next character. If there are none, the result is
    // false and nothing changes.
    private bool KeepCommonScripts()
    {
        var priority = _current[0];
        if (IsNeutral(_next[0]))
        {
            if (_next.Count == 2 && IsNeutral(priority) && _preferred == Script.Common)
            {
                _preferred = _next[1];
            }

            return true;
        }

        if (IsNeutral(priority))
        {
            (_current, _next) = (_next, _current);
            return true;
        }

        var hasPriority = _next.Contains(priority);
        if (_current.Count == 1)
        {
            return hasPriority;
        }

        // The first script stays the first one if possible. The next best is the first one of the
        // next character.
        var start = 0;
        if (!hasPriority)
        {
            priority = _next[0];
            start = 1;
            hasPriority = _current.Contains(priority);
        }

        var count = 0;
        if (hasPriority)
        {
            _current[count] = priority;
            count++;
        }

        for (var i = 1; i < _current.Count; i++)
        {
            var script = _current[i];
            if (_next.IndexOf(script, start) >= 0)
            {
                _current[count] = script;
                count++;
            }
        }

        if (count == 0)
        {
            return false;
        }

        _current.RemoveRange(count, _current.Count - count);
        return true;
    }

    // An opening bracket at the end belongs to the next part.
    private void SetBracketScripts(Script script, bool isLastOpen)
    {
        var end = _brackets.Count;
        var start = end - _newBracketCount;
        _newBracketCount = 0;
        if (isLastOpen)
        {
            end--;
            _newBracketCount = 1;
        }

        for (var i = start; i < end; i++)
        {
            _brackets[i] = new OpenBracket(_brackets[i].Character, script);
        }
    }

    private Script FindScript()
    {
        return _current[0] == Script.Common
            ? _preferred
            : _current[0];
    }
}
