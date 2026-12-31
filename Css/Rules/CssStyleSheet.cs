using System.Collections.Immutable;

namespace HyperText.Css.Rules;

// The rules of a "<style>" element or of a file.
internal sealed class CssStyleSheet
{
    public ImmutableArray<CssRule> Rules { get; }

    public CssNamespaces Namespaces { get; }

    // The source, which the ranges of the rules refer to
    public string Text { get; }

    // The URI of the file, or null if the style sheet is a part of the document
    public string? BaseUri { get; }

    public CssStyleSheet(ImmutableArray<CssRule> rules, CssNamespaces namespaces, string text, string? baseUri)
    {
        Rules = rules;
        Namespaces = namespaces;
        Text = text;
        BaseUri = baseUri;
    }

    public static CssStyleSheet Parse(string text, CssParserContext context)
    {
        return new CssRuleParser(text, context).ReadStyleSheet();
    }
}
