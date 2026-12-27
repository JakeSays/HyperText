using System.Collections.Immutable;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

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
