using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// The style of printed pages: "@page chapter:first { margin: 2cm }".
internal sealed class CssPageRule : CssRule
{
    // The value of the property "page" for the content. The rule applies to all pages if it is null.
    public string? Name { get; }

    public CssPagePosition Position { get; }

    public ImmutableArray<CssDeclaration> Declarations { get; }

    public ImmutableArray<CssPageMarginRule> Margins { get; }

    public CssPageRule(
        CssSourceRange range,
        string? name,
        CssPagePosition position,
        ImmutableArray<CssDeclaration> declarations,
        ImmutableArray<CssPageMarginRule> margins)
        : base(range)
    {
        Name = name;
        Position = position;
        Declarations = declarations;
        Margins = margins;
    }
}
