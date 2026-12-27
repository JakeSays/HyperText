using System.Collections.Immutable;
using Std.Html.Css.Properties;

namespace Std.Html.Style.Cascade;

// The declarations of one rule, of one "style" attribute or of the old attributes of an element. Everything with the same
// declarations shares one object, so that the cascade can compare references.
internal sealed class StyleBlock
{
    public ImmutableArray<CssDeclaration> Declarations { get; }

    public bool HasImportant { get; }

    public StyleBlock(ImmutableArray<CssDeclaration> declarations)
    {
        Declarations = declarations;
        foreach (var declaration in declarations)
        {
            HasImportant |= declaration.IsImportant;
        }
    }
}
