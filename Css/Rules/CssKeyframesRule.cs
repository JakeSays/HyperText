using System.Collections.Immutable;
using HyperText.Css.Syntax;

namespace HyperText.Css.Rules;

// The steps of an animation: "@keyframes fade { … }".
internal sealed class CssKeyframesRule : CssRule
{
    public string Name { get; }

    // Whether the rule has the old name "@-webkit-keyframes". A rule with the usual name has
    // priority over it.
    public bool HasOldName { get; }

    public ImmutableArray<CssKeyframeRule> Keyframes { get; }

    public CssKeyframesRule(CssSourceRange range, string name, bool hasOldName, ImmutableArray<CssKeyframeRule> keyframes)
        : base(range)
    {
        Name = name;
        HasOldName = hasOldName;
        Keyframes = keyframes;
    }
}
