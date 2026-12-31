using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Rules in a layer of the cascade: "@layer base { … }".
internal sealed class CssLayerRule : CssGroupRule
{
    // The name as text of CSS, with dots between its parts. If the layer does not have a name, the
    // text is empty, and the layer is different from all others.
    public string Name { get; }

    public CssLayerRule(CssSourceRange range, string name, ImmutableArray<CssRule> rules)
        : base(range, rules)
    {
        Name = name;
    }
}
