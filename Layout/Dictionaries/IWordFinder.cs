using System;

namespace HyperText.Layout.Dictionaries;

// Finds the places between words or phrases in a part of a text that lacks spaces, one after the
// other.
internal interface IWordFinder
{
    // The next place, or the end of the part after the last one. The text has to be the same each
    // time.
    public int FindNext(ReadOnlySpan<char> text);
}
