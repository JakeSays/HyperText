using System.Collections.Immutable;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// The style from which a new element starts its transitions: "@starting-style { … }".
internal sealed class CssStartingStyleRule : CssGroupRule
{
    public CssStartingStyleRule(CssSourceRange range, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
    }
}
