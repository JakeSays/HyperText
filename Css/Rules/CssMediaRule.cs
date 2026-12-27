using System.Collections.Immutable;
using Std.Html.Css.Conditions;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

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
