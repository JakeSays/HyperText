using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// A rule that contains other rules.
internal abstract class CssGroupRule : CssRule
{
    public ImmutableArray<CssRule> Rules { get; }

    protected CssGroupRule(CssSourceRange range, ImmutableArray<CssRule> rules)
        : base(range)
    {
        Rules = rules;
    }
}
