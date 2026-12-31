using System;
using HyperText.Css;
using HyperText.Dom;

namespace HyperText.Style.Anchors;

// The shadow roots with the style sheets that contain the names in the properties for anchors. A
// name from the document does not have one.
internal sealed class AnchorTrees
{
    // The style of nearly every element
    public static readonly AnchorTrees None = new(null, null, null, null);

    // For "anchor-name"
    public ShadowRoot? Names { get; }

    // For "anchor-scope"
    public ShadowRoot? Scope { get; }

    // For "position-anchor"
    public ShadowRoot? DefaultAnchor { get; }

    // For "position-try-fallbacks"
    public ShadowRoot? Fallbacks { get; }

    private AnchorTrees(ShadowRoot? names, ShadowRoot? scope, ShadowRoot? defaultAnchor, ShadowRoot? fallbacks)
    {
        Names = names;
        Scope = scope;
        DefaultAnchor = defaultAnchor;
        Fallbacks = fallbacks;
    }

    public static bool HasNames(CssPropertyId property)
    {
        return property is CssPropertyId.AnchorName or CssPropertyId.AnchorScope or CssPropertyId.PositionAnchor or CssPropertyId.PositionTryFallbacks;
    }

    public AnchorTrees Change(CssPropertyId property, ShadowRoot? tree)
    {
        return property switch
        {
            CssPropertyId.AnchorName => new AnchorTrees(tree, Scope, DefaultAnchor, Fallbacks),
            CssPropertyId.AnchorScope => new AnchorTrees(Names, tree, DefaultAnchor, Fallbacks),
            CssPropertyId.PositionAnchor => new AnchorTrees(Names, Scope, tree, Fallbacks),
            CssPropertyId.PositionTryFallbacks => new AnchorTrees(Names, Scope, DefaultAnchor, tree),
            _ => throw new ArgumentOutOfRangeException(nameof(property), property, "The property does not contain names of anchors."),
        };
    }

    public bool HasSameTrees(AnchorTrees other)
    {
        return Names == other.Names && Scope == other.Scope && DefaultAnchor == other.DefaultAnchor && Fallbacks == other.Fallbacks;
    }
}
