using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Only defines the order of layers: "@layer reset, base;".
internal sealed class CssLayerOrderRule : CssRule
{
    public ImmutableArray<string> Names { get; }

    public CssLayerOrderRule(CssSourceRange range, ImmutableArray<string> names)
        : base(range)
    {
        Names = names;
    }
}
