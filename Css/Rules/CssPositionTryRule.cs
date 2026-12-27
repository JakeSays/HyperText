using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// Another position for an element that does not fit next to its anchor: "@position-try --below { top: anchor(bottom) }".
internal sealed class CssPositionTryRule : CssRule
{
    public string Name { get; }

    public ImmutableArray<CssDeclaration> Declarations { get; }

    public CssPositionTryRule(CssSourceRange range, string name, ImmutableArray<CssDeclaration> declarations)
        : base(range)
    {
        Name = name;
        Declarations = declarations;
    }
}
