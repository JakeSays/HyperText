using System;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// Finds places in the text of a style sheet that the parser does not remember.
internal static class TextScanner
{
    // The start of the white space directly before a place
    public static int FindSpaceStart(string text, int position)
    {
        while (position > 0 && IsWhiteSpace(text[position - 1]))
        {
            position--;
        }

        return position;
    }

    // The end of the white space directly after a place
    public static int FindSpaceEnd(string text, int position)
    {
        while (position < text.Length && IsWhiteSpace(text[position]))
        {
            position++;
        }

        return position;
    }

    // The white space directly before a place
    public static string GetSpaceBefore(string text, int position)
    {
        return text[FindSpaceStart(text, position)..position];
    }

    public static bool IsBlank(string text, CssSourceRange range)
    {
        return FindSpaceEnd(text, range.Start) >= range.End;
    }

    // The start of the first token in the range. White space and comments do not count. If there is
    // nothing else, the result is the end of the last comment.
    public static int FindContentStart(string text, CssSourceRange range, out bool hasContent)
    {
        var tokenizer = new CssTokenizer(text, range.Start);
        var token = tokenizer.ReadToken();
        if (token.Kind is CssTokenKind.WhiteSpace)
        {
            token = SkipWhiteSpace(tokenizer);
        }

        hasContent = token.Kind is not CssTokenKind.EndOfFile && tokenizer.TokenStart < range.End;
        return hasContent
            ? tokenizer.TokenStart
            : int.Max(range.Start, FindSpaceStart(text, range.End));
    }

    // The place after the last token in the range. White space and comments do not count.
    public static int FindContentEnd(string text, CssSourceRange range)
    {
        var tokenizer = new CssTokenizer(text, range.Start);
        var end = range.Start;
        var token = tokenizer.ReadToken();
        while (token.Kind is not CssTokenKind.EndOfFile && tokenizer.Position <= range.End)
        {
            if (token.Kind is not CssTokenKind.WhiteSpace)
            {
                end = tokenizer.Position;
            }

            token = tokenizer.ReadToken();
        }

        return end;
    }

    // The place after the semicolon that ends a declaration, or null if there is none
    public static int? FindSemicolonEnd(string text, int position)
    {
        var tokenizer = new CssTokenizer(text, position);
        return SkipWhiteSpace(tokenizer).Kind is CssTokenKind.Semicolon
            ? tokenizer.Position
            : null;
    }

    // The value of a declaration as it is in the text. The word "!important" does not belong to it.
    public static string GetValueText(string text, CssSourceRange declaration, bool isImportant)
    {
        var tokenizer = new CssTokenizer(text, declaration.Start);
        while (tokenizer.ReadToken().Kind is not (CssTokenKind.Colon or CssTokenKind.EndOfFile))
        {
            // The name and the white space after it do not belong to the value.
        }

        var start = tokenizer.Position;
        var end = FindContentEnd(text, declaration);
        if (isImportant)
        {
            end = text.LastIndexOf('!', end - 1);
        }

        return end > start
            ? text[start..end].Trim()
            : "";
    }

    // The white space at the start of the line
    public static string GetIndentation(string text, int position)
    {
        var start = position;
        while (start > 0 && text[start - 1] is not ('\n' or '\r' or '\f'))
        {
            start--;
        }

        var end = start;
        while (end < position && text[end] is ' ' or '\t')
        {
            end++;
        }

        return text[start..end];
    }

    public static bool HasLineBreak(string text)
    {
        return text.AsSpan().ContainsAny('\n', '\r', '\f');
    }

    private static CssToken SkipWhiteSpace(CssTokenizer tokenizer)
    {
        // Comments can separate several parts of the white space.
        var token = tokenizer.ReadToken();
        while (token.Kind is CssTokenKind.WhiteSpace)
        {
            token = tokenizer.ReadToken();
        }

        return token;
    }

    private static bool IsWhiteSpace(char character)
    {
        return character is ' ' or '\t' or '\n' or '\r' or '\f';
    }
}
