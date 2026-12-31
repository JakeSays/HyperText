using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace HyperText.Editing.Spelling;

// Finds the words that somebody can have meant with a misspelled one. Hunspell does not know which
// words are common, so it often puts rare ones first. Here, a common word with a likely mistake
// wins.
internal sealed class SuggestionFinder
{
    private const char Space = ' ';
    private const char Hyphen = '-';

    // The mistakes in one word are never more unlikely than this.
    private const double MaximumCost = 8;

    private readonly SpellingDictionary _dictionary;
    private readonly MistakeCosts _costs;
    private readonly MistakeMeter _meter;

    public SuggestionFinder(SpellingDictionary dictionary, MistakeCosts costs)
    {
        _dictionary = dictionary;
        _costs = costs;
        _meter = new MistakeMeter(costs);
    }

    // The most likely words come first.
    public List<Suggestion> Find(string word, int maximumCount, CancellationToken cancellationToken)
    {
        // The dictionary does not contain all of the common words.
        const int ReserveFactor = 6;
        var typed = word.ToLowerInvariant();
        var candidates = new Dictionary<string, double>();
        var place = 0;
        foreach (var suggestion in _dictionary.Suggest(word, cancellationToken))
        {
            candidates.TryAdd(suggestion, Rate(typed, suggestion) + FindBonus(place));
            place++;
        }

        AddSingleMistakes(typed, candidates);
        AddSeparateWords(typed, candidates);
        AddCommonWords(typed, candidates, maximumCount * ReserveFactor);
        var sorted = new List<Suggestion>(candidates.Count);
        foreach (var (candidate, score) in candidates)
        {
            sorted.Add(new Suggestion(candidate, score));
        }

        sorted.Sort(static (first, second) => second.Score != first.Score
            ? second.Score.CompareTo(first.Score)
            : string.CompareOrdinal(first.Word, second.Word));
        return Select(typed, word, sorted, maximumCount);
    }

    // How likely it is that somebody meant a word. The typed one is in small letters.
    public double Rate(string typed, string word)
    {
        var lowerWord = word.ToLowerInvariant();
        return (FindFrequency(lowerWord) * _costs.FrequencyWeight) - FindCost(typed, word, lowerWord);
    }

    // The place of a word among the suggestions of Hunspell also says something, because its rules
    // know the usual mistakes of the language. If the frequencies are missing, nothing else is
    // better.
    public double FindBonus(int place)
    {
        var bonus = _dictionary.Frequencies.Values.Count == 0
            ? _costs.HunspellOrderAlone
            : _costs.HunspellOrder;
        return bonus / (place + 1);
    }

    private double FindCost(string typed, string word, string lowerWord)
    {
        var isUpper = word != lowerWord && word == word.ToUpperInvariant();
        if (!isUpper && MistakeMeter.HaveSameLetters(typed, lowerWord))
        {
            return _costs.SameLetters;
        }

        var cost = double.Min(MaximumCost, _meter.Measure(typed, lowerWord, MaximumCost));
        if (word != lowerWord)
        {
            cost += isUpper
                ? _costs.AllCapitals
                : _costs.Capital;
        }

        if (word.Contains(Space) && !_dictionary.Frequencies.Values.ContainsKey(lowerWord))
        {
            cost += _costs.RarePair;
        }

        return cost;
    }

    // Some of the common words are not correct, or need a capital letter, which can change their
    // place. Only the dictionary contains this information.
    private List<Suggestion> Select(string typed, string word, List<Suggestion> candidates, int maximumCount)
    {
        const int ReserveFactor = 3;
        var suggestions = new List<Suggestion>();
        foreach (var candidate in candidates)
        {
            if (suggestions.Count == maximumCount * ReserveFactor)
            {
                break;
            }

            if (FindForm(candidate.Word) is not { } form)
            {
                continue;
            }

            var result = AdaptCapitals(word, form);
            if (!suggestions.Exists(suggestion => suggestion.Word == result))
            {
                var score = form == candidate.Word
                    ? candidate.Score
                    : Rate(typed, form);
                suggestions.Add(new Suggestion(result, score));
            }
        }

        suggestions.Sort(static (first, second) => second.Score.CompareTo(first.Score));
        return suggestions.Count > maximumCount
            ? suggestions.GetRange(0, maximumCount)
            : suggestions;
    }

    // The word as it is in the dictionary, for example with a capital letter. The result is null if
    // the dictionary does not contain it.
    private string? FindForm(string word)
    {
        if (word.Contains(Space))
        {
            return FindPairForm(word);
        }

        if (_dictionary.CanSuggest(word))
        {
            return word;
        }

        var capitalized = Capitalize(word);
        if (_dictionary.CanSuggest(capitalized))
        {
            return capitalized;
        }

        var capitals = word.ToUpperInvariant();
        return _dictionary.CanSuggest(capitals)
            ? capitals
            : null;
    }

    // If the second word is a name, both of them are, as in "Los Angeles".
    private string? FindPairForm(string words)
    {
        var parts = words.Split(Space);
        var isName = false;
        for (var i = 0; i < parts.Length; i++)
        {
            if (FindForm(parts[i]) is not { } form)
            {
                return null;
            }

            isName |= form != parts[i] && i > 0;
            parts[i] = form;
        }

        return isName
            ? string.Join(Space, Array.ConvertAll(parts, Capitalize))
            : string.Join(Space, parts);
    }

    // The start of a sentence stays one.
    private static string AdaptCapitals(string typed, string word)
    {
        if (!char.IsUpper(typed[0]))
        {
            return word;
        }

        var isUpper = typed.Length > 1 && typed == typed.ToUpperInvariant();
        return isUpper
            ? word.ToUpperInvariant()
            : Capitalize(word);
    }

    private static string Capitalize(string word)
    {
        return word.Length == 0
            ? word
            : char.ToUpper(word[0], CultureInfo.InvariantCulture) + word[1..];
    }

    // Several words are as common as the rarest one of them. A single letter is not a word, apart
    // from the few that the list of the language contains as very common ones.
    private double FindFrequency(string words)
    {
        const double CommonLetter = 7;
        var frequencies = _dictionary.Frequencies;
        if (frequencies.Values.ContainsKey(words) || (!words.Contains(Space) && !words.Contains(Hyphen)))
        {
            return frequencies.Find(words);
        }

        var smallest = double.MaxValue;
        foreach (var word in words.Split(Space, Hyphen))
        {
            var frequency = frequencies.Find(word);
            if (word.Length < 2 && frequency < CommonLetter)
            {
                return 0;
            }

            smallest = double.Min(smallest, frequency);
        }

        return smallest;
    }

    // The list starts with the most common words. The more good candidates are known, the fewer
    // mistakes a rarer word can have to be among the best ones, so most words need very little
    // time.
    private void AddCommonWords(string typed, Dictionary<string, double> candidates, int count)
    {
        const int MaximumLengthDifference = 3;
        var best = new PriorityQueue<string, double>();
        foreach (var (word, frequency) in _dictionary.Frequencies.Values)
        {
            if (int.Abs(word.Length - typed.Length) > MaximumLengthDifference)
            {
                continue;
            }

            var value = double.Max(frequency, WordFrequencies.RareWord) * _costs.FrequencyWeight;
            var limit = MaximumCost;
            if (best.Count == count && best.TryPeek(out _, out var lowestScore))
            {
                limit = double.Min(limit, value - lowestScore);
            }

            if (_meter.Measure(typed, word, limit) is MistakeMeter.Impossible)
            {
                continue;
            }

            var score = value - FindCost(typed, word, word);
            candidates.TryAdd(word, score);
            best.Enqueue(word, score);
            if (best.Count > count)
            {
                best.Dequeue();
            }
        }
    }

    // Words with a single mistake that are not in the list of common ones
    private void AddSingleMistakes(string typed, Dictionary<string, double> candidates)
    {
        for (var i = 0; i <= typed.Length; i++)
        {
            var start = typed[..i];
            var end = typed[i..];
            foreach (var letter in _dictionary.Letters)
            {
                AddWord(start + letter + end);
                if (end.Length > 0)
                {
                    AddWord(start + letter + end[1..]);
                }
            }

            if (end.Length > 0)
            {
                AddWord(start + end[1..]);
            }

            if (end.Length > 1)
            {
                AddWord(start + end[1] + end[0] + end[2..]);
            }
        }

        void AddWord(string word)
        {
            if (word.Length > 0 && !candidates.ContainsKey(word) && _dictionary.Contains(word))
            {
                candidates.Add(word, Rate(typed, word));
            }
        }
    }

    private void AddSeparateWords(string typed, Dictionary<string, double> candidates)
    {
        for (var i = 1; i < typed.Length; i++)
        {
            var words = typed[..i] + Space + typed[i..];
            if (Array.TrueForAll(words.Split(Space), _dictionary.Contains))
            {
                candidates.TryAdd(words, Rate(typed, words));
            }
        }
    }
}
