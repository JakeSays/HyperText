using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules for one part of the document: "@scope (.card) to (.content) { … }".
internal sealed class CssScopeRule : CssGroupRule
{
    // Which elements are the root of a scope. If this is null, the root is the parent of the
    // element with the style sheet.
    public CssSelectorList? Start { get; }

    // Which elements are not a part of the scope anymore.
    public CssSelectorList? End { get; }

    public CssScopeRule(CssSourceRange range, CssSelectorList? start, CssSelectorList? end, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Start = start;
        End = end;
    }
}
