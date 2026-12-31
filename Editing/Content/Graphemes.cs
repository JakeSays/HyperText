using System;
using System.Buffers;
using System.Globalization;
using System.Text;
using HyperText.Layout.Text;

namespace HyperText.Editing.Content;

// Finds the characters as a user counts them. An emoji can consist of many code units.
internal static class Graphemes
{
    // The end of the character that starts at the index
    public static int FindNext(string text, int index)
    {
        return index + TextElements.FindLength(text.AsSpan(index));
    }

    // The start of the character that ends at the index
    public static int FindPrevious(string text, int index)
    {
        // A text element can only start after a character that does not belong to it, and counting
        // has to start at such a place.
        var start = FindSafeStart(text, index);
        while (true)
        {
            var end = FindNext(text, start);
            if (end >= index)
            {
                return start;
            }

            start = end;
        }
    }

    // The start of what Backspace removes. This is a single accent or connected consonant, which
    // the user has typed on its own, but always a whole emoji.
    public static int FindBackspaceStart(string text, int index)
    {
        var start = FindPrevious(text, index);
        var element = text.AsSpan(start, index - start);
        if (Rune.DecodeLastFromUtf16(element, out var last, out var length) is not OperationStatus.Done || length == element.Length)
        {
            return start;
        }

        var isSingle = Rune.GetUnicodeCategory(last) is
            UnicodeCategory.NonSpacingMark or
            UnicodeCategory.SpacingCombiningMark or
            UnicodeCategory.OtherLetter;
        return isSingle && !IsPartOfEmoji(element)
            ? index - length
            : start;
    }

    private static bool IsPartOfEmoji(ReadOnlySpan<char> element)
    {
        const char VariationSelector = '\uFE0F';
        const char KeyCap = '\u20E3';
        const char Joiner = '\u200D';
        return element.IndexOfAny(VariationSelector, KeyCap, Joiner) >= 0;
    }

    private static int FindSafeStart(string text, int index)
    {
        const int LongestUsualElement = 64;
        var start = Math.Max(0, index - LongestUsualElement);
        while (start > 0 && !(char.IsAscii(text[start - 1]) && char.IsAscii(text[start])))
        {
            start--;
        }

        return start;
    }
}
