using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Rules;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Style.Cascade;
using HyperText.Style.Environment;

namespace HyperText.Style.Rules;

// The rules of all style sheets of a document. A shadow tree has rules of its own.
internal sealed class StyleRules
{
    private const string CssType = "text/css";

    private readonly Document _document;
    private readonly CssParserContext _parserContext;
    private readonly StyleSheetStore _store;
    private readonly MediaEvaluator _mediaEvaluator;
    private readonly Dictionary<ContainerNode, RuleIndex> _indexes = [];

    // The texts of style sheets are often the same after a change of the document.
    private readonly Dictionary<string, CssStyleSheet> _parsedSheets;
    private readonly List<MediaResult> _mediaResults = [];
    private readonly int _maximumImportDepth;

    // The default style sheets, and that of the host. They apply to every tree.
    public RuleIndex BuiltIn { get; }

    public RuleIndex User { get; }

    // The default rules for scroll buttons and marks
    public RuleIndex ScrollControls => field ??= CreateIndex([DefaultStyleSheets.ScrollControls], StyleOrigin.BuiltIn);

    // The fonts, animations and similar rules of the document and of the host
    public StyleDefinitions Definitions => field ??= GetIndex(_document).Definitions.AddUserRules(User.Definitions);

    // Everything that a style sheet of the document or of the host depends on. The default ones are
    // not included.
    public SelectorFeatures Features { get; private set; }

    public StyleRules(
        Document document,
        CssParserContext parserContext,
        MediaEvaluator mediaEvaluator,
        StyleSheetStore store,
        CssStyleSheet? userSheet,
        Dictionary<string, CssStyleSheet> parsedSheets,
        bool inputEnabled,
        int maximumImportDepth)
    {
        _maximumImportDepth = maximumImportDepth;
        _document = document;
        _parserContext = parserContext;
        _mediaEvaluator = mediaEvaluator;
        _store = store;
        _parsedSheets = parsedSheets;
        BuiltIn = CreateDefaultIndex(inputEnabled);
        List<CssStyleSheet> userSheets = userSheet is null
            ? []
            : [userSheet];
        User = CreateIndex(userSheets, StyleOrigin.User);
        Features = User.Features;
    }

    public RuleIndex GetIndex(ContainerNode tree)
    {
        if (!_indexes.TryGetValue(tree, out var index))
        {
            index = CreateIndex(tree);
            _indexes.Add(tree, index);
            Features |= index.Features;
        }

        return index;
    }

    // Finds the "@keyframes" rule for a name in a style sheet of a tree, which becomes the tree of
    // the rule. The trees around it count as well, and finally the style sheet of the host.
    public CssKeyframesRule? FindAnimation(string name, ref ContainerNode? tree)
    {
        while (tree is not null)
        {
            if (GetIndex(tree).Definitions.FindAnimation(name) is { } rule)
            {
                return rule;
            }

            tree = (tree as ShadowRoot)?.Host?.GetRoot() as ContainerNode;
        }

        return User.Definitions.FindAnimation(name);
    }

    // Finds a function for a style sheet of a tree. The trees around it count as well, and finally
    // the style sheet of the host.
    public ScopedFunction? FindFunction(string name, ContainerNode? tree)
    {
        while (tree is not null)
        {
            if (GetIndex(tree).Definitions.FindFunction(name) is { } function)
            {
                return new ScopedFunction(function, tree);
            }

            tree = (tree as ShadowRoot)?.Host?.GetRoot() as ContainerNode;
        }

        return User.Definitions.FindFunction(name) is { } userFunction
            ? new ScopedFunction(userFunction, null)
            : null;
    }

    // Finds the "@position-try" rule for a name in a style sheet of a tree, which becomes the tree
    // of the rule. The document has the tree null here. The trees around it count as well, and
    // finally the style sheet of the host.
    public CssPositionTryRule? FindPosition(string name, ref ShadowRoot? tree)
    {
        while (tree is not null)
        {
            if (GetIndex(tree).Definitions.FindPosition(name) is { } rule)
            {
                return rule;
            }

            tree = tree.Host?.GetRoot() as ShadowRoot;
        }

        return Definitions.FindPosition(name);
    }

    // Whether the result of a media query is another one now.
    public bool HasOtherResult(MediaEvaluator evaluator)
    {
        foreach (var result in _mediaResults)
        {
            if (evaluator.Matches(result.Queries) != result.IsMatch)
            {
                return true;
            }
        }

        return false;
    }

    // Whether the element is or contains a style sheet.
    public static bool IsStyleSheet(Element element)
    {
        return element.Tag is HtmlTag.Style or HtmlTag.Link || element is SvgElement { Name.LocalName: "style" };
    }

    // Whether the element can affect the styles of the whole document.
    public static bool AffectsAll(Element element)
    {
        return IsStyleSheet(element) || element.Tag is HtmlTag.Meta;
    }

    // All style sheets of the document that are available, whether they apply on the current device
    // or not
    public List<DocumentSheet> FindSheets()
    {
        var sheets = new List<DocumentSheet>();
        foreach (var node in _document.Descendants)
        {
            if (node is Element element && IsStyleSheet(element) && FindSheet(element) is { } sheet)
            {
                sheets.Add(new DocumentSheet(element, sheet));
            }
        }

        return sheets;
    }

    private RuleIndex CreateDefaultIndex(bool inputEnabled)
    {
        if (DefaultRuleIndex.Find(_parserContext.IsQuirksMode, inputEnabled, _mediaEvaluator) is not { } defaultIndex)
        {
            List<CssStyleSheet> sheets = [DefaultStyleSheets.Html];
            if (_parserContext.IsQuirksMode)
            {
                sheets.Add(DefaultStyleSheets.Quirks);
            }

            sheets.Add(DefaultStyleSheets.Svg);
            sheets.Add(DefaultStyleSheets.MathMl);
            if (inputEnabled)
            {
                sheets.Add(DefaultStyleSheets.FieldControls);
            }

            var index = CreateIndex(sheets, StyleOrigin.BuiltIn);
            defaultIndex = new DefaultRuleIndex(index, _parserContext.IsQuirksMode, inputEnabled, _mediaResults);
            defaultIndex.Share();
            _mediaResults.Clear();
        }

        _mediaResults.AddRange(defaultIndex.MediaResults);
        return defaultIndex.CreateIndex();
    }

    private RuleIndex CreateIndex(List<CssStyleSheet> sheets, StyleOrigin origin)
    {
        var collector = new RuleCollector(_document, _mediaEvaluator, _store, _maximumImportDepth);
        foreach (var sheet in sheets)
        {
            collector.Add(sheet, origin, null, null);
        }

        return FinishIndex(collector);
    }

    private RuleIndex CreateIndex(ContainerNode tree)
    {
        var collector = new RuleCollector(_document, _mediaEvaluator, _store, _maximumImportDepth);
        foreach (var node in tree.Descendants)
        {
            if (node is Element element && IsStyleSheet(element) && FindSheet(element) is { } sheet && Applies(element, collector))
            {
                collector.Add(sheet, StyleOrigin.Author, tree, element);
            }
        }

        return FinishIndex(collector);
    }

    private RuleIndex FinishIndex(RuleCollector collector)
    {
        _mediaResults.AddRange(collector.MediaResults);
        return collector.CreateIndex(_parserContext.IsQuirksMode);
    }

    private bool Applies(Element element, RuleCollector collector)
    {
        return element.GetAttribute(HtmlAttribute.Media) is not { Length: > 0 } media
            || collector.Matches(CssMediaQueryList.Parse(media, _parserContext));
    }

    // The style sheet of the element, or null if there is none.
    private CssStyleSheet? FindSheet(Element element)
    {
        if (element.GetAttribute(HtmlAttribute.Type) is { Length: > 0 } type && !type.Equals(CssType, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return element is LinkElement link
            ? FindLinkedSheet(link)
            : ParseSheet(element.GetChildText());
    }

    private CssStyleSheet? FindLinkedSheet(LinkElement link)
    {
        if (!HasRelation(link, "stylesheet") || HasRelation(link, "alternate") || link.IsDisabled)
        {
            return null;
        }

        return link.GetAttribute(HtmlAttribute.Href) is { Length: > 0 } text && _document.ResolveUri(text) is { } uri
            ? _store.Find(text.Trim(), uri.Href)
            : null;
    }

    private static bool HasRelation(LinkElement link, string relation)
    {
        foreach (var word in link.RelationList)
        {
            if (AsciiLetters.AreEqualIgnoringCase(word, relation))
            {
                return true;
            }
        }

        return false;
    }

    private CssStyleSheet ParseSheet(string text)
    {
        if (!_parsedSheets.TryGetValue(text, out var sheet))
        {
            sheet = CssStyleSheet.Parse(text, _parserContext);
            _parsedSheets.Add(text, sheet);
        }

        return sheet;
    }
}
