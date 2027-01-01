using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;

namespace HyperText.Css.Changes;

// A rule together with the text that its places refer to
internal readonly struct ParsedRule
{
    public ParsedText Source { get; }

    public CssRule Node { get; }

    public StyleSheetRuleKind Kind => RuleStructure.GetKind(Node);

    public ReadOnlySpan<char> Text => Source.GetText(Node);

    public ParsedRule(ParsedText source, CssRule node)
    {
        Source = source;
        Node = node;
    }

    public ImmutableArray<ParsedRule> FindChildren()
    {
        var source = Source;
        return [.. RuleStructure.FindChildren(Node).Select(child => new ParsedRule(source, child))];
    }
}
