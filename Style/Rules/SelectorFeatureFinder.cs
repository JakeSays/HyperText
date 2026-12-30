using HyperText.Css.Selectors;

namespace HyperText.Style.Rules;

// Finds out what a selector depends on besides the element and its ancestors.
internal static class SelectorFeatureFinder
{
    public static SelectorFeatures Find(StyleRule rule)
    {
        var features = Find(rule.Selector);
        for (var context = rule.Context; context is not null; context = context.Outer)
        {
            features |= Find(context.Parents);
        }

        for (var scope = rule.Scope; scope is not null; scope = scope.Outer)
        {
            features |= Find(scope.Start) | Find(scope.End);
        }

        return features;
    }

    public static SelectorFeatures Find(CssSelectorList? selectors)
    {
        var features = SelectorFeatures.None;
        if (selectors is not null)
        {
            foreach (var selector in selectors.Selectors)
            {
                features |= Find(selector);
            }
        }

        return features;
    }

    private static SelectorFeatures Find(CssSelector selector)
    {
        var features = SelectorFeatures.None;
        foreach (var compound in selector.Compounds)
        {
            if (compound.Combinator is CssCombinator.NextSibling or CssCombinator.SubsequentSibling)
            {
                features |= SelectorFeatures.Siblings;
            }

            foreach (var part in compound.Selectors)
            {
                features |= Find(part);
            }
        }

        return features;
    }

    private static SelectorFeatures Find(CssSimpleSelector selector)
    {
        return selector switch
        {
            CssPseudoClassSelector pseudoClass => Find(pseudoClass.PseudoClass) | Find(pseudoClass.Selectors),
            CssPseudoElementSelector pseudoElement => Find(pseudoElement.Selectors),
            _ => SelectorFeatures.None,
        };
    }

    private static SelectorFeatures Find(CssPseudoClass pseudoClass)
    {
        switch (pseudoClass)
        {
            case CssPseudoClass.FirstChild:
            case CssPseudoClass.LastChild:
            case CssPseudoClass.OnlyChild:
            case CssPseudoClass.FirstOfType:
            case CssPseudoClass.LastOfType:
            case CssPseudoClass.OnlyOfType:
            case CssPseudoClass.NthChild:
            case CssPseudoClass.NthLastChild:
            case CssPseudoClass.NthOfType:
            case CssPseudoClass.NthLastOfType:
                return SelectorFeatures.Siblings;
            case CssPseudoClass.Empty:
                return SelectorFeatures.Content;
            case CssPseudoClass.Has:
                return SelectorFeatures.Relatives;
            case CssPseudoClass.Hover:
                return SelectorFeatures.Hover;
            case CssPseudoClass.Active:
                return SelectorFeatures.Active;
            case CssPseudoClass.Focus:
            case CssPseudoClass.FocusVisible:
            case CssPseudoClass.FocusWithin:
                return SelectorFeatures.Focus;
            case CssPseudoClass.TargetCurrent:
            case CssPseudoClass.TargetBefore:
            case CssPseudoClass.TargetAfter:
                return SelectorFeatures.ScrollMarks;
            default:
                // Everything else is a state of the element itself, or of its ancestors.
                return SelectorFeatures.None;
        }
    }
}
