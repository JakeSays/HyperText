using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// The content of a part of the edge of a page: "@top-left { content: 'Title' }".
internal sealed class CssPageMarginRule : CssRule
{
    // The name of the part in lower case. The character "@" does not belong to it.
    public string Name { get; }

    public ImmutableArray<CssDeclaration> Declarations { get; }

    public CssPageMarginRule(CssSourceRange range, string name, ImmutableArray<CssDeclaration> declarations)
        : base(range)
    {
        Name = name;
        Declarations = declarations;
    }
}
