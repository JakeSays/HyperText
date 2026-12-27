using Std.Html.Css.Selectors;
using Std.Html.Style.Cascade;
using Std.Html.Style.Selectors;

namespace Std.Html.Style.Rules;

// One selector with its declarations. A rule with several selectors becomes several of these.
internal sealed class StyleRule
{
    public CssSelector Selector { get; }

    public SelectorContext Context { get; }

    public StyleBlock Block { get; }

    public StyleOrigin Origin { get; }

    public CssSpecificity Specificity { get; }

    // The layer, or null if the rule does not belong to one.
    public CascadeLayer? Layer { get; }

    public StyleScope? Scope { get; }

    // The place among all rules of the tree
    public int Position { get; }

    // The part of the element that the rule is for, such as "::before". It is null for the element itself.
    public CssPseudoElementSelector? PseudoElement { get; }

    // Whether the name and the attributes of an element are enough to know that the rule applies.
    public bool IsSimple { get; }

    public CssCompoundSelector Subject => Selector.Compounds[0];

    public StyleRule(
        CssSelector selector,
        SelectorContext context,
        StyleBlock block,
        StyleOrigin origin,
        CssSpecificity specificity,
        CascadeLayer? layer,
        StyleScope? scope,
        int position)
    {
        Selector = selector;
        Context = context;
        Block = block;
        Origin = origin;
        Specificity = specificity;
        Layer = layer;
        Scope = scope;
        Position = position;
        PseudoElement = FindPseudoElement(selector.Compounds[0]);
        IsSimple = scope is null && PseudoElement is null && selector.Compounds.Length == 1 && HasOnlyFixedParts(selector.Compounds[0]);
    }

    private static CssPseudoElementSelector? FindPseudoElement(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            // These two are for elements in another tree, and not for a part of an element.
            if (selector is CssPseudoElementSelector { PseudoElement: not (CssPseudoElement.Slotted or CssPseudoElement.Part) } pseudoElement)
            {
                return pseudoElement;
            }
        }

        return null;
    }

    private static bool HasOnlyFixedParts(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            if (selector is not (CssTypeSelector or CssClassSelector or CssIdSelector or CssAttributeSelector))
            {
                return false;
            }
        }

        return true;
    }
}
