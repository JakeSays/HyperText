using System.Collections.Immutable;
using Std.Html.Css.Conditions;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// Rules that depend on an element around the matching one: "@container sidebar (width > 400px) { … }".
internal sealed class CssContainerRule : CssGroupRule
{
    // One of the queries has to be true.
    public ImmutableArray<CssContainerQuery> Queries { get; }

    public CssContainerRule(CssSourceRange range, ImmutableArray<CssContainerQuery> queries, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Queries = queries;
    }
}
