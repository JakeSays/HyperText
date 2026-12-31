using System;
using System.Text;

namespace HyperText.Editing.Spelling;

// Measures how unlikely it is that somebody types one word in place of another one. This is the
// smallest total cost of all mistakes that lead from one to the other.
internal sealed class MistakeMeter
{
    public const double Impossible = double.PositiveInfinity;

    private const char Apostrophe = '\'';
    private const char Hyphen = '-';
    private const char Space = ' ';
    private const string Vowels = "aeiouy";

    // The rows of the most common keyboard. Each one starts half a key further on the right than
    // the one above.
    private static readonly string[] KeyRows = ["qwertyuiop", "asdfghjkl", "zxcvbnm"];

    private static readonly char[] BaseLetters = CreateBaseLetters();

    // Letters that sound the same in many words
    private static readonly string[] Sounds = ["ckqsz", "gj", "fvp", "dt", "mn", "iy", "uw"];

    private const int LetterCount = 26;

    private readonly MistakeCosts _costs;

    // The cost of each letter from "a" to "z" in place of each other one
    private readonly double[] _replacementCosts = new double[LetterCount * LetterCount];

    public MistakeMeter(MistakeCosts costs)
    {
        _costs = costs;
        for (var typed = 0; typed < LetterCount; typed++)
        {
            for (var letter = 0; letter < LetterCount; letter++)
            {
                _replacementCosts[(typed * LetterCount) + letter] = ComputeReplacementCost((char)('a' + typed), (char)('a' + letter));
            }
        }
    }

    // Both words are in small letters. If the total exceeds the limit, the result is infinite.
    public double Measure(ReadOnlySpan<char> typed, ReadOnlySpan<char> word, double limit)
    {
        const int MaximumLength = 64;
        if (typed.Length > MaximumLength || word.Length > MaximumLength)
        {
            return Impossible;
        }

        // Each row belongs to a letter of the typed word, and each column to one of the other word.
        Span<double> beforePrevious = stackalloc double[word.Length + 1];
        Span<double> previous = stackalloc double[word.Length + 1];
        Span<double> current = stackalloc double[word.Length + 1];
        previous[0] = 0;
        for (var j = 1; j <= word.Length; j++)
        {
            previous[j] = previous[j - 1] + FindMissingCost(word, j - 1);
        }

        for (var i = 1; i <= typed.Length; i++)
        {
            var typedLetter = typed[i - 1];
            var extraCost = FindExtraCost(typed, i - 1);
            current[0] = previous[0] + extraCost;
            var smallest = current[0];
            for (var j = 1; j <= word.Length; j++)
            {
                var letter = word[j - 1];
                var cost = previous[j - 1];
                if (typedLetter != letter && cost <= limit)
                {
                    cost += FindReplacementCost(typedLetter, letter) + FindPlaceCost(i, j);
                }

                cost = double.Min(cost, previous[j] + extraCost);
                cost = double.Min(cost, current[j - 1] + FindMissingCost(word, j - 1));
                if (i > 1 && j > 1 && typedLetter == word[j - 2] && typed[i - 2] == letter && typedLetter != letter)
                {
                    cost = double.Min(cost, beforePrevious[j - 2] + _costs.Swapped + FindPlaceCost(i - 1, j - 1));
                }

                current[j] = cost;
                smallest = double.Min(smallest, cost);
            }

            if (smallest > limit)
            {
                return Impossible;
            }

            var unused = beforePrevious;
            beforePrevious = previous;
            previous = current;
            current = unused;
        }

        var total = previous[word.Length];
        return total > limit
            ? Impossible
            : total;
    }

    // Whether two words in small letters only have different accents and apostrophes.
    public static bool HaveSameLetters(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        var i = 0;
        var j = 0;
        while (true)
        {
            while (i < first.Length && first[i] == Apostrophe)
            {
                i++;
            }

            while (j < second.Length && second[j] == Apostrophe)
            {
                j++;
            }

            if (i == first.Length || j == second.Length)
            {
                return i == first.Length && j == second.Length;
            }

            if (FindBase(first[i]) != FindBase(second[j]))
            {
                return false;
            }

            i++;
            j++;
        }
    }

    // People notice a wrong first letter more often.
    private double FindPlaceCost(int typedPlace, int place)
    {
        return typedPlace == 1 && place == 1
            ? _costs.FirstLetter
            : 0;
    }

    private double FindMissingCost(ReadOnlySpan<char> word, int index)
    {
        switch (word[index])
        {
            case Apostrophe:
                return _costs.MissingApostrophe;
            case Hyphen:
                return _costs.MissingHyphen;
            case Space:
                return _costs.MissingSpace;
            default:
                var isDouble = index > 0 && word[index - 1] == word[index];
                return isDouble
                    ? _costs.MissingDouble
                    : _costs.Missing + FindPlaceCost(index + 1, 1);
        }
    }

    private double FindExtraCost(ReadOnlySpan<char> typed, int index)
    {
        if (typed[index] is Apostrophe or Hyphen)
        {
            return _costs.MissingApostrophe;
        }

        var isDouble = index > 0 && typed[index - 1] == typed[index];
        return isDouble
            ? _costs.ExtraDouble
            : _costs.Extra + FindPlaceCost(index + 1, 1);
    }

    private double FindReplacementCost(char typed, char letter)
    {
        return char.IsAsciiLetterLower(typed) && char.IsAsciiLetterLower(letter)
            ? _replacementCosts[((typed - 'a') * LetterCount) + letter - 'a']
            : ComputeReplacementCost(typed, letter);
    }

    private double ComputeReplacementCost(char typed, char letter)
    {
        if (FindBase(typed) == FindBase(letter))
        {
            return _costs.WrongAccent;
        }

        var cost = _costs.Wrong;
        if (Vowels.Contains(typed) && Vowels.Contains(letter))
        {
            cost = double.Min(cost, _costs.WrongVowel);
        }

        if (AreNeighbors(typed, letter))
        {
            cost = double.Min(cost, _costs.WrongNeighbor);
        }

        return HaveSameSound(typed, letter)
            ? double.Min(cost, _costs.WrongSound)
            : cost;
    }

    private static bool HaveSameSound(char first, char second)
    {
        foreach (var letters in Sounds)
        {
            if (letters.Contains(first) && letters.Contains(second))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreNeighbors(char first, char second)
    {
        const double RowShift = 0.5;
        const double KeyDistance = 1;
        for (var i = 0; i < KeyRows.Length; i++)
        {
            var firstColumn = KeyRows[i].IndexOf(first);
            if (firstColumn < 0)
            {
                continue;
            }

            for (var j = 0; j < KeyRows.Length; j++)
            {
                var secondColumn = KeyRows[j].IndexOf(second);
                if (secondColumn >= 0)
                {
                    var distance = double.Abs(firstColumn + (i * RowShift) - secondColumn - (j * RowShift));
                    return int.Abs(i - j) <= 1 && distance <= KeyDistance;
                }
            }
        }

        return false;
    }

    // The letter that remains if its accent is missing
    private static char FindBase(char letter)
    {
        return letter < BaseLetters.Length
            ? BaseLetters[letter]
            : letter;
    }

    private static char[] CreateBaseLetters()
    {
        // The end of the Latin letters with accents
        const int Count = 0x250;
        var letters = new char[Count];
        for (var i = 0; i < Count; i++)
        {
            letters[i] = ((char)i).ToString().Normalize(NormalizationForm.FormD)[0];
        }

        return letters;
    }
}
