using System.Collections.Immutable;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// A function of the author: "@function --double(--x <length>) returns <length> { result:
// calc(var(--x) * 2) }".
internal sealed class CssFunctionRule : CssGroupRule
{
    public string Name { get; }

    public ImmutableArray<CssFunctionParameter> Parameters { get; }

    public CssSyntax ReturnType { get; }

    public CssFunctionRule(
        CssSourceRange range,
        string name,
        ImmutableArray<CssFunctionParameter> parameters,
        CssSyntax returnType,
        ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Name = name;
        Parameters = parameters;
        ReturnType = returnType;
    }
}
