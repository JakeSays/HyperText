using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Style.Selectors;

namespace Std.Html.Style.Rules;

// All style rules of a tree, sorted by the most selective part of their last compound. Most rules are never looked at for an
// element then.
internal sealed class RuleIndex
{
    private readonly Dictionary<string, List<StyleRule>> _rulesById;
    private readonly Dictionary<string, List<StyleRule>> _rulesByClass;

    // Elements such as "foreignObject" exist in HTML documents, where a selector ignores the case.
    private readonly Dictionary<string, List<StyleRule>> _rulesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<StyleRule> _otherRules = [];
    private readonly List<StyleRule> _hostRules = [];
    private readonly List<StyleRule> _slottedRules = [];
    private readonly List<StyleRule> _partRules = [];

    // The candidates depend on nothing but the name and the attributes, and many elements have the same.
    private readonly Dictionary<(ElementName Name, AttributeSet Attributes), RuleCandidates> _candidates = [];

    // The rules for elements outside of the tree: the host of a shadow tree, and the elements that its slots display.
    public ImmutableArray<StyleRule> HostRules { get; }

    public ImmutableArray<StyleRule> SlottedRules { get; }

    // The rules for elements in the shadow trees of this one.
    public ImmutableArray<StyleRule> PartRules { get; }

    public SelectorFeatures Features { get; private set; }

    public StyleDefinitions Definitions { get; }

    // In documents with old markup, the case of IDs and classes does not matter.
    public RuleIndex(List<StyleRule> rules, StyleDefinitions definitions, bool isQuirksMode)
    {
        var comparer = isQuirksMode
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;
        _rulesById = new Dictionary<string, List<StyleRule>>(comparer);
        _rulesByClass = new Dictionary<string, List<StyleRule>>(comparer);
        Definitions = definitions;
        foreach (var rule in rules)
        {
            Features |= SelectorFeatureFinder.Find(rule);
            Add(rule);
        }

        HostRules = [.. _hostRules];
        SlottedRules = [.. _slottedRules];
        PartRules = [.. _partRules];
    }

    public RuleCandidates FindCandidates(Element element, SelectorMatcher matcher)
    {
        var key = (element.Name, element.Attributes);
        if (!_candidates.TryGetValue(key, out var candidates))
        {
            candidates = CreateCandidates(element, matcher);
            _candidates.Add(key, candidates);
        }

        return candidates;
    }

    private void Add(StyleRule rule)
    {
        string? id = null;
        string? className = null;
        string? name = null;
        foreach (var selector in rule.Subject.Selectors)
        {
            switch (selector)
            {
                case CssIdSelector idSelector:
                    id = idSelector.Id;
                    break;
                case CssClassSelector classSelector:
                    className = classSelector.ClassName;
                    break;
                case CssTypeSelector { LocalName: { } localName }:
                    name = localName;
                    break;
                case CssPseudoClassSelector { PseudoClass: CssPseudoClass.Host or CssPseudoClass.HostContext }:
                    _hostRules.Add(rule);
                    return;
                case CssPseudoElementSelector { PseudoElement: CssPseudoElement.Slotted }:
                    _slottedRules.Add(rule);
                    return;
                case CssPseudoElementSelector { PseudoElement: CssPseudoElement.Part }:
                    _partRules.Add(rule);
                    return;
            }
        }

        var rules = _otherRules;
        if (id is not null)
        {
            rules = GetList(_rulesById, id);
        }
        else if (className is not null)
        {
            rules = GetList(_rulesByClass, className);
        }
        else if (name is not null)
        {
            rules = GetList(_rulesByName, name);
        }

        rules.Add(rule);
    }

    private static List<StyleRule> GetList(Dictionary<string, List<StyleRule>> rules, string key)
    {
        if (!rules.TryGetValue(key, out var list))
        {
            list = [];
            rules.Add(key, list);
        }

        return list;
    }

    private RuleCandidates CreateCandidates(Element element, SelectorMatcher matcher)
    {
        var elementRules = ImmutableArray.CreateBuilder<StyleRule>();
        var partRules = ImmutableArray.CreateBuilder<StyleRule>();
        if (element.Attributes.Id is { } id)
        {
            AddMatching(_rulesById.GetValueOrDefault(id));
        }

        foreach (var className in element.Attributes.Classes)
        {
            AddMatching(_rulesByClass.GetValueOrDefault(className));
        }

        AddMatching(_rulesByName.GetValueOrDefault(element.Name.LocalName));
        AddMatching(_otherRules);
        return new RuleCandidates(elementRules.DrainToImmutable(), partRules.DrainToImmutable());

        void AddMatching(List<StyleRule>? rules)
        {
            foreach (var rule in rules ?? [])
            {
                if (!matcher.MatchesFixedParts(rule.Subject, element))
                {
                    continue;
                }

                var output = rule.PseudoElement is null
                    ? elementRules
                    : partRules;
                output.Add(rule);
            }
        }
    }
}
