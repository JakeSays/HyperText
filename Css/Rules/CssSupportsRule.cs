using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules that only apply if the browser supports something: "@supports (display: grid) { … }".
internal sealed class CssSupportsRule : CssGroupRule
{
    // The text of the condition with single spaces.
    public string Condition { get; }

    public bool IsSupported { get; }

    public CssSupportsRule(CssSourceRange range, string condition, bool isSupported, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Condition = condition;
        IsSupported = isSupported;
    }
}
