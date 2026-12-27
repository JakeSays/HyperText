using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Css.Conditions;
using Std.Html.Css.Properties;
using Std.Html.Css.Rules;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Style.Cascade;
using Std.Html.Style.Environment;
using Std.Html.Style.Selectors;

namespace Std.Html.Style.Rules;

// Collects the rules of all style sheets of a tree that apply on the current device. Groups such as "@media" disappear here.
internal sealed class RuleCollector
{
    // Stands for the declarations directly inside of "@scope". The weight of this selector is zero.
    private static readonly CssSelectorList ScopeSelector = CssSelectorParser.Parse(":where(:scope)", CssParserContext.Default, new CssNamespaces())!;

    // Style sheets can import each other in a circle.
    private const int MaximumImportDepth = 32;

    private readonly Document _document;
    private readonly MediaEvaluator _mediaEvaluator;
    private readonly StyleSheetStore _store;
    private readonly List<StyleRule> _rules = [];
    private readonly List<LayeredRule<CssPropertyRule>> _properties = [];
    private readonly List<LayeredRule<CssDescriptorRule>> _counterStyles = [];
    private readonly List<LayeredRule<CssKeyframesRule>> _animations = [];
    private readonly List<CssDescriptorRule> _fonts = [];
    private readonly List<CssPageRule> _pages = [];

    // The outermost layer, which contains all others. All rules outside of layers count as the last one of it.
    private readonly CascadeLayer _rootLayer = new();
    private int _position;
    private int _importDepth;

    // The origin and the owner of the current style sheet
    private StyleOrigin _origin;
    private Element? _ownerParent;

    // All conditions with their results. If none of the results changes, the rules stay valid for another device.
    public List<MediaResult> MediaResults { get; } = [];

    public RuleCollector(Document document, MediaEvaluator mediaEvaluator, StyleSheetStore store)
    {
        _document = document;
        _mediaEvaluator = mediaEvaluator;
        _store = store;
    }

    // The tree is null for a style sheet that applies to every document. The owner is the "<style>" or "<link>" element.
    public void Add(CssStyleSheet sheet, StyleOrigin origin, ContainerNode? tree, Element? owner)
    {
        _origin = origin;
        _ownerParent = owner?.Parent switch
        {
            Element parent => parent,
            ShadowRoot root => root.Host,
            _ => null,
        };
        AddAll(sheet.Rules, new SelectorContext(tree), null, null);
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
        var definitions = new StyleDefinitions(Sort(_properties), Sort(_counterStyles), Sort(_animations), _fonts, _pages);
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

    private void AddAll(ImmutableArray<CssRule> rules, SelectorContext context, CascadeLayer? layer, StyleScope? scope)
    {
        foreach (var rule in rules)
        {
            Add(rule, context, layer, scope);
        }
    }

    private void Add(CssRule rule, SelectorContext context, CascadeLayer? layer, StyleScope? scope)
    {
        switch (rule)
        {
            case CssStyleRule style:
                AddStyleRule(style.Selectors, style.Declarations, context, layer, scope);
                if (!style.Rules.IsEmpty)
                {
                    AddAll(style.Rules, context.Nest(style.Selectors), layer, scope);
                }

                break;
            case CssNestedDeclarations nested:
                AddNestedDeclarations(nested, context, layer, scope);
                break;
            case CssMediaRule media when Matches(media.Queries):
                AddAll(media.Rules, context, layer, scope);
                break;
            case CssSupportsRule { IsSupported: true } supports:
                AddAll(supports.Rules, context, layer, scope);
                break;
            case CssLayerRule inner:
                AddAll(inner.Rules, context, (layer ?? _rootLayer).AddChild(inner.Name), scope);
                break;
            case CssLayerOrderRule order:
                foreach (var name in order.Names)
                {
                    (layer ?? _rootLayer).AddChild(name);
                }

                break;
            case CssScopeRule inner:
                AddAll(inner.Rules, context.RemoveParents(), layer, new StyleScope(scope, inner.Start, inner.End, context, _ownerParent));
                break;
            case CssImportRule import:
                AddImport(import, context, layer, scope);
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
                _fonts.Add(font);
                break;
            case CssPageRule page:
                _pages.Add(page);
                break;
            default:
                // The condition is false, or the engine does not support the rule yet.
                break;
        }
    }

    private void AddStyleRule(
        CssSelectorList selectors,
        ImmutableArray<CssDeclaration> declarations,
        SelectorContext context,
        CascadeLayer? layer,
        StyleScope? scope)
    {
        _position++;
        if (declarations.IsEmpty)
        {
            return;
        }

        var block = new StyleBlock(declarations);
        foreach (var selector in selectors.Selectors)
        {
            var specificity = selector.GetSpecificity(context.ParentSpecificity);
            _rules.Add(new StyleRule(selector, context, block, _origin, specificity, layer, scope, _position));
        }
    }

    // Declarations after a nested rule have the selectors of the rule around them.
    private void AddNestedDeclarations(CssNestedDeclarations nested, SelectorContext context, CascadeLayer? layer, StyleScope? scope)
    {
        if (!nested.IsInScope && context is { Parents: { } parents, Outer: { } outer })
        {
            AddStyleRule(parents, nested.Declarations, outer, layer, scope);
        }
        else
        {
            AddStyleRule(ScopeSelector, nested.Declarations, context, layer, scope);
        }
    }

    private void AddImport(CssImportRule import, SelectorContext context, CascadeLayer? layer, StyleScope? scope)
    {
        if (!import.IsSupported || _importDepth >= MaximumImportDepth || !Matches(import.Media))
        {
            return;
        }

        // The layer exists even if the style sheet is missing.
        var inner = import.Layer is null
            ? layer
            : (layer ?? _rootLayer).AddChild(import.Layer);
        if (StyleAddresses.Resolve(_document, import.Address) is not { } address || _store.Find(address) is not { } sheet)
        {
            return;
        }

        _importDepth++;
        AddAll(sheet.Rules, context, inner, scope);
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
