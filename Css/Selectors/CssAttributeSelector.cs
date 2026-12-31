using System;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector for an attribute, such as "[href^='https:']".
internal sealed class CssAttributeSelector : CssSimpleSelector
{
    // Null if the selector does not have a prefix.
    public string? Prefix { get; }

    // An empty string stands for attributes outside of all namespaces. Null matches every
    // namespace.
    public string? Namespace { get; }

    public string LocalName { get; }

    public CssAttributeMatch Match { get; }

    public string Value { get; }

    // Whether the selector ends with "i". HTML also defines some attributes whose values always
    // ignore the case.
    public bool IgnoresCase { get; }

    public CssAttributeSelector(string? prefix, string? namespaceUri, string localName, CssAttributeMatch match, string value, bool ignoresCase)
    {
        Prefix = prefix;
        Namespace = namespaceUri;
        LocalName = localName;
        Match = match;
        Value = value;
        IgnoresCase = ignoresCase;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return CssSpecificity.Class;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append('[');

        // If the prefix is missing, the attribute is outside of all namespaces. An empty prefix
        // means the same.
        if (Prefix is not "")
        {
            CssNamespacePrefix.AppendTo(output, Prefix);
        }

        CssTextFormat.AppendIdentifier(output, LocalName);
        if (Match is not CssAttributeMatch.Exists)
        {
            output.Append(GetOperator(Match));
            CssTextFormat.AppendString(output, Value);
            if (IgnoresCase)
            {
                output.Append(" i");
            }
        }

        output.Append(']');
    }

    private static string GetOperator(CssAttributeMatch match)
    {
        return match switch
        {
            CssAttributeMatch.Exists => "",
            CssAttributeMatch.Equal => "=",
            CssAttributeMatch.Word => "~=",
            CssAttributeMatch.Hyphen => "|=",
            CssAttributeMatch.Start => "^=",
            CssAttributeMatch.End => "$=",
            CssAttributeMatch.Substring => "*=",
            _ => throw new ArgumentOutOfRangeException(nameof(match), match, "The comparison is not defined."),
        };
    }
}
