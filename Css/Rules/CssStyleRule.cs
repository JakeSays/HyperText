using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Declarations for the elements that match a selector: "p > a { color: red }".
internal sealed class CssStyleRule : CssGroupRule
{
    public CssSelectorList Selectors { get; }

    // The declarations in front of the first nested rule. Those after it are in rules of the type
    // "CssNestedDeclarations".
    public ImmutableArray<CssDeclaration> Declarations { get; }

    public CssStyleRule(
        CssSourceRange range,
        CssSelectorList selectors,
        ImmutableArray<CssDeclaration> declarations,
        ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Selectors = selectors;
        Declarations = declarations;
    }
}
