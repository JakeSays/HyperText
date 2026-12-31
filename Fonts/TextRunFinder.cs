using System;
using System.Collections.Generic;
using HarfBuzzSharp;

namespace HyperText.Fonts;

// Splits a text where the writing system changes, and around emoji.
internal static class TextRunFinder
{
    private const char LastLatin = '\u024F';

    public static List<TextRun> Find(string text)
    {
        var end = text.Length;
        if (IsLatin(text))
        {
            return [new TextRun(0, end, Script.Latin, false)];
        }

        var runs = new List<TextRun>();
        var scripts = new ScriptRunFinder(text);
        var script = Script.Common;
        var scriptEnd = 0;
        var index = 0;
        while (index < end)
        {
            var emojiStart = FindEmoji(text, index, out var emojiEnd);
            while (index < emojiStart)
            {
                while (scriptEnd <= index)
                {
                    scriptEnd = scripts.FindEnd(out script);
                }

                var runEnd = int.Min(scriptEnd, emojiStart);
                runs.Add(new TextRun(index, runEnd, script, false));
                index = runEnd;
            }

            if (index < emojiEnd)
            {
                runs.Add(new TextRun(index, emojiEnd, Script.Common, true));
                index = emojiEnd;
            }
        }

        return runs;
    }

    // Finds the next emoji and all others that directly follow it. If there are none, the start is
    // the end of the text.
    private static int FindEmoji(string text, int index, out int emojiEnd)
    {
        var end = text.Length;
        var start = index;
        while (start < end)
        {
            start = int.Max(FindLatinEnd(text, start), start);
            if (start == end)
            {
                break;
            }

            emojiEnd = EmojiScanner.FindEnd(text, start, end);
            if (emojiEnd == start)
            {
                start += EmojiScanner.GetLength(EmojiScanner.GetCharacter(text, start, end));
                continue;
            }

            while (emojiEnd < end && EmojiScanner.FindEnd(text, emojiEnd, end) is var next && next > emojiEnd)
            {
                emojiEnd = next;
            }

            return start;
        }

        emojiEnd = end;
        return end;
    }

    private static bool IsLatin(ReadOnlySpan<char> text)
    {
        return FindOther(text) == text.Length;
    }

    // Skips Latin text with its usual punctuation. Nearly all long texts consist of it, and the
    // exact search is much slower.
    private static int FindLatinEnd(ReadOnlySpan<char> text, int start)
    {
        var index = start;
        while (index < text.Length)
        {
            index += FindOther(text[index..]);
            if (index < text.Length && !IsPunctuation(text[index]))
            {
                // A digit or sign can form an emoji together with the character after it.
                return index - 1;
            }

            index++;
        }

        return text.Length;
    }

    private static int FindOther(ReadOnlySpan<char> text)
    {
        var index = text.IndexOfAnyExceptInRange('\0', LastLatin);
        return index < 0
            ? text.Length
            : index;
    }

    // Quotation marks, dashes, special spaces and similar characters that never are a part of an
    // emoji
    private static bool IsPunctuation(char character)
    {
        const char ZeroWidthJoiner = '\u200D';
        const char DoubleExclamationMark = '\u203C';
        const char ExclamationQuestionMark = '\u2049';
        return character is >= '\u2000' and <= '\u206F'
            and not ZeroWidthJoiner
            and not DoubleExclamationMark
            and not ExclamationQuestionMark;
    }
}
