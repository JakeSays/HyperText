using System;
using System.Collections.Immutable;
using HyperText.Css.ObjectModel;
using HyperText.Css.Rules;

namespace HyperText.Css.Changes;

// The kinds of rules, and the rules inside others
internal static class RuleStructure
{
    public static StyleSheetRuleKind GetKind(CssRule rule)
    {
        return rule switch
        {
            CssStyleRule => StyleSheetRuleKind.Style,
            CssNestedDeclarations => StyleSheetRuleKind.NestedDeclarations,
            CssImportRule => StyleSheetRuleKind.Import,
            CssNamespaceRule => StyleSheetRuleKind.Namespace,
            CssMediaRule => StyleSheetRuleKind.Media,
            CssSupportsRule => StyleSheetRuleKind.Supports,
            CssContainerRule => StyleSheetRuleKind.Container,
            CssStartingStyleRule => StyleSheetRuleKind.StartingStyle,
            CssScopeRule => StyleSheetRuleKind.Scope,
            CssLayerRule => StyleSheetRuleKind.Layer,
            CssLayerOrderRule => StyleSheetRuleKind.LayerOrder,
            CssKeyframesRule => StyleSheetRuleKind.Keyframes,
            CssKeyframeRule => StyleSheetRuleKind.Keyframe,
            CssPageRule => StyleSheetRuleKind.Page,
            CssPageMarginRule => StyleSheetRuleKind.PageMargin,
            CssFontFeatureValuesRule => StyleSheetRuleKind.FontFeatureValues,
            CssPropertyRule => StyleSheetRuleKind.Property,
            CssPositionTryRule => StyleSheetRuleKind.PositionTry,
            CssFunctionRule => StyleSheetRuleKind.Function,
            CssFunctionDeclarations => StyleSheetRuleKind.FunctionDeclarations,
            CssDescriptorRule { Kind: CssRuleKind.FontFace } => StyleSheetRuleKind.FontFace,
            CssDescriptorRule { Kind: CssRuleKind.FontPaletteValues } => StyleSheetRuleKind.FontPaletteValues,
            CssDescriptorRule { Kind: CssRuleKind.CounterStyle } => StyleSheetRuleKind.CounterStyle,
            CssDescriptorRule { Kind: CssRuleKind.ViewTransition } => StyleSheetRuleKind.ViewTransition,
            _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "The kind of the rule is not defined."),
        };
    }

    // The kind of rule that decides which declarations are possible, or null if the rule does not
    // have declarations.
    public static CssRuleKind? FindBlockKind(CssRule rule)
    {
        return rule switch
        {
            CssStyleRule => CssRuleKind.Style,
            CssNestedDeclarations { IsInScope: true } => CssRuleKind.Scope,
            CssNestedDeclarations => CssRuleKind.Style,
            CssKeyframeRule => CssRuleKind.Keyframe,
            CssPageRule => CssRuleKind.Page,
            CssPageMarginRule => CssRuleKind.PageMargin,
            CssPropertyRule => CssRuleKind.Property,
            CssPositionTryRule => CssRuleKind.PositionTry,
            CssFunctionDeclarations => CssRuleKind.Function,
            CssDescriptorRule descriptors => descriptors.Kind,
            _ => null,
        };
    }

    public static bool IsContainer(CssRule rule)
    {
        return rule is CssGroupRule or CssKeyframesRule or CssPageRule;
    }

    public static ImmutableArray<CssRule> FindChildren(CssRule rule)
    {
        return rule switch
        {
            CssGroupRule group => group.Rules,
            CssKeyframesRule keyframes => ImmutableArray<CssRule>.CastUp(keyframes.Keyframes),
            CssPageRule page => ImmutableArray<CssRule>.CastUp(page.Margins),
            _ => [],
        };
    }

    // Whether the rule only consists of declarations. Two of them cannot follow each other
    // directly.
    public static bool IsDeclarations(CssRule rule)
    {
        return rule is CssNestedDeclarations or CssFunctionDeclarations;
    }

    // Whether the rule behind the one with this index consists of declarations that belong to those
    // in front of it after a removal.
    public static bool JoinsNext(CssRule container, int index)
    {
        var children = FindChildren(container);
        if (index + 1 >= children.Length || !IsDeclarations(children[index + 1]))
        {
            return false;
        }

        return index > 0
            ? IsDeclarations(children[index - 1])
            : container is CssStyleRule;
    }

    // Whether the rule has an influence on the rules around it. The others are valid at every place
    // after these.
    public static bool DependsOnOrder(CssRule rule)
    {
        return rule is CssImportRule or CssNamespaceRule or CssLayerOrderRule;
    }

    // Whether the new rules are the old ones after a change. The parser ignores rules with errors,
    // so a mistake at one place can make others disappear.
    public static bool Matches(ImmutableArray<ParsedRule> oldRules, ImmutableArray<ParsedRule> newRules, CssRule? container, StructureChange change)
    {
        var part = change.GetPart(container);
        if (newRules.Length != oldRules.Length - part.RemovedCount + part.AddedCount)
        {
            return false;
        }

        for (var i = 0; i < oldRules.Length; i++)
        {
            var isRemoved = i >= part.Index && i < part.Index + part.RemovedCount;
            if (isRemoved)
            {
                continue;
            }

            var newRule = i < part.Index
                ? newRules[i]
                : newRules[i - part.RemovedCount + part.AddedCount];
            if (!Matches(oldRules[i], newRule, change))
            {
                return false;
            }
        }

        return true;
    }

    // The same for a single rule with everything in it
    public static bool Matches(ParsedRule oldRule, ParsedRule newRule, StructureChange change)
    {
        return oldRule.Kind == newRule.Kind && Matches(oldRule.FindChildren(), newRule.FindChildren(), oldRule.Node, change);
    }

    // Finds the rules that a different text has instead of the old ones. If a rule still has the
    // same kind at the same place, it counts as the same rule.
    public static StructureChange FindChange(ImmutableArray<ParsedRule> oldRules, ImmutableArray<ParsedRule> newRules)
    {
        var maximumCount = int.Min(oldRules.Length, newRules.Length);
        var start = 0;
        while (start < maximumCount && HasSameText(oldRules[start], newRules[start]))
        {
            start++;
        }

        var endCount = 0;
        while (endCount < maximumCount - start && HasSameText(oldRules[^(endCount + 1)], newRules[^(endCount + 1)]))
        {
            endCount++;
        }

        var removedCount = oldRules.Length - start - endCount;
        var addedCount = newRules.Length - start - endCount;
        var isSimilar = removedCount == addedCount;
        for (var i = start; isSimilar && i < start + removedCount; i++)
        {
            isSimilar = oldRules[i].Kind == newRules[i].Kind;
        }

        return isSimilar
            ? default
            : new StructureChange(null, start, removedCount, addedCount);
    }

    private static bool HasSameText(ParsedRule oldRule, ParsedRule newRule)
    {
        return oldRule.Kind == newRule.Kind && oldRule.Text.SequenceEqual(newRule.Text);
    }
}
