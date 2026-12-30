using System.Collections.Immutable;
using HyperText.Css.Conditions;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules that only apply to certain screens or to paper: "@media (width < 600px) { … }".
internal sealed class CssMediaRule : CssGroupRule
{
    public CssMediaQueryList Queries { get; }

    public CssMediaRule(CssSourceRange range, CssMediaQueryList queries, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Queries = queries;
    }
}
