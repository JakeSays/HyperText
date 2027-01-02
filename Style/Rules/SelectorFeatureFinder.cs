using HyperText.Css.Selectors;

namespace HyperText.Style.Rules;

// Finds out what a selector depends on besides the element, its ancestors and their siblings. The
// matcher records the dependencies on siblings for each element.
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
                // Everything else is a state of the element itself, of its ancestors or of their
                // siblings.
                return SelectorFeatures.None;
        }
    }
}
