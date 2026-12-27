using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Rules;
using Std.Html.Css.Selectors;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Style.Attributes;
using Std.Html.Style.Rules;
using Std.Html.Style.Selectors;

namespace Std.Html.Style.Cascade;

// Finds all declarations that apply to an element: those of matching rules, of its old attributes and of its "style"
// attribute. The blocks are in the order of the cascade.
internal sealed class BlockCollector
{
    private static readonly StyleBlock LeftToRightBlock = CreateBlock(CssPropertyId.Direction, CssValueKeyword.Ltr);
    private static readonly StyleBlock RightToLeftBlock = CreateBlock(CssPropertyId.Direction, CssValueKeyword.Rtl);
    private const string MarkerName = "marker";

    // The default style of the marker of a list item. All digits have the same width, so that numbers form a column.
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
    private readonly CssParserContext _parserContext;

    // Many elements have the same attributes, and then share the blocks.
    private readonly Dictionary<string, StyleBlock?> _inlineBlocks = new(StringComparer.Ordinal);
    private readonly Dictionary<(ElementName Name, AttributeSet Attributes), StyleBlock?> _attributeBlocks = [];
    private readonly Dictionary<AttributeSet, StyleBlock?> _cellBlocks = [];

    // The colors that the attributes "link" and "alink" of the body define for all links
    private StyleBlock? _linkBlock;
    private StyleBlock? _activeLinkBlock;

    public List<MatchedBlock> ElementBlocks { get; } = [];

    public List<PartBlocks> Parts { get; } = [];

    public BlockCollector(StyleRules rules, SelectorMatcher matcher, CssParserContext parserContext)
    {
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

    // The results stay valid until the next call.
    public void Collect(Element element)
    {
        ElementBlocks.Clear();
        Parts.Clear();
        var tree = element.GetRoot() as ContainerNode;
        var depth = CountHosts(tree);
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
                Add(rule, depth, MatchedBlock.NoScope);
            }
            else if (_matcher.FindScopeDistance(rule, element) is { } distance)
            {
                Add(rule, depth, distance);
            }
        }

        AddRules(candidates.PartRules, element, depth);
    }

    private void AddRules(ImmutableArray<StyleRule> rules, Element element, int depth)
    {
        foreach (var rule in rules)
        {
            if (_matcher.FindScopeDistance(rule, element) is { } distance)
            {
                Add(rule, depth, distance);
            }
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

    private void Add(StyleRule rule, int depth, int distance)
    {
        var layer = rule.Layer?.Order ?? MatchedBlock.NoLayer;
        var block = new MatchedBlock(rule.Block, rule.Origin, depth, layer, rule.Specificity, distance, rule.Position);
        if (rule.PseudoElement is null)
        {
            ElementBlocks.Add(block);
        }
        else
        {
            GetPart(rule.PseudoElement.PseudoElement, rule.PseudoElement.Name).Blocks.Add(block);
        }
    }

    // Every list item has a marker, even if the document does not define a style for it.
    public void AddMarker()
    {
        GetPart(CssPseudoElement.Marker, MarkerName);
    }

    private PartBlocks GetPart(CssPseudoElement pseudoElement, string name)
    {
        // Old documents use other names for these two parts.
        switch (name)
        {
            case "-webkit-input-placeholder":
                return GetPart(CssPseudoElement.Placeholder, "placeholder");
            case "-webkit-file-upload-button":
                return GetPart(CssPseudoElement.FileSelectorButton, "file-selector-button");
            default:
                break;
        }

        foreach (var part in Parts)
        {
            if (part.PseudoElement == pseudoElement && part.Name == name)
            {
                return part;
            }
        }

        var newPart = new PartBlocks(pseudoElement, name);
        if (pseudoElement is CssPseudoElement.Marker)
        {
            // A rule in the default style sheet would create a marker for all elements.
            newPart.Blocks.Add(new MatchedBlock(MarkerBlock, StyleOrigin.BuiltIn, 0, MatchedBlock.NoLayer, CssSpecificity.Zero, MatchedBlock.NoScope, 0));
        }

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
            AddBlock(DirectionRules.IsRightToLeft(element)
                ? RightToLeftBlock
                : LeftToRightBlock);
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
            ElementBlocks.Add(new MatchedBlock(block, StyleOrigin.Author, depth, MatchedBlock.InlineLayer, CssSpecificity.Zero, 0, 0));
        }
    }
}
