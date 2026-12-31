using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Style.Cascade;
using HyperText.Style.Containers;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;

namespace HyperText.Style.Rules;

// Collects the rules of all style sheets of a tree that apply on the current device. Groups such as
// "@media" disappear here.
internal sealed class RuleCollector
{
    // Stands for the declarations directly inside of "@scope". The weight of this selector is zero.
    private static readonly CssSelectorList ScopeSelector = CssSelectorParser.Parse(":where(:scope)", CssParserContext.Default, new CssNamespaces())!;

    // Style sheets can import each other in a circle.
    private readonly int _maximumImportDepth;

    private readonly Document _document;
    private readonly MediaEvaluator _mediaEvaluator;
    private readonly StyleSheetStore _store;
    private readonly List<StyleRule> _rules = [];
    private readonly List<LayeredRule<CssPropertyRule>> _properties = [];
    private readonly List<LayeredRule<CssDescriptorRule>> _counterStyles = [];
    private readonly List<LayeredRule<CssKeyframesRule>> _animations = [];
    private readonly List<LayeredRule<CssFunctionRule>> _functions = [];
    private readonly List<LayeredRule<CssPositionTryRule>> _positions = [];
    private readonly List<LayeredRule<CssDescriptorRule>> _fonts = [];
    private readonly List<LayeredRule<CssDescriptorRule>> _fontPalettes = [];
    private readonly List<LayeredRule<CssFontFeatureValuesRule>> _fontFeatures = [];
    private readonly List<LayeredRule<CssPageRule>> _pages = [];

    // The outermost layer, which contains all others. All rules outside of layers count as the last
    // one of it.
    private readonly CascadeLayer _rootLayer = new();
    private int _position;
    private int _importDepth;

    // The origin and the owner of the current style sheet
    private StyleOrigin _origin;
    private Element? _ownerParent;

    // All conditions with their results. If none of the results changes, the rules stay valid for
    // another device.
    public List<MediaResult> MediaResults { get; } = [];

    public RuleCollector(Document document, MediaEvaluator mediaEvaluator, StyleSheetStore store, int maximumImportDepth)
    {
        _maximumImportDepth = maximumImportDepth;
        _document = document;
        _mediaEvaluator = mediaEvaluator;
        _store = store;
    }

    // The tree is null for a style sheet that applies to every document. The owner is the "<style>"
    // or "<link>" element.
    public void Add(CssStyleSheet sheet, StyleOrigin origin, ContainerNode? tree, Element? owner)
    {
        _origin = origin;
        _ownerParent = owner?.Parent switch
        {
            Element parent => parent,
            ShadowRoot root => root.Host,
            _ => null,
        };
        AddAll(sheet.Rules, new RulePlace(new SelectorContext(tree)));
    }

    // Whether a style sheet with this "media" attribute applies.
    public bool Matches(CssMediaQueryList queries)
    {
        var isMatch = _mediaEvaluator.Matches(queries);
        if (!queries.Queries.IsEmpty)
        {
            MediaResults.Add(new MediaResult(queries, isMatch));
        }

        return isMatch;
    }

    public RuleIndex CreateIndex(bool isQuirksMode)
    {
        _rootLayer.AssignOrder(0);
        var pages = _pages.ConvertAll(static page => new PageRule(page.Rule, page.Layer?.Order ?? MatchedBlock.NoLayer));
        var definitions = new StyleDefinitions(
            Sort(_properties),
            Sort(_counterStyles),
            Sort(_animations),
            Sort(_functions),
            Sort(_positions),
            Sort(_fonts),
            Sort(_fontPalettes),
            Sort(_fontFeatures),
            pages);
        return new RuleIndex(_rules, definitions, isQuirksMode);
    }

    private static List<TRule> Sort<TRule>(List<LayeredRule<TRule>> rules)
        where TRule : CssRule
    {
        // The sorting must not change the order of rules in the same layer.
        var layers = new SortedDictionary<int, List<TRule>>();
        foreach (var rule in rules)
        {
            var order = rule.Layer?.Order ?? MatchedBlock.NoLayer;
            if (!layers.TryGetValue(order, out var list))
            {
                list = [];
                layers.Add(order, list);
            }

            list.Add(rule.Rule);
        }

        var output = new List<TRule>();
        foreach (var list in layers.Values)
        {
            output.AddRange(list);
        }

        return output;
    }

    private void AddAll(ImmutableArray<CssRule> rules, RulePlace place)
    {
        foreach (var rule in rules)
        {
            Add(rule, place);
        }
    }

    private void Add(CssRule rule, RulePlace place)
    {
        var context = place.Context;
        var layer = place.Layer;
        switch (rule)
        {
            case CssStyleRule style:
                AddStyleRule(style.Selectors, style.Declarations, place);
                if (!style.Rules.IsEmpty)
                {
                    AddAll(style.Rules, place.WithContext(context.Nest(style.Selectors)));
                }

                break;
            case CssNestedDeclarations nested:
                AddNestedDeclarations(nested, place);
                break;
            case CssMediaRule media when Matches(media.Queries):
                AddAll(media.Rules, place);
                break;
            case CssSupportsRule { IsSupported: true } supports:
                AddAll(supports.Rules, place);
                break;
            case CssContainerRule container:
                // The conditions only matter to rules with selectors. Everything else, such as
                // "@keyframes", exists in any case.
                AddAll(container.Rules, place.WithContainers(new ContainerGroup(container.Queries, place.Containers, context.Tree)));
                break;
            case CssStartingStyleRule starting:
                AddAll(starting.Rules, place.WithStartingStyle());
                break;
            case CssLayerRule inner:
                AddAll(inner.Rules, place.WithLayer((layer ?? _rootLayer).AddChild(inner.Name)));
                break;
            case CssLayerOrderRule order:
                foreach (var name in order.Names)
                {
                    (layer ?? _rootLayer).AddChild(name);
                }

                break;
            case CssScopeRule inner:
                AddAll(inner.Rules, place.WithScope(context.RemoveParents(), new StyleScope(place.Scope, inner.Start, inner.End, context, _ownerParent)));
                break;
            case CssImportRule import:
                AddImport(import, place);
                break;
            case CssFunctionRule function:
                _functions.Add(new LayeredRule<CssFunctionRule>(function, layer));
                break;
            case CssPositionTryRule position:
                _positions.Add(new LayeredRule<CssPositionTryRule>(position, layer));
                break;
            case CssPropertyRule property:
                _properties.Add(new LayeredRule<CssPropertyRule>(property, layer));
                break;
            case CssKeyframesRule keyframes:
                _animations.Add(new LayeredRule<CssKeyframesRule>(keyframes, layer));
                break;
            case CssDescriptorRule { Kind: CssRuleKind.CounterStyle } counterStyle:
                _counterStyles.Add(new LayeredRule<CssDescriptorRule>(counterStyle, layer));
                break;
            case CssDescriptorRule { Kind: CssRuleKind.FontFace } font:
                _fonts.Add(new LayeredRule<CssDescriptorRule>(font, layer));
                break;
            case CssDescriptorRule { Kind: CssRuleKind.FontPaletteValues } palette:
                _fontPalettes.Add(new LayeredRule<CssDescriptorRule>(palette, layer));
                break;
            case CssFontFeatureValuesRule features:
                _fontFeatures.Add(new LayeredRule<CssFontFeatureValuesRule>(features, layer));
                break;
            case CssPageRule page:
                _pages.Add(new LayeredRule<CssPageRule>(page, layer));
                break;
            default:
                // The condition is false, or the engine does not support the rule yet.
                break;
        }
    }

    private void AddStyleRule(CssSelectorList selectors, ImmutableArray<CssDeclaration> declarations, RulePlace place)
    {
        _position++;
        if (declarations.IsEmpty)
        {
            return;
        }

        var block = new StyleBlock(declarations);
        foreach (var selector in selectors.Selectors)
        {
            var specificity = selector.GetSpecificity(place.Context.ParentSpecificity);
            _rules.Add(new StyleRule(selector, block, _origin, specificity, place, _position));
        }
    }

    // Declarations after a nested rule have the selectors of the rule around them.
    private void AddNestedDeclarations(CssNestedDeclarations nested, RulePlace place)
    {
        if (!nested.IsInScope && place.Context is { Parents: { } parents, Outer: { } outer })
        {
            AddStyleRule(parents, nested.Declarations, place.WithContext(outer));
        }
        else
        {
            AddStyleRule(ScopeSelector, nested.Declarations, place);
        }
    }

    private void AddImport(CssImportRule import, RulePlace place)
    {
        if (!import.IsSupported || _importDepth >= _maximumImportDepth || !Matches(import.Media))
        {
            return;
        }

        // The layer exists even if the style sheet is missing.
        var inner = import.Layer is null
            ? place.Layer
            : (place.Layer ?? _rootLayer).AddChild(import.Layer);
        if (StyleUris.Resolve(_document, import.Url) is not { } uri || _store.Find(import.Url.Uri, uri) is not { } sheet)
        {
            return;
        }

        _importDepth++;
        AddAll(sheet.Rules, place.WithLayer(inner));
        _importDepth--;
    }

    private readonly struct LayeredRule<TRule>
        where TRule : CssRule
    {
        public TRule Rule { get; }

        public CascadeLayer? Layer { get; }

        public LayeredRule(TRule rule, CascadeLayer? layer)
        {
            Rule = rule;
            Layer = layer;
        }
    }
}
