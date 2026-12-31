using System;
using System.Text;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// The text that an application adds to a style sheet. It must not have an influence on anything
// around it.
internal static class InsertedText
{
    private const string StyleEndTag = "</style";

    // Ends everything that is still open, and removes white space and comments around the text. The
    // result is null if the text would also end a block around it.
    public static string? Complete(string text)
    {
        var tokenizer = new CssTokenizer(text);
        int? start = null;
        var end = 0;
        var depth = 0;
        var token = tokenizer.ReadToken();
        while (token.Kind is not CssTokenKind.EndOfFile)
        {
            if (token.BlockKind is CssBlockKind.None && depth == 0 && IsBlockEnd(token.Kind))
            {
                return null;
            }

            depth += GetDepthChange(token);
            if (token.Kind is not CssTokenKind.WhiteSpace)
            {
                start ??= tokenizer.TokenStart;
                end = tokenizer.Position;
            }

            token = tokenizer.ReadToken();
        }

        return start is { } first
            ? CssUnfinishedText.Complete(text.AsSpan(first, end - first), true)
            : "";
    }

    // The text of a single rule, with a semicolon if it does not have a block. The result is null
    // if something follows the rule.
    public static string? CompleteRule(string text)
    {
        if (Complete(text) is not { Length: > 0 } rule)
        {
            return null;
        }

        var tokenizer = new CssTokenizer(rule);
        var token = tokenizer.ReadToken();
        var hasName = token.Kind is CssTokenKind.AtKeyword;
        var hasBlock = false;
        var depth = 0;
        while (token.Kind is not CssTokenKind.EndOfFile)
        {
            hasBlock |= depth == 0 && token.Kind is CssTokenKind.LeftBrace;
            depth += GetDepthChange(token);
            var isEndOfBlock = hasBlock && token.Kind is CssTokenKind.RightBrace;
            var isEndOfStatement = hasName && token.Kind is CssTokenKind.Semicolon;
            if (depth == 0 && (isEndOfBlock || isEndOfStatement))
            {
                return tokenizer.Position == rule.Length
                    ? rule
                    : null;
            }

            token = tokenizer.ReadToken();
        }

        // These are declarations for the block of a rule, or a rule such as "@import".
        return rule.EndsWith(';')
            ? rule
            : $"{rule};";
    }

    public static bool IsNamespace(string rule)
    {
        var token = new CssTokenizer(rule).ReadToken();
        return token.Kind is CssTokenKind.AtKeyword && CssRuleKinds.Find(token.Text.Span) is CssRuleKind.Namespace;
    }

    // Whether a token of this kind is outside of all blocks.
    public static bool Contains(string text, CssTokenKind kind)
    {
        var tokenizer = new CssTokenizer(text);
        var depth = 0;
        var token = tokenizer.ReadToken();
        while (token.Kind is not CssTokenKind.EndOfFile)
        {
            if (depth == 0 && token.Kind == kind)
            {
                return true;
            }

            depth += GetDepthChange(token);
            token = tokenizer.ReadToken();
        }

        return false;
    }

    // A "<style>" element ends at the first end tag in its text, also in a string or in a comment.
    public static string ProtectEndTag(string text)
    {
        if (!text.Contains(StyleEndTag, StringComparison.OrdinalIgnoreCase))
        {
            return text;
        }

        const string TagStart = "</";
        var output = new StringBuilder();
        var tokenizer = new CssTokenizer(text);
        var token = tokenizer.ReadTokenOrComment();
        while (token.Kind is not CssTokenKind.EndOfFile)
        {
            var tokenText = text[tokenizer.TokenStart..tokenizer.Position];
            if (token.Kind is CssTokenKind.Comment)
            {
                output.Append(tokenText.Replace(TagStart, "< /", StringComparison.Ordinal));
            }
            else if (token.IsDelimiter('<') && text.AsSpan(tokenizer.Position).StartsWith('/'))
            {
                // A comment between the characters does not change their meaning.
                output.Append(tokenText).Append("/**/");
            }
            else
            {
                // An escape sequence stands for the same character.
                output.Append(tokenText.Replace(TagStart, @"<\/", StringComparison.Ordinal));
            }

            token = tokenizer.ReadTokenOrComment();
        }

        return output.ToString();
    }

    private static int GetDepthChange(in CssToken token)
    {
        return token.BlockKind switch
        {
            CssBlockKind.None => 0,
            CssBlockKind.Start => 1,
            CssBlockKind.End => -1,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token.BlockKind, "The kind of the block is not defined."),
        };
    }

    private static bool IsBlockEnd(CssTokenKind kind)
    {
        return kind is CssTokenKind.RightBrace or CssTokenKind.RightBracket or CssTokenKind.RightParenthesis;
    }
}
