using System.Linq;
using System.Text;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// The text between the name of a rule and its block, in the usual form
internal static class PreludeText
{
    public static string Create(ParsedRule rule)
    {
        return rule.Node switch
        {
            CssStyleRule style => style.Selectors.ToString(),
            CssMediaRule media => media.Queries.ToString(),
            CssKeyframeRule keyframe => string.Join(", ", keyframe.Offsets.Select(static offset => offset.ToString())),
            _ => Simplify(rule.Source.Text, RuleLayout.Create(rule.Source.Text, rule.Node).Prelude),
        };
    }

    // Replaces the text, which must be complete.
    public static TextEdits CreateChange(ParsedRule rule, string prelude)
    {
        var layout = RuleLayout.Create(rule.Source.Text, rule.Node);
        var space = layout.Name is not null && layout.Prelude.Start == layout.NameEnd
            ? " "
            : "";
        var edits = new TextEdits();
        edits.Replace(layout.Prelude, $"{space}{prelude}");
        return edits;
    }

    // Removes the comments, and replaces all white space by single spaces.
    private static string Simplify(string text, CssSourceRange range)
    {
        var output = new StringBuilder();
        var tokenizer = new CssTokenizer(text, range.Start);
        CssToken? previous = null;
        var token = tokenizer.ReadToken();
        while (token.Kind is not CssTokenKind.EndOfFile && tokenizer.Position <= range.End)
        {
            if (previous is { } last && last.NeedsSeparator(token))
            {
                output.Append("/**/");
            }

            if (token.Kind is CssTokenKind.Url)
            {
                output.Append("url(");
                CssTextFormat.AppendString(output, token.Text.Span);
                output.Append(')');
            }
            else
            {
                token.AppendTo(output);
            }

            previous = token;
            token = tokenizer.ReadToken();
        }

        return output.ToString();
    }
}
