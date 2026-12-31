using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Parsing;

// Finds the character for a sequence of four bytes in GB 18030. Neighboring positions mostly have
// neighboring characters, so the table only has the start of each range.
internal static class Gb18030Ranges
{
    private const string ResourceName = "Gb18030Ranges.txt";

    // Between these two and after the last one, positions lack characters.
    private const int LastBasicPosition = 39_419;
    private const int FirstSupplementaryPosition = 189_000;
    private const int LastPosition = 1_237_575;

    // The standard has this single exception from the ranges.
    private const int ExceptionalPosition = 7_457;
    private const char ExceptionalCharacter = '\uE7C7';

    private static readonly Lazy<List<KeyValuePair<int, int>>> Ranges = new(Load);

    // The result is false for a position that lacks a character.
    public static bool Find(int position, out Rune character)
    {
        character = Rune.ReplacementChar;
        if (position is > LastBasicPosition and < FirstSupplementaryPosition or > LastPosition)
        {
            return false;
        }

        if (position == ExceptionalPosition)
        {
            character = new Rune(ExceptionalCharacter);
            return true;
        }

        var ranges = Ranges.Value;
        var index = ranges.FindLastIndex(range => range.Key <= position);
        var start = ranges[index];
        character = new Rune(start.Value + position - start.Key);
        return true;
    }

    // The opposite direction, for a character that the large table lacks. Every such character has
    // a position.
    public static int FindPosition(Rune character)
    {
        if (character.Value is ExceptionalCharacter)
        {
            return ExceptionalPosition;
        }

        var ranges = Ranges.Value;
        var index = ranges.FindLastIndex(range => range.Value <= character.Value);
        var start = ranges[index];
        return start.Key + character.Value - start.Value;
    }

    // The key is the position, and the value is the code point.
    private static List<KeyValuePair<int, int>> Load()
    {
        var ranges = new List<KeyValuePair<int, int>>();
        foreach (var line in EncodingIndex.ReadLines(ResourceName))
        {
            var parts = line.Split(' ');
            var position = int.Parse(parts[0], CultureInfo.InvariantCulture);
            var codePoint = int.Parse(parts[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            ranges.Add(KeyValuePair.Create(position, codePoint));
        }

        return ranges;
    }
}
