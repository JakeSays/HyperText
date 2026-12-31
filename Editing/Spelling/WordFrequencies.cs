using System;
using System.Collections.Generic;
using System.Globalization;

namespace HyperText.Editing.Spelling;

// How common the words of a language are. The unit is the logarithm of the occurrences in a billion
// words, so the most common words have a value of about 8.
internal sealed class WordFrequencies
{
    // For words that are not in the list. They occur less than once in a million words.
    public const double RareWord = 2;

    public static readonly WordFrequencies Empty = new([]);

    // The value of each word, which is in small letters
    public Dictionary<string, double> Values { get; }

    private WordFrequencies(Dictionary<string, double> values)
    {
        Values = values;
    }

    // Each line contains a word and the number of its occurrences in any text, separated by a
    // space. This is a common format. Pairs of words are optional.
    public static WordFrequencies Parse(string text)
    {
        const double Billion = 1e9;
        const double UsualShare = 0.6;
        var counts = new Dictionary<string, double>();
        var total = 0.0;
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            var separator = line.LastIndexOf(' ');
            if (separator <= 0 || !double.TryParse(line[(separator + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var count) || count <= 0)
            {
                continue;
            }

            var word = line[..separator].Trim().ToString().ToLowerInvariant();
            counts[word] = counts.GetValueOrDefault(word) + count;
            total += word.Contains(' ')
                ? 0
                : count;
        }

        // The words of the list are most of a usual text, but not all of it.
        var values = new Dictionary<string, double>(counts.Count);
        foreach (var (word, count) in counts)
        {
            values.Add(word, Math.Log10(count / total * UsualShare * Billion));
        }

        return new WordFrequencies(values);
    }

    public double Find(string word)
    {
        return Values.TryGetValue(word.ToLowerInvariant(), out var value)
            ? double.Max(value, RareWord)
            : RareWord;
    }
}
