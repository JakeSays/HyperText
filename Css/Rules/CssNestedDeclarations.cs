using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// Declarations inside of another rule that do not have selectors of their own. They apply to the elements of the rule around
// them, or to the root of the scope.
internal sealed class CssNestedDeclarations : CssRule
{
    // Whether the closest rule with elements is an "@scope".
    public bool IsInScope { get; }

    public ImmutableArray<CssDeclaration> Declarations { get; }

    public CssNestedDeclarations(CssSourceRange range, bool isInScope, ImmutableArray<CssDeclaration> declarations)
        : base(range)
    {
        IsInScope = isInScope;
        Declarations = declarations;
    }
}
