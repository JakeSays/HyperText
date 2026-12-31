using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Cascade;
using HyperText.Style.Rules;

namespace HyperText.Style.Pagination;

// Computes the styles of printed pages, and of the boxes in their margins. A page inherits from the
// root element of the document.
internal sealed class PageStyles
{
    private const int PagesPerSheet = 2;

    // The names in the order of "PageMarginSlot"
    private static readonly ImmutableArray<string> SlotNames =
    [
        "top-left-corner",
        "top-left",
        "top-center",
        "top-right",
        "top-right-corner",
        "right-top",
        "right-middle",
        "right-bottom",
        "bottom-right-corner",
        "bottom-right",
        "bottom-center",
        "bottom-left",
        "bottom-left-corner",
        "left-bottom",
        "left-middle",
        "left-top",
    ];

    private readonly PageDefaults _defaults;
    private readonly StyleRules _rules;
    private readonly RuleIndex _documentRules;
    private readonly StyleCascade _cascade;
    private readonly Element _root;
    private readonly ComputedStyle _rootStyle;

    // Most pages have the same style.
    private readonly Dictionary<(string? Name, bool IsFirst, bool IsLeft, float Zoom, bool IgnoresDocument), ComputedStyle> _pageStyles = [];
    private readonly Dictionary<(PageMarginSlot Slot, string? Name, bool IsFirst, bool IsLeft), ComputedStyle?> _marginStyles = [];

    public PageStyles(PageDefaults defaults, StyleRules rules, RuleIndex documentRules, StyleCascade cascade, Element root, ComputedStyle rootStyle)
    {
        _defaults = defaults;
        _rules = rules;
        _documentRules = documentRules;
        _cascade = cascade;
        _root = root;
        _rootStyle = rootStyle;
    }

    // The index of the first page is 0. The name is that of the property "page", or null. The zoom
    // changes all lengths of the page, but not those of its content.
    public ComputedStyle GetPageStyle(int index, string? name, float zoom = 1, bool ignoresDocument = false)
    {
        var isFirst = index == 0;
        var isLeft = IsLeft(index, _rootStyle);

        // If the document does not have a visible root, its rules do not have an effect either.
        var ignoresRules = ignoresDocument || _rootStyle.Box.Display.IsNone;
        var key = (name, isFirst, isLeft, zoom, ignoresRules);
        if (!_pageStyles.TryGetValue(key, out var style))
        {
            var blocks = new List<MatchedBlock> { CreateDefaultBlock(zoom) };
            if (!ignoresRules)
            {
                AddPageBlocks(blocks, _rules.User, StyleOrigin.User, name, isFirst, isLeft);
                AddPageBlocks(blocks, _documentRules, StyleOrigin.Author, name, isFirst, isLeft);
            }

            style = ComputeStyle(blocks, _rootStyle);
            _pageStyles.Add(key, style);
        }

        return style;
    }

    // The style of a box in the margin, or null if the style sheets do not mention it. The box
    // inherits from the page.
    public ComputedStyle? FindMarginStyle(PageMarginSlot slot, int index, string? name, ComputedStyle pageStyle)
    {
        var isFirst = index == 0;
        var isLeft = IsLeft(index, pageStyle);
        var key = (slot, name, isFirst, isLeft);
        if (!_marginStyles.TryGetValue(key, out var style))
        {
            style = CreateMarginStyle(SlotNames[(int)slot], name, isFirst, isLeft, pageStyle);
            _marginStyles.Add(key, style);
        }

        return style;
    }

    private ComputedStyle? CreateMarginStyle(string slotName, string? name, bool isFirst, bool isLeft, ComputedStyle pageStyle)
    {
        var blocks = new List<MatchedBlock>();
        AddMarginBlocks(blocks, _rules.User, StyleOrigin.User, slotName, name, isFirst, isLeft);
        AddMarginBlocks(blocks, _documentRules, StyleOrigin.Author, slotName, name, isFirst, isLeft);
        if (blocks.Count == 0)
        {
            return null;
        }

        var display = new CssDeclaration(CssPropertyId.Display, CssKeywordValue.Create(CssValueKeyword.Block), false);
        blocks.Add(CreateBlock(new StyleBlock([display]), StyleOrigin.BuiltIn, MatchedBlock.NoLayer, CssSpecificity.Zero, blocks.Count));
        AddMarginBlocks(blocks, _rules.BuiltIn, StyleOrigin.BuiltIn, slotName, name, isFirst, isLeft);
        return ComputeStyle(blocks, pageStyle);
    }

    // In a book with right-to-left text, the first page is on the left.
    private static bool IsLeft(int index, ComputedStyle style)
    {
        var isEven = index % PagesPerSheet == 0;
        return isEven == style.Text.Direction is CssValueKeyword.Rtl;
    }

    private ComputedStyle ComputeStyle(List<MatchedBlock> blocks, ComputedStyle parent)
    {
        blocks.Sort(static (left, right) => left.Compare(right, false));
        return new ComputedStyle(_cascade.RunPage(blocks, _root, parent, _rootStyle));
    }

    private MatchedBlock CreateDefaultBlock(float zoom)
    {
        var isImportant = _defaults.HasFixedMargins;
        ImmutableArray<CssDeclaration> declarations =
        [
            new(CssPropertyId.Display, CssKeywordValue.Create(CssValueKeyword.Block), false),
            new(CssPropertyId.Zoom, CssNumericValue.Create(zoom, CssUnit.Number), false),
            new(CssPropertyId.MarginTop, CssNumericValue.Create(_defaults.MarginTop, CssUnit.Pixel), isImportant),
            new(CssPropertyId.MarginRight, CssNumericValue.Create(_defaults.MarginRight, CssUnit.Pixel), isImportant),
            new(CssPropertyId.MarginBottom, CssNumericValue.Create(_defaults.MarginBottom, CssUnit.Pixel), isImportant),
            new(CssPropertyId.MarginLeft, CssNumericValue.Create(_defaults.MarginLeft, CssUnit.Pixel), isImportant),
        ];
        return CreateBlock(new StyleBlock(declarations), StyleOrigin.BuiltIn, MatchedBlock.NoLayer, CssSpecificity.Zero, 0);
    }

    private static void AddPageBlocks(List<MatchedBlock> blocks, RuleIndex index, StyleOrigin origin, string? name, bool isFirst, bool isLeft)
    {
        foreach (var rule in index.Definitions.Pages)
        {
            if (rule.Matches(name, isFirst, isLeft))
            {
                blocks.Add(CreateBlock(rule.Block, origin, rule.Layer, rule.Specificity, blocks.Count));
            }
        }
    }

    private static void AddMarginBlocks(
        List<MatchedBlock> blocks,
        RuleIndex index,
        StyleOrigin origin,
        string slotName,
        string? pageName,
        bool isFirst,
        bool isLeft)
    {
        foreach (var rule in index.Definitions.Pages)
        {
            if (rule.Matches(pageName, isFirst, isLeft))
            {
                foreach (var block in rule.FindMarginBlocks(slotName))
                {
                    blocks.Add(CreateBlock(block, origin, rule.Layer, rule.Specificity, blocks.Count));
                }
            }
        }
    }

    private static MatchedBlock CreateBlock(StyleBlock block, StyleOrigin origin, int layer, CssSpecificity specificity, int position)
    {
        return new MatchedBlock(block, origin, 0, layer, specificity, MatchedBlock.NoScope, position);
    }
}
