using System;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Css.Syntax;

// The end of the input also ends all blocks, strings, addresses and comments that are still open. If the original text of a value is used
// somewhere else, it needs these ends, or everything after it would become a part of the value.
internal static class CssUnfinishedText
{
    private const char ReplacementCharacter = '\uFFFD';

    // The text can only be incomplete at the end of the input.
    public static string Complete(ReadOnlySpan<char> text, bool isAtEndOfInput)
    {
        if (isAtEndOfInput)
        {
            return CompleteTokens(text.ToString());
        }

        // The backslash is just a sign because of the line break after it.
        return EndsWithBackslash(text)
            ? $"{text}\n"
            : text.ToString();
    }

    private static string CompleteTokens(string text)
    {
        var tokenizer = new CssTokenizer(text);
        var ends = new Stack<char>();
        var lastStart = 0;
        var lastKind = CssTokenKind.EndOfFile;
        var token = tokenizer.ReadTokenOrComment();
        while (token.Kind is not CssTokenKind.EndOfFile)
        {
            lastStart = tokenizer.TokenStart;
            lastKind = token.Kind;
            if (token.BlockKind is CssBlockKind.Start)
            {
                ends.Push(GetEnd(token.Kind));
            }
            else if (token.BlockKind is CssBlockKind.End)
            {
                ends.Pop();
            }

            token = tokenizer.ReadTokenOrComment();
        }

        var lastEnd = FindTokenEnd(text.AsSpan(lastStart), lastKind);
        if (ends.Count == 0 && lastEnd.Length == 0 && !EndsWithBackslash(text))
        {
            return text;
        }

        var output = new StringBuilder(text);
        if (EndsWithBackslash(text) && lastKind is not CssTokenKind.Comment)
        {
            // Such a backslash is a part of the name before it, but not of a string.
            output.Length--;
            if (lastKind is not CssTokenKind.String)
            {
                output.Append(ReplacementCharacter);
            }
        }

        output.Append(lastEnd);
        while (ends.TryPop(out var end))
        {
            output.Append(end);
        }

        return output.ToString();
    }

    private static char GetEnd(CssTokenKind kind)
    {
        return kind switch
        {
            CssTokenKind.LeftBrace => '}',
            CssTokenKind.LeftBracket => ']',
            CssTokenKind.LeftParenthesis => ')',
            CssTokenKind.Function => ')',
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The token does not start a block."),
        };
    }

    // The characters that the last token lacks
    private static string FindTokenEnd(ReadOnlySpan<char> token, CssTokenKind kind)
    {
        return kind switch
        {
            CssTokenKind.String when token.Length == 1 || token[^1] != token[0] || EndsWithBackslash(token[..^1]) => token[..1].ToString(),
            CssTokenKind.Url or CssTokenKind.BadUrl when token[^1] is not ')' || EndsWithBackslash(token[..^1]) => ")",
            CssTokenKind.Comment when token.Length < "/**/".Length || !token.EndsWith("*/") => "*/",
            _ => "",
        };
    }

    // Two backslashes are a single character that is escaped.
    private static bool EndsWithBackslash(ReadOnlySpan<char> text)
    {
        var count = text.Length - text.TrimEnd('\\').Length;
        return count % 2 != 0;
    }
}
