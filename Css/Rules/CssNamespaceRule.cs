using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// Defines a prefix for selectors: "@namespace svg url(http://www.w3.org/2000/svg);".
internal sealed class CssNamespaceRule : CssRule
{
    // The prefix is null for the default namespace.
    public string? Prefix { get; }

    public string Address { get; }

    public CssNamespaceRule(CssSourceRange range, string? prefix, string address)
        : base(range)
    {
        Prefix = prefix;
        Address = address;
    }
}
