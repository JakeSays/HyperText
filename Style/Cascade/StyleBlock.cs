using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Style.Formulas;

namespace HyperText.Style.Cascade;

// The declarations of one rule, of one "style" attribute or of the old attributes of an element.
// Everything with the same declarations shares one object, so that the cascade can compare
// references.
internal sealed class StyleBlock
{
    public ImmutableArray<CssDeclaration> Declarations { get; }

    // The lengths in the attributes of a formula that are not properties
    public ImmutableArray<FormulaLength> FormulaLengths { get; }

    public bool HasImportant { get; }

    public StyleBlock(ImmutableArray<CssDeclaration> declarations)
        : this(declarations, [])
    {
    }

    public StyleBlock(ImmutableArray<CssDeclaration> declarations, ImmutableArray<FormulaLength> formulaLengths)
    {
        Declarations = declarations;
        FormulaLengths = formulaLengths;
        foreach (var declaration in declarations)
        {
            HasImportant |= declaration.IsImportant;
        }
    }
}
