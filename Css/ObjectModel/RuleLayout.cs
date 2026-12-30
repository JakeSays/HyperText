using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// The places of the parts of a rule in the text: "@name prelude { block }".
internal readonly struct RuleLayout
{
    // The name after "@", or null if the rule starts with its prelude.
    public string? Name { get; }

    // The place after the name
    public int NameEnd { get; }

    // From the first token to the last one. White space and comments around it do not count.
    public CssSourceRange Prelude { get; }

    // The text between the braces, or null if the rule ends with a semicolon.
    public CssSourceRange? Block { get; }

    private RuleLayout(string? name, int nameEnd, CssSourceRange prelude, CssSourceRange? block)
    {
        Name = name;
        NameEnd = nameEnd;
        Prelude = prelude;
        Block = block;
    }

    // The text is complete, so every block has an end.
    public static RuleLayout Create(string text, CssRule rule)
    {
        var range = rule.Range;
        if (rule is CssNestedDeclarations or CssFunctionDeclarations)
        {
            return new RuleLayout(null, range.Start, new CssSourceRange(range.Start, range.Start), range);
        }

        var tokenizer = new CssTokenizer(text, range.Start);
        var token = tokenizer.ReadToken();
        string? name = null;
        var nameEnd = range.Start;
        if (token.Kind is CssTokenKind.AtKeyword)
        {
            name = CssCharacters.ToLowercase(token.Text.ToString());
            nameEnd = tokenizer.Position;
            token = tokenizer.ReadToken();
        }

        int? preludeStart = null;
        var preludeEnd = nameEnd;
        var depth = 0;
        while (token.Kind is not CssTokenKind.EndOfFile && tokenizer.Position <= range.End)
        {
            if (depth == 0 && token.Kind is CssTokenKind.LeftBrace)
            {
                return new RuleLayout(name, nameEnd, CreatePrelude(), new CssSourceRange(tokenizer.Position, range.End - 1));
            }

            if (depth == 0 && token.Kind is CssTokenKind.Semicolon)
            {
                break;
            }

            if (token.BlockKind is CssBlockKind.Start)
            {
                depth++;
            }
            else if (token.BlockKind is CssBlockKind.End)
            {
                depth--;
            }

            if (token.Kind is not CssTokenKind.WhiteSpace)
            {
                preludeStart ??= tokenizer.TokenStart;
                preludeEnd = tokenizer.Position;
            }

            token = tokenizer.ReadToken();
        }

        return new RuleLayout(name, nameEnd, CreatePrelude(), null);

        CssSourceRange CreatePrelude()
        {
            return new CssSourceRange(preludeStart ?? nameEnd, preludeEnd);
        }
    }
}
