using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style.Attributes;
using HyperText.Style.Containers;
using HyperText.Style.Images;
using HyperText.Style.Rules;
using HyperText.Style.Selectors;

namespace HyperText.Style.Cascade;

// Finds all declarations that apply to an element: those of matching rules, of its old attributes
// and of its "style" attribute. The blocks are in the order of the cascade.
internal sealed class BlockCollector
{
    private static readonly StyleBlock LeftToRightBlock = CreateBlock(CssPropertyId.Direction, CssValueKeyword.Ltr);
    private static readonly StyleBlock RightToLeftBlock = CreateBlock(CssPropertyId.Direction, CssValueKeyword.Rtl);
    private const string MarkerName = "marker";

    // The default style of the marker of a list item. All digits have the same width, so that
    // numbers form a column.
    private static readonly StyleBlock MarkerBlock = new(
    [
        new CssDeclaration(CssPropertyId.UnicodeBidi, CssKeywordValue.Create(CssValueKeyword.Isolate), false),
        new CssDeclaration(CssPropertyId.FontVariantNumeric, CssKeywordValue.Create(CssValueKeyword.TabularNums), false),
        new CssDeclaration(CssPropertyId.TextTransform, CssKeywordValue.Create(CssValueKeyword.None), false),
        new CssDeclaration(CssPropertyId.TextIndent, CssNumericValue.Create(0, CssUnit.Pixel), true),
        new CssDeclaration(CssPropertyId.TextAlign, CssKeywordValue.Create(CssValueKeyword.Start), true),
        new CssDeclaration(CssPropertyId.TextAlignLast, CssKeywordValue.Create(CssValueKeyword.Auto), true),
    ]);
    private static readonly Comparison<MatchedBlock> Order = (left, right) => left.Compare(right, false);

    private readonly StyleRules _rules;
    private readonly SelectorMatcher _matcher;
    private readonly ContainerStates _containers;
    private readonly PictureSizes _pictures;
    private readonly CssParserContext _parserContext;

    // Many elements have the same attributes, and then share the blocks.
    private readonly Dictionary<string, StyleBlock?> _inlineBlocks = new(StringComparer.Ordinal);
    private readonly Dictionary<(ElementName Name, AttributeSet Attributes), StyleBlock?> _attributeBlocks = [];
    private readonly Dictionary<AttributeSet, StyleBlock?> _cellBlocks = [];

    // The colors that the attributes "link" and "alink" of the body define for all links
    private StyleBlock? _linkBlock;
    private StyleBlock? _activeLinkBlock;

    // The rules for scroll buttons, scroll marks and their group, with the number of hosts around
    // the tree of each. Whether they match depends on the style of the element.
    private readonly List<(StyleRule Rule, int Depth)> _controlRules = [];

    // The rules of the default style sheet for a field that the theme draws
    private readonly List<StyleRule> _themeRules = [];

    // The number of hosts around the last element
    private int _depth;
    private bool _includesStartingStyles;

    public List<MatchedBlock> ElementBlocks { get; } = [];

    public List<PartBlocks> Parts { get; } = [];

    // Whether a rule is for the scroll marks of the columns in the last element.
    public bool HasColumnMarks => _controlRules.Exists(static item => item.Rule.PseudoElementOwner is CssPseudoElement.Column);

    // Whether one of the rules for the last element is in "@starting-style".
    public bool HasStartingStyles { get; private set; }

    public BlockCollector(StyleRules rules, SelectorMatcher matcher, ContainerStates containers, PictureSizes pictures, CssParserContext parserContext)
    {
        _pictures = pictures;
        _containers = containers;
        _rules = rules;
        _matcher = matcher;
        _parserContext = parserContext;
    }

    // Reads the colors of links again. The body is null if the document does not have one.
    public void ReadLinkColors(HtmlElement? body)
    {
        _linkBlock = CreateLinkBlock(body?.GetAttribute(HtmlAttribute.Link));
        _activeLinkBlock = CreateLinkBlock(body?.GetAttribute(HtmlAttribute.Alink));
    }

    // The results stay valid until the next call. The rules in "@starting-style" only count on
    // request.
    public void Collect(Element element, bool includesStartingStyles = false)
    {
        _includesStartingStyles = includesStartingStyles;
        HasStartingStyles = false;
        ElementBlocks.Clear();
        Parts.Clear();
        _controlRules.Clear();
        _themeRules.Clear();
        var tree = element.GetRoot() as ContainerNode;
        var depth = CountHosts(tree);
        _depth = depth;
        AddMatching(_rules.BuiltIn, element, depth);
        AddMatching(_rules.User, element, depth);
        AddAttributes(element, depth);
        if (tree is not null)
        {
            AddMatching(_rules.GetIndex(tree), element, depth);
        }

        if (element.ShadowRoot is { } shadowRoot)
        {
            AddRules(_rules.GetIndex(shadowRoot).HostRules, element, depth + 1);
        }

        AddSlotRules(element, depth);
        if (tree is ShadowRoot root && element.HasAttribute(HtmlAttribute.Part))
        {
            AddPartRules(element, root, depth);
        }

        AddInlineStyle(element, depth);
        ElementBlocks.Sort(Order);
        foreach (var part in Parts)
        {
            part.Blocks.Sort(Order);
        }
    }

    // Adds the rules that only count if the theme draws the last element, which its style decides.
    public void AddThemeRules(Element element)
    {
        if (_themeRules.Count == 0)
        {
            return;
        }

        foreach (var rule in _themeRules)
        {
            if (_matcher.FindScopeDistance(rule, element) is { } distance)
            {
                Add(rule, element, _depth, distance);
            }
        }

        foreach (var part in Parts)
        {
            part.Blocks.Sort(Order);
        }
    }

    // Adds the scroll buttons, the scroll marks and their group to the parts of the last element.
    // The direction is that of its style. The number of columns comes from the last layout.
    public void AddControls(Element element, ElementStates states, CssWritingDirection direction)
    {
        if (_controlRules.Count == 0)
        {
            return;
        }

        foreach (var button in ScrollControl.Buttons)
        {
            AddControl(ScrollControl.CreateTarget(element, button), states, direction);
        }

        AddControl(ScrollControl.CreateTarget(element, CssPseudoElement.ScrollMarkerGroup), states, direction);
        AddControl(ScrollControl.CreateTarget(element, CssPseudoElement.ScrollMarker), states, direction);
        var columnCount = states.FindColumnCount(element);
        for (var i = 0; i < columnCount; i++)
        {
            AddControl(ScrollControl.CreateTarget(element, CssPseudoElement.ScrollMarker, i), states, direction);
        }
    }

    private static StyleBlock CreateBlock(CssPropertyId property, CssValueKeyword keyword)
    {
        return new StyleBlock([new CssDeclaration(property, CssKeywordValue.Create(keyword), false)]);
    }

    private static StyleBlock? CreateLinkBlock(string? color)
    {
        if (color is null)
        {
            return null;
        }

        var output = new DeclarationBuilder();
        output.AddColor(CssPropertyId.Color, color);
        return output.ToBlock();
    }

    private static int CountHosts(ContainerNode? tree)
    {
        var count = 0;
        while (tree is ShadowRoot { Host: { } host })
        {
            count++;
            tree = host.GetRoot() as ContainerNode;
        }

        return count;
    }

    private void AddMatching(RuleIndex index, Element element, int depth)
    {
        var candidates = index.FindCandidates(element, _matcher);
        foreach (var rule in candidates.ElementRules)
        {
            if (rule.IsSimple)
            {
                Add(rule, element, depth, MatchedBlock.NoScope);
            }
            else if (_matcher.FindScopeDistance(rule, element) is { } distance)
            {
                Add(rule, element, depth, distance);
            }
        }

        AddRules(candidates.PartRules, element, depth);
    }

    private void AddRules(ImmutableArray<StyleRule> rules, Element element, int depth)
    {
        foreach (var rule in rules)
        {
            if (rule.PseudoElement is not null && ScrollControl.IsControl(rule.PseudoElement.PseudoElement))
            {
                _controlRules.Add((rule, depth));
            }
            else if (rule.IsForTheme)
            {
                _themeRules.Add(rule);
            }
            else if (_matcher.FindScopeDistance(rule, element) is { } distance)
            {
                Add(rule, element, depth, distance);
            }
        }
    }

    // Collects the blocks for a scroll button, a mark or a group. The part only exists if the
    // document contains a rule for it.
    private void AddControl(StyleTarget target, ElementStates states, CssWritingDirection direction)
    {
        var element = target.Element;
        var part = new PartBlocks(target.Owner, target.PseudoElement!.Value, target.Name);
        _matcher.ChangeControl(new ScrollControl(target.PseudoElement.Value, target.Owner, states.FindPart(target), direction));
        foreach (var (rule, depth) in _controlRules)
        {
            AddControlRule(part, rule, element, depth);
        }

        if (part.Blocks.Count > 0)
        {
            foreach (var rule in _rules.ScrollControls.FindCandidates(element, _matcher).PartRules)
            {
                AddControlRule(part, rule, element, _depth);
            }

            part.Blocks.Sort(Order);
            Parts.Add(part);
        }

        _matcher.ChangeControl(null);
    }

    private void AddControlRule(PartBlocks part, StyleRule rule, Element element, int depth)
    {
        if (rule.PseudoElementOwner == part.Owner
            && _matcher.FindScopeDistance(rule, element) is { } distance
            && CreateBlock(rule, element, depth, distance) is { } block)
        {
            part.Blocks.Add(block);
        }
    }

    // An element can be in the slot of a slot, and then every tree on the way has its say.
    private void AddSlotRules(Element element, int depth)
    {
        for (var slot = element.AssignedSlot; slot is not null; slot = slot.AssignedSlot)
        {
            depth++;
            if (slot.GetRoot() is ShadowRoot root)
            {
                AddRules(_rules.GetIndex(root).SlottedRules, element, depth);
            }
        }
    }

    private void AddPartRules(Element element, ShadowRoot root, int depth)
    {
        var tree = root.Host?.GetRoot() as ContainerNode;
        while (tree is not null)
        {
            depth--;
            AddRules(_rules.GetIndex(tree).PartRules, element, depth);
            tree = (tree as ShadowRoot)?.Host?.GetRoot() as ContainerNode;
        }
    }

    // The selector matches, but the conditions of "@container" can still exclude the rule.
    private void Add(StyleRule rule, Element element, int depth, int distance)
    {
        if (CreateBlock(rule, element, depth, distance) is not { } block)
        {
            return;
        }

        if (rule.PseudoElement is null)
        {
            ElementBlocks.Add(block);
        }
        else
        {
            GetPart(rule.PseudoElementOwner, rule.PseudoElement.PseudoElement, rule.PseudoElement.Name).Blocks.Add(block);
        }
    }

    // The result is null if the rule does not count at the moment.
    private MatchedBlock? CreateBlock(StyleRule rule, Element element, int depth, int distance)
    {
        if (rule.IsStartingStyle)
        {
            HasStartingStyles = true;
            if (!_includesStartingStyles)
            {
                return null;
            }
        }

        if (rule.Containers is not null && !_containers.Matches(rule.Containers, element, rule.PseudoElement is not null))
        {
            return null;
        }

        var layer = rule.Layer?.Order ?? MatchedBlock.NoLayer;
        return new MatchedBlock(rule.Block, rule.Origin, depth, layer, rule.Specificity, distance, rule.Position, rule.Context.Tree);
    }

    // Every list item has a marker, even if the document does not define a style for it. The owner
    // is a part such as "::before", or null for the element itself.
    public static PartBlocks CreateMarker(CssPseudoElement? owner)
    {
        // A rule in the default style sheet would create a marker for all elements.
        var part = new PartBlocks(owner, CssPseudoElement.Marker, MarkerName);
        part.Blocks.Add(new MatchedBlock(MarkerBlock, StyleOrigin.BuiltIn, 0, MatchedBlock.NoLayer, CssSpecificity.Zero, MatchedBlock.NoScope, 0));
        return part;
    }

    // The group of the scroll marks if the document does not contain a rule for it
    public static PartBlocks CreateMarkGroup()
    {
        return new PartBlocks(null, CssPseudoElement.ScrollMarkerGroup, ScrollControl.FindName(CssPseudoElement.ScrollMarkerGroup));
    }

    private PartBlocks GetPart(CssPseudoElement? owner, CssPseudoElement pseudoElement, string name)
    {
        // Old documents use other names for these two parts.
        switch (name)
        {
            case "-webkit-input-placeholder":
                return GetPart(owner, CssPseudoElement.Placeholder, "placeholder");
            case FieldPartNames.OldFileButton:
                return GetPart(owner, CssPseudoElement.FileSelectorButton, FieldPartNames.FileButton);
            default:
                break;
        }

        foreach (var part in Parts)
        {
            if (part.Owner == owner && part.PseudoElement == pseudoElement && part.Name == name)
            {
                return part;
            }
        }

        var newPart = pseudoElement is CssPseudoElement.Marker
            ? CreateMarker(owner)
            : new PartBlocks(owner, pseudoElement, name);
        Parts.Add(newPart);
        return newPart;
    }

    private void AddAttributes(Element element, int depth)
    {
        var position = 0;
        if (element is HtmlElement && SelectorMatcher.IsLink(element))
        {
            AddBlock(_linkBlock);
            if (_activeLinkBlock is not null && _matcher.IsActive(element))
            {
                AddBlock(_activeLinkBlock);
            }
        }

        AddBlock(GetAttributeBlock(element));
        if (element is ImageElement image)
        {
            AddBlock(_pictures.FindBlock(image));
        }

        switch (element.Tag)
        {
            case HtmlTag.Td:
            case HtmlTag.Th:
                AddBlock(GetCellBlock(element));
                break;
            case HtmlTag.Thead:
            case HtmlTag.Tbody:
            case HtmlTag.Tfoot:
            case HtmlTag.Colgroup:
                if (FindTable(element) is { } table)
                {
                    AddBlock(LegacyAttributes.CreateGroupBlock(table, element.Tag is HtmlTag.Colgroup));
                }

                break;
        }

        if (element is HtmlElement htmlElement && HasAutomaticDirection(htmlElement))
        {
            var directionBlock = DirectionRules.IsRightToLeft(element)
                ? RightToLeftBlock
                : LeftToRightBlock;
            AddBlock(directionBlock);
        }

        void AddBlock(StyleBlock? block)
        {
            if (block is not null)
            {
                position++;
                ElementBlocks.Add(new MatchedBlock(block, StyleOrigin.LegacyAttribute, depth, MatchedBlock.NoLayer, CssSpecificity.Zero, 0, position));
            }
        }
    }

    private StyleBlock? GetAttributeBlock(Element element)
    {
        if (element.Attributes == AttributeSet.Empty)
        {
            return null;
        }

        var key = (element.Name, element.Attributes);
        if (!_attributeBlocks.TryGetValue(key, out var block))
        {
            block = LegacyAttributes.CreateBlock(element);
            _attributeBlocks.Add(key, block);
        }

        return block;
    }

    private StyleBlock? GetCellBlock(Element element)
    {
        if (FindTable(element) is not { } table)
        {
            return null;
        }

        if (!_cellBlocks.TryGetValue(table.Attributes, out var block))
        {
            block = LegacyAttributes.CreateCellBlock(table);
            _cellBlocks.Add(table.Attributes, block);
        }

        return block;
    }

    private static TableElement? FindTable(Element element)
    {
        var ancestor = element.GetComposedParent();
        while (ancestor is not null and not TableElement)
        {
            ancestor = ancestor.GetComposedParent();
        }

        return ancestor as TableElement;
    }

    // Whether the direction comes from the text of the element.
    private static bool HasAutomaticDirection(HtmlElement element)
    {
        return element.TextDirection is "auto" || (element.Tag is HtmlTag.Bdi && element.TextDirection is "");
    }

    private void AddInlineStyle(Element element, int depth)
    {
        if (element.GetAttribute(HtmlAttribute.Style) is not { Length: > 0 } text)
        {
            return;
        }

        if (!_inlineBlocks.TryGetValue(text, out var block))
        {
            var declarations = new CssRuleParser(text, _parserContext).ReadInlineStyle();
            block = declarations.IsEmpty
                ? null
                : new StyleBlock(declarations);
            _inlineBlocks.Add(text, block);
        }

        if (block is not null)
        {
            var tree = element.GetRoot() as ContainerNode;
            ElementBlocks.Add(new MatchedBlock(block, StyleOrigin.Author, depth, MatchedBlock.InlineLayer, CssSpecificity.Zero, 0, 0, tree));
        }
    }
}
