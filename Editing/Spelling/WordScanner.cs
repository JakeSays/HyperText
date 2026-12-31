using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Editing.Content;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Spelling;

// Finds the words in a text that a dictionary should know. Addresses, the paths of files,
// abbreviations and words with digits are left out.
internal static class WordScanner
{
    private const char Apostrophe = '\'';
    private const char CurlyApostrophe = '’';
    private const char SoftHyphen = '\u00AD';

    // The parts of compound words belong together here. The ends of the ranges are always letters.
    public static List<TextRange> FindWords(string text)
    {
        var words = new List<TextRange>();
        var start = 0;
        while (start < text.Length)
        {
            if (IsSpace(text[start]))
            {
                start++;
                continue;
            }

            var end = start;
            while (end < text.Length && !IsSpace(text[end]))
            {
                end++;
            }

            AddWords(text, start, end, words);
            start = end;
        }

        return words;
    }

    public static bool IsApostrophe(char character)
    {
        return character is Apostrophe or CurlyApostrophe;
    }

    private static bool IsSpace(char character)
    {
        return char.IsWhiteSpace(character) || character == Paragraph.Symbol;
    }

    // Adds the words of the text between two spaces.
    private static void AddWords(string text, int start, int end, List<TextRange> words)
    {
        var first = start;
        while (first < end && IsPunctuation(text[first]))
        {
            first++;
        }

        var last = end;
        while (last > first && IsPunctuation(text[last - 1]))
        {
            last--;
        }

        var part = text.AsSpan(first, last - first);
        if (part.IsEmpty || IsAddress(part) || IsAbbreviation(part))
        {
            return;
        }

        var position = first;
        while (position < last)
        {
            var wordEnd = position;
            while (wordEnd < last && IsWordPart(text[wordEnd]))
            {
                wordEnd++;
            }

            if (wordEnd == position)
            {
                position++;
                continue;
            }

            AddWord(text, position, wordEnd, words);
            position = wordEnd;
        }
    }

    private static void AddWord(string text, int start, int end, List<TextRange> words)
    {
        const char TagMark = '#';
        const char NameMark = '@';
        if (start > 0 && text[start - 1] is TagMark or NameMark)
        {
            return;
        }

        var letterCount = 0;
        for (var i = start; i < end; i++)
        {
            if (char.IsDigit(text[i]) || text[i] == '_')
            {
                return;
            }

            letterCount += IsLetter(text[i])
                ? 1
                : 0;
        }

        // A single letter is a name, for example of a variable or of a file.
        if (letterCount < 2)
        {
            return;
        }

        var first = start;
        while (!IsLetter(text[first]))
        {
            first++;
        }

        var last = end;
        while (!IsLetter(text[last - 1]))
        {
            last--;
        }

        words.Add(new TextRange(first, last));
    }

    private static bool IsWordPart(char character)
    {
        return IsLetter(character) || char.IsDigit(character) || IsApostrophe(character) || character is '-' or '_' or '\u2010' or SoftHyphen or '\u200C' or '\u200D';
    }

    // Marks for vowels and the like, and both halves of rare letters count as letters.
    private static bool IsLetter(char character)
    {
        return char.IsLetter(character)
            || char.IsSurrogate(character)
            || char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    private static bool IsPunctuation(char character)
    {
        return char.IsPunctuation(character) && character is not ('/' or '\\' or '@' or '#' or '_' or '~') && !IsApostrophe(character);
    }

    // Whether this is an address in the internet, a mail address, or the path of a file
    private static bool IsAddress(ReadOnlySpan<char> part)
    {
        const string ProtocolEnd = "://";
        const string MailProtocol = "mailto:";
        const string ServerStart = "www.";
        if (part.Contains(ProtocolEnd, StringComparison.Ordinal)
            || part.StartsWith(MailProtocol, StringComparison.OrdinalIgnoreCase)
            || part.StartsWith(ServerStart, StringComparison.OrdinalIgnoreCase)
            || part.Contains('\\')
            || part[0] is '/' or '~')
        {
            return true;
        }

        var hasMailMark = part.IndexOf('@') > 0;
        var hasPeriod = part.Contains('.');
        if (hasPeriod && (hasMailMark || part.Contains('/')))
        {
            return true;
        }

        // For example "example.com" or "notes.txt". A capital letter after the period is the start
        // of a sentence that lacks a space.
        var end = part[(part.LastIndexOf('.') + 1)..];
        return hasPeriod && end.Length > 0 && !part.Contains(',') && char.IsLower(end[0]);
    }

    // For example "e.g" or "Ph.D"
    private static bool IsAbbreviation(ReadOnlySpan<char> part)
    {
        const int MaximumLength = 2;
        if (!part.Contains('.'))
        {
            return false;
        }

        foreach (var range in part.Split('.'))
        {
            if (part[range].Length > MaximumLength)
            {
                return false;
            }
        }

        return true;
    }
}
