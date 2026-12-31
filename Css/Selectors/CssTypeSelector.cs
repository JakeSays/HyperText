using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector for the name of an element, such as "div", "svg|a" or "*".
internal sealed class CssTypeSelector : CssSimpleSelector
{
    // The prefix is null if the selector does not have one, or if it stands for the default
    // namespace.
    public string? Prefix { get; }

    // An empty string stands for elements outside of all namespaces. Null matches every namespace.
    public string? Namespace { get; }

    // Null matches every name.
    public string? LocalName { get; }

    // The parser adds a type selector if a default namespace has to apply to a selector such as
    // ".a".
    public bool IsImplicit { get; }

    public CssTypeSelector(string? prefix, string? namespaceUri, string? localName, bool isImplicit)
    {
        Prefix = prefix;
        Namespace = namespaceUri;
        LocalName = localName;
        IsImplicit = isImplicit;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return LocalName is null
            ? CssSpecificity.Zero
            : CssSpecificity.Type;
    }

    public override void AppendTo(StringBuilder output)
    {
        if (IsImplicit)
        {
            return;
        }

        CssNamespacePrefix.AppendTo(output, Prefix);
        if (LocalName is null)
        {
            output.Append('*');
        }
        else
        {
            CssTextFormat.AppendIdentifier(output, LocalName);
        }
    }
}
