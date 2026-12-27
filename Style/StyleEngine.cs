using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Rules;
using Std.Html.Css.Selectors;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Style.Attributes;
using Std.Html.Style.Cascade;
using Std.Html.Style.Environment;
using Std.Html.Style.Rules;
using Std.Html.Style.Selectors;
using Std.Html.Style.Values;

namespace Std.Html.Style;

// Computes the style of every element of a document, and does it again for the elements that a change can affect.
internal sealed class StyleEngine : IDisposable
{
    // A check for each element would cost more time than it saves.
    private const int CancellationInterval = 256;

    private readonly Document _document;
    private readonly CssParserContext _parserContext;
    private readonly StyleOptions _options;
    private readonly StyleInvalidator _invalidator;
    private readonly Dictionary<string, CssStyleSheet> _parsedSheets = new(StringComparer.Ordinal);
    private readonly SelectorMatcher _matcher;
    private readonly CascadeCache _cache = new();
    private readonly ElementStates _states = new();

    private StyleEnvironment _environment;
    private MediaEvaluator _mediaEvaluator;
    private ComputedStyle _defaultStyle;
    private CssStyleSheet? _userSheet;

    // Everything that depends on the rules. It is null after a change of the style sheets.
    private StyleRules? _rules;
    private BlockCollector? _collector;
    private StyleCascade? _cascade;

    // Whether any style depends on the size of the window.
    private bool _dependsOnViewport;

    // The number of elements in the current update
    private int _styledCount;

    // The style sheets that the host loaded
    public StyleSheetStore ExternalSheets { get; } = new();

    public Document Document => _document;

    public StyleEnvironment Environment => _environment;

    // The counter styles, fonts and animations of the document
    public StyleDefinitions Definitions
    {
        get
        {
            EnsureRules();
            return _rules!.GetIndex(_document).Definitions;
        }
    }

    // All style sheets of the document that are available, whether they apply on the current device or not
    public List<DocumentSheet> FindSheets()
    {
        EnsureRules();
        return _rules!.FindSheets();
    }

    // What the selectors of the document depend on
    public SelectorFeatures Features => _rules?.Features ?? SelectorFeatures.None;

    public StyleEngine(Document document, StyleEnvironment environment, StyleOptions? options = null, CssParserOptions? parserOptions = null)
    {
        _document = document;
        _environment = environment;
        _options = options ?? StyleOptions.Default;
        _parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            parserOptions ?? CssParserOptions.Default);
        _mediaEvaluator = new MediaEvaluator(environment);
        _defaultStyle = StyleBuilder.CreateDefault(environment);
        _matcher = new SelectorMatcher(document, _states, _options.MaximumVisitCount);
        _invalidator = new StyleInvalidator(this);
        document.AddObserver(_invalidator);
    }

    public void Dispose()
    {
        _document.RemoveObserver(_invalidator);
    }

    // Whether a style sheet has different rules for light and for dark applications.
    public bool DependsOnColorScheme()
    {
        EnsureRules();
        var media = _environment.Media.WithColorScheme(!_environment.Media.IsDark);
        return _rules!.HasOtherResult(new MediaEvaluator(_environment.WithMedia(media, _environment.Zoom)));
    }

    // Replaces the style sheet of the host, or removes it if the text is null. The document has more weight, except for important rules.
    public void ChangeUserSheet(string? text)
    {
        _userSheet = text is null
            ? null
            : CssStyleSheet.Parse(text, _parserContext);
        InvalidateSheets();
    }

    // Adds the content of a style sheet that the document refers to. The text is null if the host could not load it.
    public void AddExternalSheet(string address, string? text)
    {
        ExternalSheets.Add(address, text, _parserContext);
        InvalidateSheets();
    }

    // Changes the size of the window or a setting of the user. Most changes of the size do not affect any style.
    public void ChangeEnvironment(StyleEnvironment environment)
    {
        var hasOtherSize = environment.Media.Width != _environment.Media.Width || environment.Media.Height != _environment.Media.Height;
        var isSimilar = environment.HasSameDefaults(_environment);
        _environment = environment;
        _mediaEvaluator = new MediaEvaluator(environment);
        if (!isSimilar)
        {
            _defaultStyle = StyleBuilder.CreateDefault(environment);
            InvalidateSheets();
        }
        else if (_rules is not null && _rules.HasOtherResult(_mediaEvaluator))
        {
            InvalidateSheets();
        }
        else if (hasOtherSize)
        {
            // The rules stay valid, but a value such as "50vw" does not.
            _cascade = null;
            if (_dependsOnViewport)
            {
                _cache.Clear();
                _invalidator.MarkAll();
            }
        }
    }

    // Changes the element that the mouse points at, and the one that it presses.
    public void ChangePointerTargets(Element? hoveredElement, Element? activeElement)
    {
        if (hoveredElement != _states.HoveredElement && (Features & SelectorFeatures.Hover) != 0)
        {
            _invalidator.MarkTargets(_states.HoveredElement, hoveredElement);
        }

        // The default style sheet also has rules for elements that are pressed.
        if (activeElement != _states.ActiveElement)
        {
            _invalidator.MarkTargets(_states.ActiveElement, activeElement);
        }

        _states.HoveredElement = hoveredElement;
        _states.ActiveElement = activeElement;
    }

    // The rules have to be collected again.
    public void InvalidateSheets()
    {
        _rules = null;
        _collector = null;
        _cascade = null;
        _cache.Clear();
        _dependsOnViewport = false;
        _invalidator.MarkAll();
    }

    // The colors of links come from the body.
    public void InvalidateLinkColors()
    {
        _collector?.ReadLinkColors(_document.Body);
    }

    // Styles everything that is new or that a change can affect. The result is the strongest effect of all changes.
    public StyleChange Update(CancellationToken cancellationToken = default)
    {
        EnsureRules();
        _styledCount = 0;
        var change = StyleChange.None;
        try
        {
            foreach (var root in _invalidator.TakeRoots(_document))
            {
                change = StyleChanges.Max(change, UpdateSubtree(root, cancellationToken));
            }
        }
        catch (OperationCanceledException)
        {
            // The rest of the elements would keep a wrong style otherwise.
            _invalidator.MarkAll();
            throw;
        }

        return change;
    }

    // The style of an element. It is also there for elements that are not displayed.
    public ElementStyle GetStyle(Element element)
    {
        if (_invalidator.HasMarks)
        {
            Update();
        }

        EnsureRules();
        if (element.RenderingData is ElementStyle style)
        {
            return style;
        }

        // The ancestors that lack a style, from the inside to the outside
        var path = new List<Element> { element };
        var ancestor = FindParent(element);
        while (ancestor is { RenderingData: not ElementStyle })
        {
            path.Add(ancestor);
            ancestor = FindParent(ancestor);
        }

        for (var i = path.Count; i >= 1; i--)
        {
            style = ComputeStyle(path[i - 1]);
            path[i - 1].RenderingData = style;
        }

        return (ElementStyle)element.RenderingData!;
    }

    // The style of a copy of an element in another place. SVG displays such copies for the element "use". The selectors still
    // relate to the original place.
    public ComputedStyle GetCopyStyle(Element element, ComputedStyle parent)
    {
        GetStyle(element);
        _collector!.Collect(element);
        return ComputeStyle(element, parent, parent, FindRootStyle());
    }

    // Reads the length of an attribute that is not a property as well, such as "x1" of a line. The result is null if the text is
    // not valid. As in the style itself, one CSS pixel can have several pixels.
    public StyleLength? ReadSvgLength(Element element, ComputedStyle style, string text)
    {
        var declarations = new DeclarationBuilder();
        declarations.AddText(CssPropertyId.X, text, LegacyAttributes.SvgContext);
        if (declarations.ToBlock()?.Declarations is not [{ Value: CssNumericValue or CssMathValue } declaration])
        {
            return null;
        }

        var context = new ElementValueContext(_environment, element, FindRootStyle(), style);
        var value = declaration.Value.Compute(context);
        return value is CssNumericValue { Unit: CssUnit.Number or CssUnit.Integer } number
            ? StyleLength.CreatePixels(number.Number * style.EffectiveZoom)
            : StyleLength.Create(value);
    }

    private ComputedStyle? FindRootStyle()
    {
        return (_document.DocumentElement?.RenderingData as ElementStyle)?.Style;
    }

    // The declarations from the style sheets and the "style" attribute that decide about the look of an element, one for each
    // property. Attributes such as "bgcolor" only count on request.
    public List<CssDeclaration> FindDeclarations(Element element, bool includesAttributes = false)
    {
        RunCascade(element);
        return _cascade!.FindDocumentDeclarations(includesAttributes);
    }

    // Whether a style sheet or the "style" attribute defines a property of an element. The value can still be the usual one.
    public bool HasDeclaration(Element element, CssPropertyId property)
    {
        RunCascade(element);
        return _cascade!.IsDefinedByDocument(property);
    }

    private void RunCascade(Element element)
    {
        GetStyle(element);
        var parent = FindParent(element)?.RenderingData as ElementStyle;
        var root = parent is null
            ? null
            : FindRootStyle();
        _collector!.Collect(element);
        _cascade!.Run(_collector.ElementBlocks, element, null, parent?.Style ?? _defaultStyle, root);
    }

    // Whether a style sheet of the document has a rule for the element.
    public bool HasDocumentRules(Element element)
    {
        GetStyle(element);
        _collector!.Collect(element);
        return _collector.ElementBlocks.Exists(static block => block.Origin is StyleOrigin.Author && block.Layer != MatchedBlock.InlineLayer);
    }

    // The same for a part such as "::before". The list is empty if the style sheets do not contain anything for this part.
    public List<CssDeclaration> FindDeclarations(Element element, CssPseudoElement pseudoElement)
    {
        var style = GetStyle(element).Style;
        _collector!.Collect(element);
        if (_collector.Parts.Find(part => part.PseudoElement == pseudoElement) is not { } blocks)
        {
            return [];
        }

        _cascade!.Run(blocks.Blocks, element, pseudoElement, style, FindRootStyle());
        return _cascade.FindDocumentDeclarations(false);
    }

    // Replaces a value that has another meaning in another document, for example because it contains the unit "rem" or "vw". The result
    // is the same value if this is not necessary. The style is that of the element or of the part with the value.
    public CssValue RemoveDocumentUnits(Element element, ComputedStyle style, CssValue value)
    {
        var context = new DocumentValueContext(new ElementValueContext(_environment, element, FindRootStyle(), style));
        var computedValue = value.Compute(context);
        return context.DependsOnDocument
            ? computedValue.Compute(new ResolvedValueContext(style.EffectiveZoom, null))
            : value;
    }

    private static Element? FindParent(Element element)
    {
        // If a child of a host is not in a slot, it still inherits from the host.
        return element.GetComposedParent() as Element ?? element.ParentElement;
    }

    private void EnsureRules()
    {
        if (_rules is null)
        {
            _rules = new StyleRules(_document, _parserContext, _mediaEvaluator, ExternalSheets, _userSheet, _parsedSheets);
            _collector = new BlockCollector(_rules, _matcher, _parserContext);
            _collector.ReadLinkColors(_document.Body);

            // This also finds out what the selectors depend on, which decides about the effect of changes.
            _rules.GetIndex(_document);
        }

        _cascade ??= new StyleCascade(
            _environment,
            _parserContext,
            _rules.GetIndex(_document).Definitions,
            PageColorScheme.Find(_document, _parserContext),
            _options);
    }

    private StyleChange UpdateSubtree(Element root, CancellationToken cancellationToken)
    {
        var change = StyleChange.None;
        var steps = new Stack<UpdateStep>();
        steps.Push(new UpdateStep(root, true));
        while (steps.TryPop(out var step))
        {
            var element = step.Element;
            _styledCount++;
            if (_styledCount % CancellationInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var style = ComputeStyle(element);
            var elementChange = element.RenderingData is ElementStyle previous
                ? previous.Compare(style)
                : StyleChange.Layout;
            change = StyleChanges.Max(change, elementChange);

            // The old object can still have a finished layout, so an equal style does not replace it. The kind of box also depends on the
            // parent.
            var isUnchanged = step.IsParentUnchanged && elementChange is StyleChange.None;
            if (!isUnchanged)
            {
                ElementStyle.InvalidateLayout(element.ParentOrHost);
                element.RenderingData = style;
            }

            if (style.Style.Box.Display.IsNone)
            {
                ClearDescendants(element);
                continue;
            }

            foreach (var child in element.ComposedChildren)
            {
                if (child is Element childElement)
                {
                    steps.Push(new UpdateStep(childElement, isUnchanged));
                }
            }
        }

        return change;
    }

    public static void ClearStyles(Node node)
    {
        node.RenderingData = null;
        if (node is ContainerNode container)
        {
            ClearDescendants(container);
        }
    }

    // Elements that are not displayed get their style only when a caller needs it.
    private static void ClearDescendants(ContainerNode container)
    {
        foreach (var node in container.Descendants)
        {
            node.RenderingData = null;
        }
    }

    private ElementStyle ComputeStyle(Element element)
    {
        var parent = FindParent(element)?.RenderingData as ElementStyle;
        var parentStyle = parent?.Style ?? _defaultStyle;
        var layoutParent = parent?.LayoutStyle ?? _defaultStyle;
        var root = parent is null
            ? null
            : (_document.DocumentElement?.RenderingData as ElementStyle)?.Style;
        _collector!.Collect(element);
        var style = ComputeStyle(element, parentStyle, layoutParent, root);
        var layoutStyle = style.Box.Display.IsContents
            ? layoutParent
            : style;
        if (style.Box.Display.IsListItem)
        {
            _collector.AddMarker();
        }

        var parts = ImmutableArray.CreateBuilder<PseudoElementStyle>(_collector.Parts.Count);
        foreach (var part in _collector.Parts)
        {
            parts.Add(ComputePartStyle(element, part, style, layoutStyle, root ?? style));
        }

        return new ElementStyle(style, layoutStyle, parts.MoveToImmutable());
    }

    private ComputedStyle ComputeStyle(Element element, ComputedStyle parent, ComputedStyle layoutParent, ComputedStyle? root)
    {
        var blocks = _collector!.ElementBlocks;

        // The style of these elements depends on more than their name and their declarations.
        var isSpecial = root is null || element is SvgRootElement or DialogElement or InputElement or SelectElement or HtmlElement { IsPopoverOpen: true };
        if (!isSpecial && _cache.Find(blocks, element.Name, null, parent, layoutParent) is { } cachedStyle)
        {
            return cachedStyle;
        }

        var builder = _cascade!.Run(blocks, element, null, parent, root);
        StyleAdjuster.Adjust(builder, element, layoutParent);
        var style = new ComputedStyle(builder);
        _dependsOnViewport |= builder.DependsOnViewport;
        if (!isSpecial && !builder.DependsOnElement)
        {
            _cache.Add(blocks, element.Name, null, parent, layoutParent, style);
        }

        return style;
    }

    private PseudoElementStyle ComputePartStyle(Element element, PartBlocks part, ComputedStyle parent, ComputedStyle layoutParent, ComputedStyle root)
    {
        // The marks around a quote are in the language of the surrounding text.
        var isQuotationMark = element is QuoteElement && part.PseudoElement is CssPseudoElement.Before or CssPseudoElement.After;
        if (isQuotationMark || _cache.Find(part.Blocks, null, part.PseudoElement, parent, layoutParent) is not { } style)
        {
            var builder = _cascade!.Run(part.Blocks, element, part.PseudoElement, parent, root);
            StyleAdjuster.AdjustPart(builder, part.PseudoElement, part.Name, element, layoutParent);
            if (isQuotationMark)
            {
                var outerStyle = (FindParent(element)?.RenderingData as ElementStyle)?.Style ?? _defaultStyle;
                builder.ChangeFont().WebkitLocale = outerStyle.Font.WebkitLocale;
            }

            style = new ComputedStyle(builder);
            _dependsOnViewport |= builder.DependsOnViewport;
            if (!isQuotationMark && !builder.DependsOnElement)
            {
                _cache.Add(part.Blocks, null, part.PseudoElement, parent, layoutParent, style);
            }
        }

        return new PseudoElementStyle(part.PseudoElement, part.Name, style);
    }

    // An element that needs a new style
    private readonly struct UpdateStep
    {
        public Element Element { get; }

        public bool IsParentUnchanged { get; }

        public UpdateStep(Element element, bool isParentUnchanged)
        {
            Element = element;
            IsParentUnchanged = isParentUnchanged;
        }
    }
}
