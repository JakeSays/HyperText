using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Another position for an element that does not fit next to its anchor: "@position-try --below {
// top: anchor(bottom) }".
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
