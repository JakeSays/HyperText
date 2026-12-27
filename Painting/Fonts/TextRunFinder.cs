using System;
using System.Collections.Generic;
using HarfBuzzSharp;

namespace Std.Html.Painting.Fonts;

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
        var runStart = 0;
        var script = Script.Common;
        var isEmoji = false;
        var index = 0;
        while (index < end)
        {
            if (script == Script.Latin && !isEmoji)
            {
                index = int.Max(FindLatinEnd(text, index), index);
                if (index == end)
                {
                    break;
                }
            }

            var emojiEnd = EmojiScanner.FindEnd(text, index, end);
            if (emojiEnd > index)
            {
                if (!isEmoji && index > runStart)
                {
                    runs.Add(new TextRun(runStart, index, script, false));
                    runStart = index;
                }

                isEmoji = true;
                index = emojiEnd;
                continue;
            }

            if (isEmoji)
            {
                runs.Add(new TextRun(runStart, index, Script.Common, true));
                runStart = index;
                isEmoji = false;
            }

            // Spaces and punctuation belong to the text around them.
            var character = EmojiScanner.GetCharacter(text, index, end);
            var characterScript = UnicodeFunctions.Default.GetScript(character);
            var isNeutral = characterScript == Script.Common || characterScript == Script.Inherited || characterScript == Script.Unknown;
            if (!isNeutral && characterScript != script)
            {
                if (script != Script.Common && index > runStart)
                {
                    runs.Add(new TextRun(runStart, index, script, false));
                    runStart = index;
                }

                script = characterScript;
            }

            index += EmojiScanner.GetLength(character);
        }

        if (runStart < end)
        {
            runs.Add(new TextRun(runStart, end, isEmoji ? Script.Common : script, isEmoji));
        }

        return runs;
    }

    private static bool IsLatin(ReadOnlySpan<char> text)
    {
        return FindOther(text) == text.Length;
    }

    // Skips Latin text with its usual punctuation. Nearly all long texts consist of it, and the exact search is much slower.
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

    // Quotation marks, dashes, special spaces and similar characters that never are a part of an emoji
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
