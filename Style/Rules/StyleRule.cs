using System.Linq;
using HyperText.Css.Selectors;
using HyperText.Style.Cascade;
using HyperText.Style.Containers;
using HyperText.Style.Selectors;

namespace HyperText.Style.Rules;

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

    // The conditions of "@container" around the rule, or null if there are none.
    public ContainerGroup? Containers { get; }

    // Whether the rule only counts for the start of transitions on new elements.
    public bool IsStartingStyle { get; }

    // The place among all rules of the tree
    public int Position { get; }

    // The part of the element that the rule is for, such as "::before". It is null for the element
    // itself.
    public CssPseudoElementSelector? PseudoElement { get; }

    // The part around this one, for example in "::before::marker", or null
    public CssPseudoElement? PseudoElementOwner { get; }

    // Whether the name and the attributes of an element are enough to know that the rule applies.
    public bool IsSimple { get; }

    // Whether the rule is only for a field that the theme draws. This depends on the style of the
    // field.
    public bool IsForTheme { get; }

    public CssCompoundSelector Subject => Selector.Compounds[0];

    // The compound for the element itself if the last one is only for a part of it, or null. In
    // "input::placeholder", this is "input".
    public CssCompoundSelector? PartOwner => Subject.Combinator is CssCombinator.InnerElement
        ? Selector.Compounds[1]
        : null;

    public StyleRule(CssSelector selector, StyleBlock block, StyleOrigin origin, CssSpecificity specificity, RulePlace place, int position)
    {
        Selector = selector;
        Block = block;
        Origin = origin;
        Specificity = specificity;
        Context = place.Context;
        Layer = place.Layer;
        Scope = place.Scope;
        Containers = place.Containers;
        IsStartingStyle = place.IsStartingStyle;
        Position = position;
        PseudoElement = FindPseudoElement(selector.Compounds[0], null);
        PseudoElementOwner = PseudoElement is null
            ? null
            : FindPseudoElement(selector.Compounds[0], PseudoElement)?.PseudoElement;
        IsSimple = Scope is null && PseudoElement is null && selector.Compounds.Length == 1 && HasOnlyFixedParts(selector.Compounds[0]);
        IsForTheme = PseudoElement is not null
            && selector.Compounds[0].Selectors.Any(static item => item is CssPseudoClassSelector { PseudoClass: CssPseudoClass.InThemedField });
    }

    // The last part of the compound, or the last one before another part
    private static CssPseudoElementSelector? FindPseudoElement(CssCompoundSelector compound, CssPseudoElementSelector? next)
    {
        CssPseudoElementSelector? result = null;
        foreach (var selector in compound.Selectors)
        {
            if (selector == next)
            {
                break;
            }

            // These two are for elements in another tree, and not for a part of an element.
            if (selector is CssPseudoElementSelector { PseudoElement: not (CssPseudoElement.Slotted or CssPseudoElement.Part) } pseudoElement)
            {
                result = pseudoElement;
            }
        }

        return result;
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
