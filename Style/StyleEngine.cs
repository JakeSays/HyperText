using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Style.Anchors;
using HyperText.Style.Animations;
using HyperText.Style.Attributes;
using HyperText.Style.Cascade;
using HyperText.Style.Containers;
using HyperText.Style.Environment;
using HyperText.Style.Images;
using HyperText.Style.Pagination;
using HyperText.Style.Rules;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Style;

// Computes the style of every element of a document, and does it again for the elements that a
// change can affect.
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
    private readonly CascadeCache _cache;
    private readonly ElementStates _states = new();
    private readonly ContainerStates _containers = new();
    private readonly ImageFormats _imageFormats;
    private readonly PictureSizes _pictures;

    private StyleEnvironment _environment;
    private MediaEvaluator _mediaEvaluator;
    private ComputedStyle _defaultStyle;
    private CssStyleSheet? _userSheet;
    private bool _inputEnabled;

    // Everything that depends on the rules. It is null after a change of the style sheets.
    private StyleRules? _rules;
    private BlockCollector? _collector;
    private StyleCascade? _cascade;

    // Whether any style depends on the size of the window.
    private bool _dependsOnViewport;

    // The animations and transitions of the document
    private readonly AnimationStore _animations;

    // The styles at the start of the current frame, for elements that can get several styles in it.
    // The reason are styles that depend on the layout.
    private readonly Dictionary<Element, ElementStyle?> _earlierStyles = [];
    private bool _isInFrame;

    // The strongest effect of the changes since the last call of "Update"
    private StyleChange _unreportedChange;

    // The style sheets that the host loaded
    public StyleSheetStore ExternalSheets { get; }

    public Document Document => _document;

    public StyleOptions Options => _options;

    public CssParserContext ParserContext => _parserContext;

    public StyleEnvironment Environment => _environment;

    // Whether the user can fill out forms. Some fields display small buttons then.
    public bool InputEnabled
    {
        get => _inputEnabled;
        set
        {
            if (value != _inputEnabled)
            {
                _inputEnabled = value;
                InvalidateSheets();
            }
        }
    }

    // The elements whose size other styles depend on. The layout has to find out about their sizes.
    public ContainerStates Containers => _containers;

    public AnimationStore Animations => _animations;

    // The counter styles, fonts and animations of the document and of the user
    public StyleDefinitions Definitions
    {
        get
        {
            EnsureRules();
            return _rules!.Definitions;
        }
    }

    // The number of elements for which the last update computed a style
    public int StyledCount { get; private set; }

    // Whether an update would compute new styles because of a change of the document or of a state.
    public bool HasPendingChanges => _invalidator.HasMarks;

    // Whether the mouse presses the arrow that increases a number, or else whether it points at
    // this arrow.
    public bool IsAtIncrease => (_states.Active ?? _states.Hovered) is { IsAtIncrease: true };

    // What the selectors of the document depend on
    public SelectorFeatures Features => _rules?.Features ?? SelectorFeatures.None;

    public StyleEngine(
        Document document,
        StyleEnvironment environment,
        StyleOptions? options = null,
        CssParserOptions? parserOptions = null,
        ImageFormats? imageFormats = null)
    {
        _document = document;
        _environment = environment;
        _options = options ?? StyleOptions.Default;
        _cache = new CascadeCache(_options.MaximumCachedStyleCount);
        _parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            parserOptions ?? CssParserOptions.Default);
        _imageFormats = imageFormats ?? new ImageFormats(static () => false);
        _pictures = new PictureSizes(new ImageSourceSelector(environment, _parserContext, _imageFormats));
        ExternalSheets = new StyleSheetStore(_parserContext);
        _animations = new AnimationStore(_parserContext, _options);
        _mediaEvaluator = new MediaEvaluator(environment);
        _defaultStyle = StyleBuilder.CreateDefault(environment, document);
        _matcher = new SelectorMatcher(document, _states, _options.MaximumVisitCount, true);
        _invalidator = new StyleInvalidator(this);
        document.ColorFormatter = FieldColors.Format;
        document.AddObserver(_invalidator);
    }

    public void Dispose()
    {
        _document.RemoveObserver(_invalidator);
    }

    // All style sheets of the document that are available, whether they apply on the current device
    // or not
    public List<DocumentSheet> FindSheets()
    {
        EnsureRules();
        return _rules!.FindSheets();
    }

    // Whether a style sheet has different rules for light and for dark applications.
    public bool DependsOnColorScheme()
    {
        EnsureRules();
        var media = _environment.Media.WithColorScheme(!_environment.Media.IsDark);
        return _rules!.HasOtherResult(new MediaEvaluator(_environment.WithMedia(media, _environment.Zoom)));
    }

    // Replaces the style sheet of the host, or removes it if the text is null. The document has
    // more weight, except for important rules.
    public void ChangeUserSheet(string? text)
    {
        _userSheet = text is null
            ? null
            : CssStyleSheet.Parse(text, _parserContext);
        InvalidateSheets();
    }

    // Adds the content of a style sheet that the document refers to. The text is null if the host
    // could not load it.
    public void AddExternalSheet(string uri, string? text)
    {
        ExternalSheets.Add(uri, text);
        InvalidateSheets();
    }

    // Requests all style sheets again that the host could not load.
    public void ForgetFailedSheets()
    {
        if (ExternalSheets.ForgetFailures())
        {
            InvalidateSheets();
        }
    }

    // Changes the size of the window or a setting of the user. Most changes of the size do not
    // affect any style.
    public void ChangeEnvironment(StyleEnvironment environment)
    {
        var hasOtherSize = environment.Media.ViewportWidth != _environment.Media.ViewportWidth
            || environment.Media.ViewportHeight != _environment.Media.ViewportHeight;
        var isSimilar = environment.HasSameDefaults(_environment);
        _environment = environment;
        _mediaEvaluator = new MediaEvaluator(environment);
        foreach (var image in _pictures.ChangeSelector(new ImageSourceSelector(environment, _parserContext, _imageFormats)))
        {
            _invalidator.Mark(image);
        }

        if (!isSimilar)
        {
            _defaultStyle = StyleBuilder.CreateDefault(environment, _document);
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
            if (_dependsOnViewport || _containers.DependsOnViewport)
            {
                _cache.Clear();
                _invalidator.MarkAll();
            }
        }
    }

    // Changes what the mouse points at, and what it presses. The result is true if the theme draws
    // a form field in another way now.
    public bool ChangePointerTargets(PointerTarget? hovered, PointerTarget? active)
    {
        var hasNewLook = false;
        if (!Equals(hovered, _states.Hovered))
        {
            var previous = _states.Hovered;
            var previousField = _states.HoveredField;
            _states.ChangeHovered(hovered);
            var field = _states.HoveredField;
            if ((Features & SelectorFeatures.Hover) != 0)
            {
                _invalidator.MarkTargets(previous, hovered);
                MarkLabeledFields(previousField, field);
            }
            else if (_inputEnabled)
            {
                // The default style sheets only have rules for the small buttons in fields.
                _invalidator.MarkHoveredField(previous?.Element);
                _invalidator.MarkHoveredField(hovered?.Element);
                _invalidator.MarkHoveredField(previousField);
                _invalidator.MarkHoveredField(field);
            }

            hasNewLook = IsDrawnByTheme(previous, previousField) || IsDrawnByTheme(hovered, field);
        }

        if (!Equals(active, _states.Active))
        {
            var previous = _states.Active;
            var previousField = _states.ActiveField;
            _states.ChangeActive(active);
            var field = _states.ActiveField;
            if ((Features & SelectorFeatures.Active) != 0)
            {
                _invalidator.MarkTargets(previous, active);
                MarkLabeledFields(previousField, field);
            }
            else
            {
                // The default style sheet only has rules for links and buttons.
                _invalidator.MarkPressedControl(previous?.Element);
                _invalidator.MarkPressedControl(active?.Element);
                _invalidator.MarkPressedControl(previousField);
                _invalidator.MarkPressedControl(field);
            }

            hasNewLook |= IsDrawnByTheme(previous, previousField) || IsDrawnByTheme(active, field);
        }

        return hasNewLook;
    }

    // Whether the mouse points at an element, at its label, or at a part of a form field if there
    // is a name.
    public bool IsHovered(Element element, string? part = null)
    {
        return _states.IsHovered(element, part);
    }

    public bool IsActive(Element element, string? part = null)
    {
        return _states.IsActive(element, part);
    }

    // Changes the option that the arrow keys have gone to in a list with several choices. It is
    // null while the keys choose options as usual.
    public void ChangeCurrentOption(Element? option)
    {
        if (option == _states.CurrentOption)
        {
            return;
        }

        if (_states.CurrentOption is { } previousOption)
        {
            _invalidator.MarkForState(previousOption);
        }

        if (option is not null)
        {
            _invalidator.MarkForState(option);
        }

        _states.CurrentOption = option;
    }

    // Changes the part of a field that has the focus, for example the month of a date. Both
    // arguments are null if the focus is somewhere else.
    public void ChangeFocusedPart(Element? field, string? name)
    {
        StyleTarget? part = field is null || name is null
            ? null
            : new StyleTarget(field, CssPseudoElement.InnerElement, name);
        if (part == _states.FocusedFieldPart)
        {
            return;
        }

        if (_states.FocusedFieldPart is { Element: var previousField })
        {
            _invalidator.MarkForState(previousField);
        }

        if (field is not null)
        {
            _invalidator.MarkForState(field);
        }

        _states.FocusedFieldPart = part;
    }

    // Changes the element that ":target" matches. The last link to a place in the document has led
    // to this element. It is null if there is none.
    public void ChangeTarget(Element? target)
    {
        var isUnchanged = target is null
            ? _states.Targets.Count == 0
            : _states.Targets.Count == 1 && _states.Targets.Contains(target);
        if (isUnchanged)
        {
            return;
        }

        foreach (var previousTarget in _states.Targets)
        {
            _invalidator.MarkForState(previousTarget);
        }

        _states.Targets.Clear();
        if (target is not null)
        {
            AddTarget(target);
        }
    }

    // Adds an element that ":target" also matches, because another document uses it.
    public void AddTarget(Element target)
    {
        if (_states.Targets.Add(target))
        {
            _invalidator.MarkForState(target);
        }
    }

    public PartState FindPartState(StyleTarget target)
    {
        return _states.FindPart(target);
    }

    // Changes the states of a scroll button or mark that are in the mask. For a link that is a
    // mark, the target is an element. The result is true if other styles are necessary.
    public bool ChangePartState(StyleTarget target, PartState mask, PartState state)
    {
        if (!_states.ChangePart(target, mask, state) || !HasSelectorFor(mask))
        {
            return false;
        }

        _invalidator.MarkForState(target.Element);
        return true;
    }

    // Changes the scroll button or mark that the mouse points at, the group around the mouse, and
    // the button or mark that the mouse presses. The result is true if the theme can draw a button
    // in another way now.
    public bool ChangePointerParts(StyleTarget? hoveredPart, StyleTarget? hoveredGroup, StyleTarget? activePart)
    {
        var hasNewLook = (hoveredPart != _states.HoveredPart && (IsButton(hoveredPart) || IsButton(_states.HoveredPart)))
            || (activePart != _states.ActivePart && (IsButton(activePart) || IsButton(_states.ActivePart)));
        MovePartState(_states.HoveredPart, hoveredPart, PartState.Hovered);
        MovePartState(_states.HoveredGroup, hoveredGroup, PartState.Hovered);
        MovePartState(_states.ActivePart, activePart, PartState.Active);
        _states.HoveredPart = hoveredPart;
        _states.HoveredGroup = hoveredGroup;
        _states.ActivePart = activePart;
        return hasNewLook;

        static bool IsButton(StyleTarget? part)
        {
            return part is { PseudoElement: { } pseudoElement } && ScrollControl.IsButton(pseudoElement);
        }
    }

    // Changes the scroll button or mark with the focus, or removes the focus from it. The result is
    // true if this is another one than before.
    public bool ChangePartFocus(PartFocus? focus)
    {
        const PartState Mask = PartState.Focused | PartState.FocusVisible;
        var previous = _states.PartFocus;
        if (previous?.Part == focus?.Part && previous?.IsVisible == focus?.IsVisible)
        {
            return false;
        }

        if (previous is not null)
        {
            ChangePartState(previous.Part, Mask, PartState.None);
        }

        if (previous?.Group is { } previousGroup)
        {
            ChangePartState(previousGroup, PartState.FocusWithin, PartState.None);
        }

        _states.PartFocus = focus;
        if (focus is not null)
        {
            var newState = focus.IsVisible
                ? Mask
                : PartState.Focused;
            ChangePartState(focus.Part, Mask, newState);
        }

        if (focus?.Group is { } group)
        {
            ChangePartState(group, PartState.FocusWithin, PartState.FocusWithin);
        }

        if ((Features & SelectorFeatures.Focus) != 0)
        {
            _invalidator.MarkAll();
        }

        return true;
    }

    // Changes the number of columns of an element. The result is true if other styles are
    // necessary.
    public bool ChangeColumnCount(Element element, int count)
    {
        if (!_states.ChangeColumnCount(element, count))
        {
            return false;
        }

        _invalidator.Mark(element);
        return true;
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

        // A browser waits for style sheets before it displays a page, so they do not change
        // anything step by step.
        _animations.AllowsTransitions = false;
    }

    // Changes the clock of the animations, which returns the seconds since the start of the page.
    // If the clock is null, all of them are finished from the start. The number is the largest one
    // of repetitions, or null if the style sheet decides.
    public void ChangeClock(Func<double>? clock, int? maximumIterationCount)
    {
        var isUnchanged = (clock is null) == (_animations.Clock is null) && maximumIterationCount == _animations.MaximumIterationCount;
        _animations.Clock = clock;
        _animations.MaximumIterationCount = maximumIterationCount;
        if (!isUnchanged)
        {
            _invalidator.MarkAll();
        }
    }

    // Starts all animations from the beginning. The caller has to reset the clock before the next
    // update.
    public void RestartAnimations()
    {
        _animations.Clear();
        _invalidator.MarkAll();
    }

    // All updates until the end of the frame belong to the same picture of the page. There are
    // several of them if styles depend on the layout.
    public void StartFrame()
    {
        _isInFrame = true;
        _containers.StartFrame();
        _animations.UpdateTime();
    }

    public void FinishFrame()
    {
        _isInFrame = false;
        _earlierStyles.Clear();
        _animations.AllowsTransitions = true;
    }

    // Stores the sizes of the containers after a layout. The result is true if other styles are
    // necessary because of them.
    public bool UpdateContainers(Dictionary<Element, ContainerSize> sizes)
    {
        var elements = _containers.Update(sizes);
        foreach (var element in elements)
        {
            _invalidator.Mark(element);
        }

        return elements.Count > 0;
    }

    // Stores the place that the layout found for an absolute box. The result is true if styles of
    // children depend on it, so that another layout is necessary.
    public bool ChangePosition(Element element, ComputedStyle style)
    {
        if (element.RenderingData is not ElementStyle elementStyle)
        {
            return false;
        }

        var hasChanged = false;
        foreach (var child in element.ComposedChildren)
        {
            if (child is Element { RenderingData: ElementStyle { Style.UsesParentValues: true } } childElement)
            {
                if (!hasChanged && elementStyle.InheritedStyle.HasSameValues(style))
                {
                    return false;
                }

                hasChanged = true;
                _invalidator.Mark(childElement);
            }
        }

        elementStyle.PositionStyle = style;
        return hasChanged;
    }

    // The colors of links come from the body.
    public void InvalidateLinkColors()
    {
        _collector?.ReadLinkColors(_document.Body);
    }

    // Styles everything that is new or that a change can affect. The result is the strongest effect
    // of all changes.
    public StyleChange Update(CancellationToken cancellationToken = default)
    {
        UpdateStyles(cancellationToken);
        var change = _unreportedChange;
        _unreportedChange = StyleChange.None;
        return change;
    }

    // The style of an element. It is also there for elements that are not displayed.
    public ElementStyle GetStyle(Element element)
    {
        if (_invalidator.HasMarks)
        {
            // The caller only needs a style, so the next update reports the changes.
            UpdateStyles(default);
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
            // An element that is not displayed does not have animations.
            style = ComputeStyle(path[i - 1], null, false);
            path[i - 1].RenderingData = style;
        }

        return (ElementStyle)element.RenderingData!;
    }

    // The style of an element that inherits from another style than that of its parent. SVG
    // displays copies of elements in other places for the element "use", and the first line of a
    // block can have a style of its own. The selectors still relate to the original place.
    public ComputedStyle GetCopyStyle(Element element, ComputedStyle parent)
    {
        GetStyle(element);
        _collector!.Collect(element);
        return ComputeStyle(element, parent, parent, FindRootStyle(), _animations.FindEffects(new StyleTarget(element)));
    }

    // The same for a part such as "::before". The owner is the part around it, or null. The result
    // is null if the style sheets do not contain anything for this part.
    public ComputedStyle? FindPartStyle(Element element, CssPseudoElement pseudoElement, ComputedStyle parent, CssPseudoElement? owner = null)
    {
        GetStyle(element);
        _collector!.Collect(element);
        if (_collector.Parts.Find(part => part.PseudoElement == pseudoElement && part.Owner == owner) is not { } part)
        {
            return null;
        }

        var effects = _animations.FindEffects(new StyleTarget(element, part.PseudoElement, part.Name, owner));
        return ComputePartStyle(element, part, parent, parent, FindRootStyle() ?? parent, effects).Style;
    }

    // The style for a part of a scroll bar in the current state, or for the corner between two
    // scroll bars. The result is null if the style sheets do not contain anything for it.
    public ComputedStyle? FindScrollbarStyle(
        Element element,
        CssPseudoElement pseudoElement,
        ScrollbarState? scrollbar = null,
        ScrollbarPart part = ScrollbarPart.None)
    {
        var style = GetStyle(element).Style;
        _matcher.ChangeScrollbar(scrollbar, part);
        _collector!.Collect(element);
        _matcher.ChangeScrollbar(null, ScrollbarPart.None);
        return _collector.Parts.Find(blocks => blocks.PseudoElement == pseudoElement && blocks.Owner is null) is { } blocks
            ? ComputePartStyle(element, blocks, style, style, FindRootStyle() ?? style).Style
            : null;
    }

    // The style of an absolute box with the lengths that depend on the places of anchors. The part
    // is null for the element itself, and the fallback is null for the first position. The result
    // is null if the rule for another position is missing.
    public ComputedStyle? FindPositionStyle(Element element, CssPseudoElement? part, AnchorSource anchors, PositionFallback? fallback)
    {
        var elementStyle = GetStyle(element);
        _collector!.Collect(element);
        _collector.AddControls(element, _states, elementStyle.Style.Direction);
        var partBlocks = part is null
            ? null
            : _collector.Parts.Find(blocks => blocks.PseudoElement == part && blocks.Owner is null);
        var blocks = part is null
            ? _collector.ElementBlocks
            : partBlocks?.Blocks;
        if (blocks is null)
        {
            return null;
        }

        var flip = fallback?.FindFlip(anchors.ContainerDirection.IsHorizontal) ?? default;
        if (fallback is not null && !AddPosition(ref blocks, fallback, flip))
        {
            return null;
        }

        var root = FindRootStyle();
        if (partBlocks is not null)
        {
            var pseudoElement = partBlocks.PseudoElement;
            var partStyle = elementStyle.Style;
            var partEffects = _animations.FindEffects(new StyleTarget(element, pseudoElement, partBlocks.Name));
            var partBuilder = _cascade!.RunPosition(blocks, element, pseudoElement, partStyle, root ?? partStyle, partEffects, anchors, flip);
            StyleAdjuster.AdjustPart(partBuilder, pseudoElement, partBlocks.Name, element, elementStyle.LayoutStyle);
            return new ComputedStyle(partBuilder);
        }

        var parent = FindParent(element)?.RenderingData as ElementStyle;
        if (parent is null)
        {
            // The element is the root itself.
            root = null;
        }

        var effects = _animations.FindEffects(new StyleTarget(element));
        var builder = _cascade!.RunPosition(
            blocks,
            element,
            null,
            FindOuterPart(element, parent)?.Style ?? parent?.InheritedStyle ?? _defaultStyle,
            root,
            effects,
            anchors,
            flip);
        StyleAdjuster.Adjust(builder, element, parent?.LayoutStyle ?? _defaultStyle);
        return new ComputedStyle(builder);
    }

    // Uses the properties of another style that belong to a position, as far as they differ from
    // those of the element. The first style is a copy of that of the element with some changes.
    public ComputedStyle ReplacePosition(ComputedStyle style, ComputedStyle elementStyle, ComputedStyle position)
    {
        var builder = new StyleBuilder(_environment, null, style, style, null, _parserContext.IsQuirksMode);
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            var isAllowed = (CssProperties.GetTraits(property) & CssPropertyTraits.InPositionTry) != 0 && StyleProperties.HasField(property);
            if (isAllowed && !CssValue.AreEqual(elementStyle.GetValue(property), position.GetValue(property)))
            {
                builder.SetComputed(property, position.GetValue(property));
            }
        }

        return new ComputedStyle(builder);
    }

    // How an element looks if the user selects it, or null if the document does not define
    // anything. The parent is the same for the element around it.
    public SelectionStyle? FindSelectionStyle(Element element, SelectionStyle? parent)
    {
        if (GetStyle(element).FindPseudoElement(CssPseudoElement.Selection) is not { } style)
        {
            return parent;
        }

        _collector!.Collect(element);
        return _collector.Parts.Find(static part => part.PseudoElement is CssPseudoElement.Selection) is { } blocks
            ? SelectionStyle.Create(style, blocks.Blocks, parent)
            : parent;
    }

    // Changes the style of a text for the time while it is selected.
    public ComputedStyle CreateSelectedStyle(ComputedStyle style, SelectionStyle selection)
    {
        var builder = new StyleBuilder(_environment, null, style, style, null, _parserContext.IsQuirksMode);
        var text = builder.ChangeText();
        text.TextShadow = selection.Shadow;
        if (selection.TextColor is { } color)
        {
            // The lines at the text have the same color.
            text.Color = new StyleColor(color);
            text.WebkitTextFillColor = StyleColor.Current;
            text.TextEmphasisColor = StyleColor.Current;
            text.Decorations = [.. text.Decorations.Select(decoration => decoration.WithColor(color))];
        }

        if (selection.Decoration is { } line)
        {
            text.Decorations = text.Decorations.Add(line);
        }

        return new ComputedStyle(builder);
    }

    // Reads the length of an attribute that is not a property as well, such as "x1" of a line. The
    // result is null if the text is not valid. As in the style itself, one CSS pixel can have
    // several pixels.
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

    // The styles of printed pages. The document has a root element. Units such as "vw" relate to
    // the paper there.
    public PageStyles CreatePageStyles(PageDefaults defaults)
    {
        var root = _document.DocumentElement!;
        var rootStyle = GetStyle(root).Style;
        var rules = _rules!;
        var documentRules = rules.GetIndex(_document);
        var media = _environment.Media.WithSize(defaults.Width, defaults.Height);
        var cascade = new StyleCascade(
            _environment.WithMedia(media, _environment.Zoom),
            _parserContext,
            rules,
            PageColorScheme.Find(_document, _parserContext),
            _options,
            new ContainerStates());
        return new PageStyles(defaults, rules, documentRules, cascade, root, rootStyle);
    }

    // The declarations from the style sheets and the "style" attribute that decide about the look
    // of an element, one for each property. Attributes such as "bgcolor" only count on request.
    public List<CssDeclaration> FindDeclarations(Element element, bool includesAttributes = false)
    {
        RunCascade(element);
        return _cascade!.FindDocumentDeclarations(includesAttributes);
    }

    // Whether a style sheet or the "style" attribute defines a property of an element. The value
    // can still be the usual one.
    public bool HasDeclaration(Element element, CssPropertyId property)
    {
        RunCascade(element);
        return _cascade!.IsDefinedByDocument(property);
    }

    // Whether a style sheet of the document has a rule for the element.
    public bool HasDocumentRules(Element element)
    {
        GetStyle(element);
        _collector!.Collect(element);
        return _collector.ElementBlocks.Exists(static block => block.Origin is StyleOrigin.Author && block.Layer != MatchedBlock.InlineLayer);
    }

    // The same for a part such as "::before". The list is empty if the style sheets do not contain
    // anything for this part.
    public List<CssDeclaration> FindDeclarations(Element element, CssPseudoElement pseudoElement)
    {
        var style = GetStyle(element).Style;
        _collector!.Collect(element);
        if (_collector.Parts.Find(part => part.PseudoElement == pseudoElement && part.Owner is null) is not { } blocks)
        {
            return [];
        }

        _cascade!.Run(blocks.Blocks, element, pseudoElement, style, FindRootStyle());
        return _cascade.FindDocumentDeclarations(false);
    }

    // Replaces a value that has another meaning in another document, for example because it
    // contains the unit "rem" or "vw". The result is the same value if this is not necessary. The
    // style is that of the element or of the part with the value.
    public CssValue RemoveDocumentUnits(Element element, ComputedStyle style, CssValue value)
    {
        var context = new DocumentValueContext(new ElementValueContext(_environment, element, FindRootStyle(), style));
        var computedValue = value.Compute(context);
        return context.DependsOnDocument
            ? computedValue.Compute(new ResolvedValueContext(style.EffectiveZoom, null))
            : value;
    }

    // Removes what an earlier engine has left behind. The results are on the nodes of the document,
    // so two engines would replace those of each other.
    public static void PrepareDocument(Document document)
    {
        if (document.HasObserver<StyleInvalidator>())
        {
            throw new InvalidOperationException("The document already has styles.");
        }

        ClearStyles(document);
    }

    public static void ClearStyles(Node node)
    {
        node.RenderingData = null;
        if (node is ContainerNode container)
        {
            ClearDescendants(container);
        }
    }

    private static Element? FindParent(Element element)
    {
        // If a child of a host is not in a slot, it still inherits from the host.
        return element.GetComposedParent() as Element ?? element.ParentElement;
    }

    private ComputedStyle? FindRootStyle()
    {
        return (_document.DocumentElement?.RenderingData as ElementStyle)?.Style;
    }

    private void MarkLabeledFields(Element? previous, Element? current)
    {
        if (previous == current)
        {
            return;
        }

        if (previous is not null)
        {
            _invalidator.MarkForState(previous);
        }

        if (current is not null)
        {
            _invalidator.MarkForState(current);
        }
    }

    // Whether the mouse is at a field that the theme can draw. Fields that do not react always look
    // the same.
    private bool IsDrawnByTheme(PointerTarget? target, Element? labeledField)
    {
        if (!_inputEnabled)
        {
            return false;
        }

        for (Node? node = target?.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is TextFieldElement or ButtonElement or SelectElement or ProgressElement)
            {
                return true;
            }
        }

        return labeledField is not null;
    }

    private void MovePartState(StyleTarget? previous, StyleTarget? current, PartState state)
    {
        if (previous == current)
        {
            return;
        }

        if (previous is { } previousPart)
        {
            ChangePartState(previousPart, state, PartState.None);
        }

        if (current is { } currentPart)
        {
            ChangePartState(currentPart, state, state);
        }
    }

    // A change of a state only has an effect if a selector depends on it. The default style sheet
    // also has rules for the other states.
    private bool HasSelectorFor(PartState states)
    {
        var features = SelectorFeatures.None;
        if (states is PartState.Hovered)
        {
            features = SelectorFeatures.Hover;
        }
        else if (states is PartState.FocusWithin)
        {
            features = SelectorFeatures.Focus;
        }
        else if (states is PartState.Marks)
        {
            features = SelectorFeatures.ScrollMarks;
        }

        return (Features & features) == features;
    }

    private void UpdateStyles(CancellationToken cancellationToken)
    {
        EnsureRules();
        StyledCount = 0;
        if (!_isInFrame)
        {
            _animations.UpdateTime();
        }

        try
        {
            foreach (var root in _invalidator.UnmarkRoots(_document))
            {
                UpdateSubtree(root, false, cancellationToken);
            }

            // The update of an element can include others inside it.
            foreach (var target in _animations.FindOutdated())
            {
                if (target.Element is { IsConnected: true, RenderingData: ElementStyle } && _animations.IsOutdated(target))
                {
                    UpdateSubtree(target.Element, true, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The rest of the elements would keep a wrong style otherwise.
            _invalidator.MarkAll();
            throw;
        }

        _animations.RemoveHidden();
        _animations.AllowsTransitions |= !_isInFrame;
    }

    // Adds the declarations for another position. The result is false if its rule is missing.
    private bool AddPosition(ref List<MatchedBlock> blocks, PositionFallback fallback, PositionFlip flip)
    {
        var tree = fallback.Tree;
        ImmutableArray<CssDeclaration> declarations = [];
        if (fallback.Area is not null)
        {
            declarations = [new CssDeclaration(CssPropertyId.PositionArea, fallback.Area, false)];
        }
        else if (fallback.Name is not null)
        {
            if (_rules!.FindPosition(fallback.Name, ref tree) is not { } rule)
            {
                return false;
            }

            declarations = rule.Declarations;
        }

        blocks = [.. blocks, CreateBlock(declarations, MatchedBlock.PositionLayer, tree)];
        if (!flip.IsNone)
        {
            blocks.Add(CreateBlock(flip.CreateDeclarations(), MatchedBlock.FlipLayer, null));
        }

        return true;
    }

    private static MatchedBlock CreateBlock(ImmutableArray<CssDeclaration> declarations, int layer, ShadowRoot? tree)
    {
        return new MatchedBlock(new StyleBlock(declarations), StyleOrigin.Author, 0, layer, CssSpecificity.Zero, MatchedBlock.NoScope, 0, tree);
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

    private void EnsureRules()
    {
        if (_rules is null)
        {
            _rules = new StyleRules(_document, _parserContext, _mediaEvaluator, ExternalSheets, _userSheet, _parsedSheets, _inputEnabled, _options.MaximumImportDepth);
            _collector = new BlockCollector(_rules, _matcher, _containers, _pictures, _parserContext);
            _collector.ReadLinkColors(_document.Body);

            // This also finds out what the selectors depend on, which decides about the effect of
            // changes.
            _rules.GetIndex(_document);

            // The language can be another one.
            _defaultStyle = StyleBuilder.CreateDefault(_environment, _document);
        }

        if (_cascade is null)
        {
            var environment = _environment;
            var rules = _rules;
            var pageColorScheme = PageColorScheme.Find(_document, _parserContext);
            _cascade = CreateCascade();
            _containers.Start(CreateCascade);

            StyleCascade CreateCascade()
            {
                return new StyleCascade(environment, _parserContext, rules, pageColorScheme, _options, _containers);
            }
        }
    }

    // If only the time of an animation is another one, most elements inside the root keep their
    // style.
    private void UpdateSubtree(Element root, bool isAnimation, CancellationToken cancellationToken)
    {
        var steps = new Stack<UpdateStep>();
        steps.Push(new UpdateStep(root, true));
        while (steps.TryPop(out var step))
        {
            var element = step.Element;
            StyledCount++;
            if (StyledCount % CancellationInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var previousStyle = element.RenderingData as ElementStyle;
            var earlierStyle = _earlierStyles.GetValueOrDefault(element, previousStyle);
            var style = ComputeStyle(element, earlierStyle, true);
            if (_isInFrame && !_containers.IsEmpty)
            {
                _earlierStyles.TryAdd(element, previousStyle);
            }

            var elementChange = previousStyle?.Compare(style) ?? StyleChange.Layout;
            _unreportedChange = StyleChanges.Max(_unreportedChange, elementChange);
            var keepsChildren = isAnimation && element == root && previousStyle is not null && CanKeepChildren(element, previousStyle, style);

            // The old object can still have a finished layout, so an equal style does not replace
            // it. The kind of box also depends on the parent.
            var isUnchanged = step.IsParentUnchanged && elementChange is StyleChange.None;
            if (isUnchanged)
            {
                previousStyle?.CopyFinalStyles(style);
            }
            else
            {
                ElementStyle.InvalidateLayout(element.ParentOrHost);
                element.RenderingData = style;
            }

            if (style.Style.Box.Display.IsNone)
            {
                ClearDescendants(element);
                continue;
            }

            if (keepsChildren)
            {
                style.ChildDependencies = previousStyle!.ChildDependencies;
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
    }

    // Whether the children would get an equal style again, because nothing that they inherit is
    // different.
    private static bool CanKeepChildren(Element element, ElementStyle previousStyle, ElementStyle style)
    {
        if (!previousStyle.Style.HasSameInheritance(style.Style) || !previousStyle.FinalStyle.HasSameInheritance(style.FinalStyle))
        {
            return false;
        }

        if (element is DetailsElement)
        {
            var previousPart = previousStyle.FindPart(null, CssPseudoElement.DetailsContent);
            var part = style.FindPart(null, CssPseudoElement.DetailsContent);
            var hasSameParts = part is not null
                && previousPart?.Style.HasSameInheritance(part.Style) is true
                && previousPart.FinalStyle.HasSameInheritance(part.FinalStyle);
            if (!hasSameParts)
            {
                return false;
            }
        }

        foreach (var child in element.ComposedChildren)
        {
            if (child is Element && child.RenderingData is not ElementStyle { Style.UsesParentValues: false })
            {
                return false;
            }
        }

        return true;
    }

    // Elements that are not displayed get their style only when a caller needs it.
    private static void ClearDescendants(ContainerNode container)
    {
        foreach (var node in container.Descendants)
        {
            node.RenderingData = null;
        }
    }

    // The earlier style belongs to the last frame, and is null if the element is new.
    private ElementStyle ComputeStyle(Element element, ElementStyle? earlierStyle, bool allowsAnimations)
    {
        _containers.Forget(element);
        var parent = FindParent(element)?.RenderingData as ElementStyle;
        var outerPart = FindOuterPart(element, parent);
        var parentStyle = outerPart?.Style ?? parent?.InheritedStyle ?? _defaultStyle;
        var finalParent = parent is null || parent.FinalStyle == parent.Style
            ? parentStyle
            : parent.FinalStyle;
        if (outerPart is not null)
        {
            finalParent = outerPart.FinalStyle;
        }

        var layoutParent = outerPart is { Style.Box.Display.IsContents: false }
            ? outerPart.Style
            : parent?.LayoutStyle ?? _defaultStyle;
        var root = parent is null
            ? null
            : (_document.DocumentElement?.RenderingData as ElementStyle)?.Style;
        _collector!.Collect(element);
        var style = ComputeStyle(element, parentStyle, layoutParent, root);

        // If a color of the parent changes step by step, a transition of the same color here would
        // never catch up with it. So transitions only look at the end of all others.
        var finalStyle = parentStyle == finalParent
            ? style
            : ComputeStyle(element, finalParent, layoutParent, root);
        if (allowsAnimations)
        {
            var wasDisplayed = earlierStyle is { Style.Box.Display.IsNone: false };
            var startStyle = wasDisplayed
                ? earlierStyle?.FinalStyle
                : null;
            if (startStyle is null && _collector.HasStartingStyles && AnimationStore.HasMotion(finalStyle))
            {
                _collector.Collect(element, true);
                startStyle = ComputeStyle(element, finalParent, layoutParent, root);
                _collector.Collect(element);
            }

            var isRepeated = _earlierStyles.ContainsKey(element);
            if (_animations.Update(new StyleTarget(element), style, finalStyle, startStyle, wasDisplayed, isRepeated, _rules!) is { } effects)
            {
                style = ComputeStyle(element, parentStyle, layoutParent, root, effects);
            }
        }

        var layoutStyle = style.Box.Display.IsContents
            ? layoutParent
            : style;

        if (style.Rare.ControlAppearance is not ControlAppearance.None)
        {
            _collector.AddThemeRules(element);
        }

        // The list changes if a part needs the rules in "@starting-style".
        _collector.AddControls(element, _states, style.Direction);
        var hasColumnMarks = _collector.HasColumnMarks;
        var partBlocks = _collector.Parts.ToArray();
        var parts = ImmutableArray.CreateBuilder<PseudoElementStyle>(partBlocks.Length);
        foreach (var part in partBlocks)
        {
            if (part.Owner is null)
            {
                AddPart(part, style, finalStyle, FindPartParent(part.PseudoElement));
            }
        }

        // The group also exists if the document does not define a style for it.
        if (ScrollMarkGroup.Exists(style) && FindPart(parts, CssPseudoElement.ScrollMarkerGroup) is null)
        {
            AddPart(BlockCollector.CreateMarkGroup(), style, finalStyle, FindPartParent(CssPseudoElement.ScrollMarkerGroup));
        }

        foreach (var part in partBlocks)
        {
            if (part.Owner is CssPseudoElement.DetailsContent && FindPart(parts, CssPseudoElement.DetailsContent) is { } contentStyle)
            {
                AddPart(part, contentStyle.Style, contentStyle.FinalStyle, contentStyle.Style);
            }
            else if (part.Owner is CssPseudoElement.Column)
            {
                var columnStyle = FindPart(parts, CssPseudoElement.Column);
                AddPart(
                    part,
                    columnStyle?.Style ?? style,
                    columnStyle?.FinalStyle ?? finalStyle,
                    FindPart(parts, CssPseudoElement.ScrollMarkerGroup)?.Style ?? layoutStyle);
            }
        }

        if (style.Box.Display.IsListItem && FindMarker(partBlocks, null) is null)
        {
            AddPart(BlockCollector.CreateMarker(null), style, finalStyle, layoutStyle);
        }

        // Generated content can also be a list item. Its marker is behind all others in the list.
        for (var i = parts.Count; i >= 1; i--)
        {
            var part = parts[i - 1];
            if (part.PseudoElement is CssPseudoElement.Before or CssPseudoElement.After && part.Style.Box.Display.IsListItem)
            {
                var marker = FindMarker(partBlocks, part.PseudoElement) ?? BlockCollector.CreateMarker(part.PseudoElement);
                AddPart(marker, part.Style, part.FinalStyle, part.Style);
            }
        }

        var isFinal = finalStyle.Compare(style) is StyleChange.None;
        var usedFinalStyle = isFinal
            ? style
            : finalStyle;
        return new ElementStyle(style, layoutStyle, parts.DrainToImmutable(), usedFinalStyle, hasColumnMarks);

        // Scroll buttons and the group of the marks are beside the element, except for those of the
        // page. The marks are in the group of an element around this one.
        ComputedStyle FindPartParent(CssPseudoElement part)
        {
            if (part is CssPseudoElement.ScrollMarker)
            {
                return FindMarkGroupStyle(element) ?? layoutStyle;
            }

            if (root is null || !ScrollControl.IsControl(part))
            {
                return layoutStyle;
            }

            // As in Chrome, the buttons of an element that lacks a box do not become items of a
            // flexbox around it.
            return style.Box.Display.IsContents
                ? style
                : layoutParent;
        }

        void AddPart(PartBlocks part, ComputedStyle partParent, ComputedStyle finalPartParent, ComputedStyle partLayoutParent)
        {
            var partStyle = ComputePartStyle(element, part, partParent, partLayoutParent, root ?? style);
            if (allowsAnimations)
            {
                partStyle = AnimatePart(element, part, partStyle, partParent, finalPartParent, partLayoutParent, root ?? style, earlierStyle);
            }

            parts.Add(partStyle);
        }
    }

    // Everything in a "details" element except for its summary is in the part "::details-content",
    // and inherits from it. The style is that of the parent.
    private static PseudoElementStyle? FindOuterPart(Element element, ElementStyle? parentStyle)
    {
        return parentStyle is not null && FindParent(element) is DetailsElement && element is not HtmlElement { IsDetailsSummary: true }
            ? parentStyle.FindPart(null, CssPseudoElement.DetailsContent)
            : null;
    }

    private static PseudoElementStyle? FindPart(ImmutableArray<PseudoElementStyle>.Builder parts, CssPseudoElement pseudoElement)
    {
        foreach (var part in parts)
        {
            if (part.PseudoElement == pseudoElement && part.Owner is null)
            {
                return part;
            }
        }

        return null;
    }

    // The style of the group with the scroll mark of an element, or null
    private static ComputedStyle? FindMarkGroupStyle(Element element)
    {
        for (var node = element.GetComposedParent(); node is Element ancestor; node = ancestor.GetComposedParent())
        {
            if (ancestor.RenderingData is ElementStyle style && ScrollMarkGroup.Exists(style.Style))
            {
                return style.FindPseudoElement(CssPseudoElement.ScrollMarkerGroup);
            }
        }

        return null;
    }

    private static PartBlocks? FindMarker(PartBlocks[] parts, CssPseudoElement? owner)
    {
        foreach (var part in parts)
        {
            if (part.PseudoElement is CssPseudoElement.Marker && part.Owner == owner)
            {
                return part;
            }
        }

        return null;
    }

    // Applies animations and transitions to a part such as "::before".
    private PseudoElementStyle AnimatePart(
        Element element,
        PartBlocks part,
        PseudoElementStyle partStyle,
        ComputedStyle parent,
        ComputedStyle finalParent,
        ComputedStyle layoutParent,
        ComputedStyle root,
        ElementStyle? earlierStyle)
    {
        var finalStyle = parent == finalParent
            ? partStyle.Style
            : ComputePartStyle(element, part, finalParent, layoutParent, root).Style;
        var earlierPart = earlierStyle is { Style.Box.Display.IsNone: false }
            ? earlierStyle.FindPart(part.Owner, part.PseudoElement, part.Name)
            : null;
        var wasDisplayed = earlierPart is { Style.Box.Display.IsNone: false };
        var startStyle = wasDisplayed
            ? earlierPart?.FinalStyle
            : null;
        if (startStyle is null && AnimationStore.HasMotion(finalStyle))
        {
            _collector!.Collect(element, true);
            _collector.AddControls(element, _states, parent.Direction);
            var startPart = _collector.Parts.Find(other => other.Owner == part.Owner && other.PseudoElement == part.PseudoElement && other.Name == part.Name);
            if (_collector.HasStartingStyles && startPart is not null)
            {
                startStyle = ComputePartStyle(element, startPart, finalParent, layoutParent, root).Style;
            }
        }

        var target = new StyleTarget(element, part.PseudoElement, part.Name, part.Owner);
        var isRepeated = _earlierStyles.ContainsKey(element);
        var effects = _animations.Update(target, partStyle.Style, finalStyle, startStyle, wasDisplayed, isRepeated, _rules!);
        var style = effects is null
            ? partStyle.Style
            : ComputePartStyle(element, part, parent, layoutParent, root, effects).Style;
        return new PseudoElementStyle(part.Owner, part.PseudoElement, part.Name, style, finalStyle);
    }

    private ComputedStyle ComputeStyle(
        Element element,
        ComputedStyle parent,
        ComputedStyle layoutParent,
        ComputedStyle? root,
        AnimationEffects? effects = null)
    {
        var blocks = _collector!.ElementBlocks;
        if (effects is not null)
        {
            var animatedBuilder = _cascade!.Run(blocks, element, null, parent, root, effects);
            StyleAdjuster.Adjust(animatedBuilder, element, layoutParent);
            return new ComputedStyle(animatedBuilder);
        }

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

    private PseudoElementStyle ComputePartStyle(
        Element element,
        PartBlocks part,
        ComputedStyle parent,
        ComputedStyle layoutParent,
        ComputedStyle root,
        AnimationEffects? effects = null)
    {
        // The marks around a quote are in the language of the surrounding text.
        var isQuotationMark = element is QuoteElement && part.PseudoElement is CssPseudoElement.Before or CssPseudoElement.After;
        var isUnique = isQuotationMark || effects is not null;
        if (isUnique || _cache.Find(part.Blocks, null, part.PseudoElement, parent, layoutParent) is not { } style)
        {
            var builder = _cascade!.Run(part.Blocks, element, part.PseudoElement, parent, root, effects);
            StyleAdjuster.AdjustPart(builder, part.PseudoElement, part.Name, element, layoutParent);
            if (isQuotationMark)
            {
                var outerStyle = (FindParent(element)?.RenderingData as ElementStyle)?.Style ?? _defaultStyle;
                builder.ChangeFont().WebkitLocale = outerStyle.Font.WebkitLocale;
            }

            style = new ComputedStyle(builder);
            _dependsOnViewport |= builder.DependsOnViewport;
            if (!isUnique && !builder.DependsOnElement)
            {
                _cache.Add(part.Blocks, null, part.PseudoElement, parent, layoutParent, style);
            }
        }

        return new PseudoElementStyle(part.Owner, part.PseudoElement, part.Name, style);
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
