// © 2016 and later: Unicode, Inc. and others.
// License & terms of use: http://www.unicode.org/copyright.html
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Dictionaries;

// The words of a dictionary that start at the same place in a text
internal sealed class WordCandidates
{
    private const int MaximumCount = 20;

    private readonly int[] _lengths = new int[MaximumCount];
    private int _start = -1;
    private int _count;
    private int _current;

    // The number of characters that some word of the dictionary has at the start, even if none of
    // them is complete
    public int PrefixLength { get; private set; }

    // The length of the best word
    public int BestLength { get; private set; }

    public int CurrentEnd => _start + _lengths[_current];

    // Returns the number of words. The longest one is the current one, and also the best so far.
    public int Find(ReadOnlySpan<char> text, WordDictionary dictionary, int start, int end)
    {
        if (_start != start)
        {
            _start = start;
            _count = dictionary.FindWords(text[start..end], _lengths, out var prefixLength);
            PrefixLength = prefixLength;
        }

        _current = Math.Max(_count - 1, 0);
        BestLength = _count > 0
            ? _lengths[_current]
            : 0;
        return _count;
    }

    // Selects the next shorter word. Returns false if there is not any.
    public bool MovePrevious()
    {
        if (_current == 0)
        {
            return false;
        }

        _current--;
        return true;
    }

    public void PreferCurrent()
    {
        BestLength = _lengths[_current];
    }
}
