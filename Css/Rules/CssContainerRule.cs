using System.Collections.Immutable;
using HyperText.Css.Conditions;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules that depend on an element around the matching one: "@container sidebar (width > 400px) { …
// }".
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
