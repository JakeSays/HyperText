using System;
using Std.Html.Layout.Positions;

namespace Std.Html.Layout.Text;

// Finds words in a text, with the rules of the Unicode standard.
internal static class WordRules
{
    private const string ResourceName = "word.brk";

    // The rules keep a state while they run, so each thread has its own.
    [ThreadStatic]
    private static BreakRules? _rules;

    // The end of the word that starts at the index. Spaces and punctuation count as words of their own.
    public static int FindEnd(ReadOnlySpan<char> text, int start)
    {
        _rules ??= BreakRules.Load(ResourceName);
        return _rules.FindNext(text, start, out _);
    }

    // The word around a place between two characters. Right after a word, this is still that word.
    public static TextRange Find(string text, int offset)
    {
        var start = FindSafeStart(text, offset);
        var previous = new TextRange(start, start);
        while (start < text.Length)
        {
            var end = FindEnd(text, start);
            if (end > offset)
            {
                var isAfterWord = start == offset && !previous.IsEmpty && char.IsLetterOrDigit(text[previous.End - 1]) && !char.IsLetterOrDigit(text[start]);
                return isAfterWord
                    ? previous
                    : new TextRange(start, end);
            }

            previous = new TextRange(start, end);
            start = end;
        }

        return previous;
    }

    // A word always starts before the first of several spaces.
    private static int FindSafeStart(string text, int offset)
    {
        var start = offset;
        while (start > 0 && text[start - 1] is not (' ' or '\n'))
        {
            start--;
        }

        while (start > 0 && text[start - 1] == ' ')
        {
            start--;
        }

        return start;
    }
}
