using System;
using HyperText.Layout.Dictionaries;
using HyperText.Layout.Positions;

namespace HyperText.Layout.Text;

// Finds words in a text, with the rules of the Unicode standard.
internal static class WordRules
{
    private const string ResourceName = "word.brk";

    // The rules keep a state while they run, so each thread has its own.
    [ThreadStatic]
    private static BreakRules? _rules;

    // The end of the word that starts at the index. Spaces and punctuation count as words of their
    // own.
    public static int FindEnd(ReadOnlySpan<char> text, int start)
    {
        var end = FindRuleEnd(text, start);
        if (DictionaryWords.Create(text, start, end, true) is { } words)
        {
            return words.FindNext(text);
        }

        // Only the next characters have an influence on the first word.
        const int MaximumIdeographCount = 100;
        var ideographEnd = int.Min(end, start + MaximumIdeographCount);
        return IdeographWords.Create(text, start, ideographEnd) is { } ideographWords && ideographWords.FindNext(text) is var next && next < ideographEnd
            ? next
            : end;
    }

    // The same, but a whole sentence is one word if the language does not have spaces between its
    // words.
    public static int FindRuleEnd(ReadOnlySpan<char> text, int start)
    {
        _rules ??= BreakRules.Load(ResourceName);
        return _rules.FindNext(text, start, out _);
    }

    // The end of the spaces that start at the index. A line break does not count.
    public static int SkipSpaces(string text, int start)
    {
        const char LineBreak = '\n';
        var end = start;
        while (end < text.Length && char.IsWhiteSpace(text[end]) && text[end] != LineBreak)
        {
            end++;
        }

        return end;
    }

    // The word around a place between two characters. Right after a word, this is still that word.
    public static TextRange Find(string text, int offset)
    {
        var start = FindSafeStart(text, offset);
        var previous = new TextRange(start, start);
        var ruleEnd = start;
        IWordFinder? words = null;
        while (start < text.Length)
        {
            if (start == ruleEnd)
            {
                ruleEnd = FindRuleEnd(text, start);

                // The words in a sentence before the place do not matter.
                words = ruleEnd < offset
                    ? null
                    : FindWords(text, start, ruleEnd);
            }

            var end = words?.FindNext(text) ?? ruleEnd;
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

    // Returns null if the language has spaces between its words.
    private static IWordFinder? FindWords(ReadOnlySpan<char> text, int start, int end)
    {
        return DictionaryWords.Create(text, start, end) is { } words
            ? words
            : IdeographWords.Create(text, start, end);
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
