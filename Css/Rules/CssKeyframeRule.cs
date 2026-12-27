using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Rules;

// One step of an animation: "from, 50% { opacity: 0 }".
internal sealed class CssKeyframeRule : CssRule
{
    public ImmutableArray<CssKeyframeOffset> Offsets { get; }

    public ImmutableArray<CssDeclaration> Declarations { get; }

    public CssKeyframeRule(CssSourceRange range, ImmutableArray<CssKeyframeOffset> offsets, ImmutableArray<CssDeclaration> declarations)
        : base(range)
    {
        Offsets = offsets;
        Declarations = declarations;
    }
}
