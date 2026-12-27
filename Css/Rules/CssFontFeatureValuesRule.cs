using System.Collections.Immutable;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// Defines words for the numbers of font features: "@font-feature-values Gabriola { @swash { flowing: 1 } }".
internal sealed class CssFontFeatureValuesRule : CssRule
{
    public ImmutableArray<string> Families { get; }

    public ImmutableArray<CssFontFeatureName> Names { get; }

    public CssFontFeatureValuesRule(CssSourceRange range, ImmutableArray<string> families, ImmutableArray<CssFontFeatureName> names)
        : base(range)
    {
        Families = families;
        Names = names;
    }
}
