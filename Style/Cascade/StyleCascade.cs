using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style.Anchors;
using HyperText.Style.Animations;
using HyperText.Style.Containers;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Style.Cascade;

// Finds the declaration that wins for each property of an element, and creates the style from them.
// One object serves many elements, one after the other.
//
// The other files contain custom properties ("Variables"), the functions that need an element
// ("References"), and those of the author ("Functions").
internal sealed partial class StyleCascade
{
    // Other values can depend on these properties, so they are set first.
    private static readonly ImmutableArray<CssPropertyId> FirstProperties =
    [
        CssPropertyId.WritingMode,
        CssPropertyId.TextOrientation,
        CssPropertyId.Direction,
        CssPropertyId.ColorScheme,
        CssPropertyId.Zoom,

        // The size of the font depends on this in formulas.
        CssPropertyId.MathDepth,
    ];

    // Everything that selects the font, because units such as "ex" are different for each font. The
    // size is the last one, because it depends on the family.
    private static readonly ImmutableArray<CssPropertyId> FontProperties =
    [
        CssPropertyId.FontFamily,
        CssPropertyId.FontFeatureSettings,
        CssPropertyId.FontKerning,
        CssPropertyId.FontLanguageOverride,
        CssPropertyId.FontOpticalSizing,
        CssPropertyId.FontSizeAdjust,
        CssPropertyId.FontStretch,
        CssPropertyId.FontStyle,
        CssPropertyId.FontSynthesisSmallCaps,
        CssPropertyId.FontSynthesisStyle,
        CssPropertyId.FontSynthesisWeight,
        CssPropertyId.FontVariantAlternates,
        CssPropertyId.FontVariantCaps,
        CssPropertyId.FontVariantEastAsian,
        CssPropertyId.FontVariantLigatures,
        CssPropertyId.FontVariantNumeric,
        CssPropertyId.FontVariantPosition,
        CssPropertyId.FontVariationSettings,
        CssPropertyId.FontWeight,
        CssPropertyId.TextRendering,
        CssPropertyId.FontSize,
    ];

    private readonly StyleEnvironment _environment;
    private readonly MediaEvaluator _mediaEvaluator;
    private readonly CssParserContext _parserContext;
    private readonly StyleRules _rules;
    private readonly StyleDefinitions _definitions;
    private readonly CssListValue? _pageColorScheme;
    private readonly StyleOptions _options;
    private readonly ContainerStates _containers;

    // The winners by the number of the property. The position is that in the order of the cascade,
    // and starts with 1.
    private readonly CssDeclaration?[] _winners = new CssDeclaration?[(int)CssProperties.FirstShorthand];
    private readonly int[] _positions = new int[(int)CssProperties.FirstShorthand];
    private readonly List<CssPropertyId> _changedProperties = [];
    private int _position;

    // The blocks in the order of the cascade, followed by those with "!important" in their own
    // order.
    private readonly List<CascadeLevel> _levels = [];

    // The state for the current element.
    private StyleBuilder _builder = null!;
    private ComputedStyle _parent = null!;
    private Element? _element;
    private CssPseudoElement? _part;
    private bool _isDirectionKnown;
    private bool _isFontFinished;

    // The document or shadow root with the style sheet of the current value. The names of functions
    // relate to it.
    private ContainerNode? _tree;

    // The style of the element, if it exists already and only a condition is tested, or else null
    private ComputedStyle? _finishedStyle;

    // The trait that a property needs to have an effect. If it is "None", all properties have one.
    private CssPropertyTraits _supportingTrait;

    // The places of anchors and the change of the position, but only during the layout
    private AnchorSource? _anchors;
    private PositionFlip _positionFlip;

    // How the current value changes for this position, or null if it stays the same.
    private AnchorFlip? _valueFlip;

    // The color scheme is that of the page for all elements that do not have one, or null.
    public StyleCascade(
        StyleEnvironment environment,
        CssParserContext parserContext,
        StyleRules rules,
        CssListValue? pageColorScheme,
        StyleOptions options,
        ContainerStates containers)
    {
        _containers = containers;
        _pageColorScheme = pageColorScheme;
        _environment = environment;
        _mediaEvaluator = new MediaEvaluator(environment);
        _parserContext = parserContext;
        _rules = rules;
        _definitions = rules.Definitions;
        _options = options;
    }

    // The blocks are in ascending order. The root is the style of the root element, or null for the
    // root itself. The element is the one that attributes come from. The part is null if the result
    // is for the element itself. The effects are those of animations.
    public StyleBuilder Run(
        List<MatchedBlock> blocks,
        Element element,
        CssPseudoElement? part,
        ComputedStyle parent,
        ComputedStyle? root,
        AnimationEffects? effects = null)
    {
        _effects = effects;
        var builder = Run(blocks, element, part, parent, root, FindSupportingTrait(part));
        _effects = null;
        return builder;
    }

    // The same for a box whose position depends on anchors. The blocks also contain the
    // declarations for another position.
    public StyleBuilder RunPosition(
        List<MatchedBlock> blocks,
        Element element,
        CssPseudoElement? part,
        ComputedStyle parent,
        ComputedStyle? root,
        AnimationEffects? effects,
        AnchorSource anchors,
        PositionFlip flip)
    {
        _anchors = anchors;
        _positionFlip = flip;
        var builder = Run(blocks, element, part, parent, root, effects);
        _anchors = null;
        _positionFlip = default;
        return builder;
    }

    // The same for a printed page, or for a box in its margin.
    public StyleBuilder RunPage(List<MatchedBlock> blocks, Element rootElement, ComputedStyle parent, ComputedStyle root)
    {
        return Run(blocks, rootElement, null, parent, root, CssPropertyTraits.Page);
    }

    private StyleBuilder Run(
        List<MatchedBlock> blocks,
        Element element,
        CssPseudoElement? part,
        ComputedStyle parent,
        ComputedStyle? root,
        CssPropertyTraits supportingTrait)
    {
        _supportingTrait = supportingTrait;
        _part = part;
        _element = element;
        _parent = parent;
        _builder = new StyleBuilder(_environment, element, parent, ComputedStyle.Initial, root, _parserContext.IsQuirksMode);
        _builder.Context.UseContainers(_containers, part is not null);
        if (_anchors is not null)
        {
            _builder.Context.UseAnchors(_anchors, _builder);
        }

        _isDirectionKnown = false;
        _isFontFinished = false;
        Reset();
        AddLevels(blocks);
        SelectWinners();
        ApplyAll(root is null);
        return _builder;
    }

    // Some parts are only text and do not have a box, so they support fewer properties.
    private static CssPropertyTraits FindSupportingTrait(CssPseudoElement? part)
    {
        return part switch
        {
            CssPseudoElement.FirstLetter => CssPropertyTraits.FirstLetter,
            CssPseudoElement.FirstLine => CssPropertyTraits.FirstLine,
            CssPseudoElement.Marker => CssPropertyTraits.Marker,
            CssPseudoElement.Cue => CssPropertyTraits.Cue,
            CssPseudoElement.GrammarError or
            CssPseudoElement.Highlight or
            CssPseudoElement.SearchText or
            CssPseudoElement.Selection or
            CssPseudoElement.SpellingError or
            CssPseudoElement.TargetText => CssPropertyTraits.Highlight,
            _ => CssPropertyTraits.None,
        };
    }

    // The default style sheet can use all properties, for example to align markers.
    private bool IsSupported(CssPropertyId property, int level)
    {
        return _supportingTrait is CssPropertyTraits.None
            || (CssProperties.GetTraits(property) & _supportingTrait) != 0
            || _levels[level].Block.Origin is StyleOrigin.BuiltIn;
    }

    private void Reset()
    {
        foreach (var property in _changedProperties)
        {
            _winners[(int)property] = null;
            _positions[(int)property] = 0;
        }

        _changedProperties.Clear();
        _levels.Clear();
        _position = 0;
        ResetVariables();
    }

    private void AddLevels(List<MatchedBlock> blocks)
    {
        foreach (var block in blocks)
        {
            _levels.Add(new CascadeLevel(block, false));
        }

        var count = _levels.Count;
        foreach (var block in blocks)
        {
            if (block.Block.HasImportant)
            {
                _levels.Add(new CascadeLevel(block, true));
            }
        }

        if (_levels.Count - count > 1)
        {
            _levels.Sort(count, _levels.Count - count, Comparer<CascadeLevel>.Create((left, right) => left.Block.Compare(right.Block, true)));
        }
    }

    // Every later declaration replaces an earlier one.
    private void SelectWinners()
    {
        for (var i = 0; i < _levels.Count; i++)
        {
            foreach (var declaration in _levels[i].Block.Block.Declarations)
            {
                if (declaration.IsImportant != _levels[i].IsImportant)
                {
                    continue;
                }

                _position++;
                if (declaration.CustomName is { } name)
                {
                    _customWinners[name] = new CustomWinner(declaration, i);
                }
                else if (declaration.Property is CssPropertyId.All)
                {
                    SetAll(declaration, i);
                }
                else if (declaration.Property is CssPropertyId.WebkitBorderImage && IsSupported(declaration.Property, i))
                {
                    SetOldBorderImage(declaration, i);
                }
                else if (IsSupported(declaration.Property, i))
                {
                    SetWinner(PropertyAliases.GetTarget(declaration.Property), declaration, i);
                }
            }
        }
    }

    private void SetOldBorderImage(CssDeclaration declaration, int level)
    {
        foreach (var property in PropertyAliases.OldBorderImageTargets)
        {
            SetWinner(property, declaration, level);
        }

        // As in Chromium, every declaration of a width wins over that of the image. Position 0 is
        // below all of them.
        foreach (var property in PropertyAliases.BorderWidths)
        {
            var hasWidth = _winners[(int)property] is { Property: not CssPropertyId.WebkitBorderImage };
            if (!hasWidth && PropertyAliases.FindOldBorderWidth(property, declaration.Value) is not null)
            {
                SetWinner(property, declaration, level);
                _positions[(int)property] = 0;
            }
        }
    }

    private void SetWinner(CssPropertyId property, CssDeclaration declaration, int level)
    {
        var index = (int)property;
        if (_winners[index] is null)
        {
            _changedProperties.Add(property);
        }

        _winners[index] = declaration;
        _positions[index] = _position;
        _winnerLevels[index] = level;
    }

    private void SetAll(CssDeclaration declaration, int level)
    {
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            if ((CssProperties.GetTraits(property) & CssPropertyTraits.NotInAll) == 0 && StyleProperties.HasField(property) && IsSupported(property, level))
            {
                SetWinner(property, declaration, level);
            }
        }
    }

    private void ApplyAll(bool isRoot)
    {
        foreach (var property in FirstProperties)
        {
            Apply(property);
        }

        ReplaceLogicalProperties();
        _builder.FinishWritingMode();
        _builder.FinishColorScheme(_pageColorScheme);
        _builder.FinishZoom();
        foreach (var property in FontProperties)
        {
            Apply(property);
        }

        _builder.FinishFont();
        _isFontFinished = true;
        Apply(CssPropertyId.LineHeight);
        _builder.FinishLineHeight();
        ApplyTextColor(isRoot);
        ApplyVariables();

        // The sides of an anchor relate to its area, and so do the lengths in all other properties.
        Apply(CssPropertyId.PositionAnchor);
        Apply(CssPropertyId.PositionArea);
        var hasDecorationInset = false;
        foreach (var property in _changedProperties)
        {
            if (property is CssPropertyId.TextDecorationInset)
            {
                hasDecorationInset = true;
            }
            else if (!IsEarly(property) && StyleProperties.HasField(property))
            {
                // The others were set above, or stand for another property.
                Apply(property);
            }
        }

        // In an animation, this value can depend on the thickness of the line.
        if (hasDecorationInset)
        {
            Apply(CssPropertyId.TextDecorationInset);
        }

        ApplyRemainingEffects();
        ReplaceOriginPart(CssPropertyId.WebkitPerspectiveOriginX, CssPropertyId.PerspectiveOrigin);
        ReplaceOriginPart(CssPropertyId.WebkitPerspectiveOriginY, CssPropertyId.PerspectiveOrigin);
        ReplaceOriginPart(CssPropertyId.WebkitTransformOriginX, CssPropertyId.TransformOrigin);
        ReplaceOriginPart(CssPropertyId.WebkitTransformOriginY, CssPropertyId.TransformOrigin);
        ReplaceOriginPart(CssPropertyId.WebkitTransformOriginZ, CssPropertyId.TransformOrigin);

        foreach (var level in _levels)
        {
            if (!level.Block.Block.FormulaLengths.IsEmpty)
            {
                _builder.SetFormulaLengths(level.Block.Block.FormulaLengths);
            }
        }

        // Only controls such as buttons need this information.
        _builder.HasAuthorBox = _builder.Rare.Appearance is not CssValueKeyword.None && _changedProperties.Exists(IsAuthorBox);
    }

    // The old properties for a single direction only count if their declaration wins over that of
    // the whole origin.
    private void ReplaceOriginPart(CssPropertyId part, CssPropertyId origin)
    {
        if (_winners[(int)part] is not null && (_winners[(int)origin] is null || _positions[(int)part] > _positions[(int)origin]))
        {
            _builder.ReplaceOriginPart(part);
        }
    }

    // Whether the property is a part of the border or of the background, and has a value from the
    // document.
    private bool IsAuthorBox(CssPropertyId property)
    {
        return property is
            CssPropertyId.BackgroundAttachment or
            CssPropertyId.BackgroundClip or
            CssPropertyId.BackgroundColor or
            CssPropertyId.BackgroundImage or
            CssPropertyId.BackgroundOrigin or
            CssPropertyId.BackgroundPositionX or
            CssPropertyId.BackgroundPositionY or
            CssPropertyId.BackgroundSize or
            CssPropertyId.BorderBottomColor or
            CssPropertyId.BorderBottomLeftRadius or
            CssPropertyId.BorderBottomRightRadius or
            CssPropertyId.BorderBottomStyle or
            CssPropertyId.BorderBottomWidth or
            CssPropertyId.BorderImageOutset or
            CssPropertyId.BorderImageRepeat or
            CssPropertyId.BorderImageSlice or
            CssPropertyId.BorderImageSource or
            CssPropertyId.BorderImageWidth or
            CssPropertyId.BorderLeftColor or
            CssPropertyId.BorderLeftStyle or
            CssPropertyId.BorderLeftWidth or
            CssPropertyId.BorderRightColor or
            CssPropertyId.BorderRightStyle or
            CssPropertyId.BorderRightWidth or
            CssPropertyId.BorderTopColor or
            CssPropertyId.BorderTopLeftRadius or
            CssPropertyId.BorderTopRightRadius or
            CssPropertyId.BorderTopStyle or
            CssPropertyId.BorderTopWidth
            && _levels[_winnerLevels[(int)property]].Block.Origin is StyleOrigin.Author
            && FindOrigin(property) is StyleOrigin.Author;
    }


    private static bool IsEarly(CssPropertyId property)
    {
        return property is CssPropertyId.LineHeight or CssPropertyId.Color or CssPropertyId.PositionAnchor or CssPropertyId.PositionArea
            || FirstProperties.Contains(property)
            || FontProperties.Contains(property);
    }

    private void ApplyTextColor(bool isRoot)
    {
        ApplyDeclaredTextColor(isRoot);
        ApplyEffects(CssPropertyId.Color);
    }

    // The word for the color of all documents can stand for black or white, so the root element has
    // to look at it again.
    private void ApplyDeclaredTextColor(bool isRoot)
    {
        var specifiedValue = FindValue(CssPropertyId.Color, out var origin);
        var isBuiltIn = origin is StyleOrigin.BuiltIn;

        // In old documents, a table has the text color of the body and not that of the elements
        // around it.
        if (_parserContext.IsQuirksMode && _element is TableElement && isBuiltIn)
        {
            var body = _element.Document.Body?.RenderingData as ElementStyle;
            var bodyColor = body is null
                ? CssInitialValues.GetValue(CssPropertyId.Color)
                : new CssColorValue(body.Style.TextColor);
            _builder.SetTextColor(bodyColor);
            return;
        }

        switch (specifiedValue)
        {
            case null when !isRoot:
            case CssKeywordValue { Keyword: CssValueKeyword.Inherit } when !isRoot:
                break;
            case null:
            case CssKeywordValue { Keyword: CssValueKeyword.Inherit or CssValueKeyword.Initial }:
                _builder.SetTextColor(CssInitialValues.GetValue(CssPropertyId.Color));
                break;
            case var value:
                _builder.SetTextColor(value);
                break;
        }
    }

    // A property such as "margin-inline-start" competes with "margin-left" if the text runs from
    // left to right.
    private void ReplaceLogicalProperties()
    {
        _isDirectionKnown = true;
        var count = _changedProperties.Count;
        for (var i = 0; i < count; i++)
        {
            var property = _changedProperties[i];
            if (StyleProperties.HasField(property))
            {
                continue;
            }

            var target = FindPhysicalProperty(property);
            if (_positions[(int)property] > _positions[(int)target])
            {
                var declaration = _winners[(int)property]!;
                if (_winners[(int)target] is null)
                {
                    _changedProperties.Add(target);
                }

                _winners[(int)target] = declaration;
                _positions[(int)target] = _positions[(int)property];
                _winnerLevels[(int)target] = _winnerLevels[(int)property];
            }
        }
    }

    private CssPropertyId FindPhysicalProperty(CssPropertyId property)
    {
        if (StyleProperties.HasField(property) || CssLogicalProperties.FindSide(property) is not { } side)
        {
            return property;
        }

        var direction = new CssWritingDirection(_builder.Text.WritingMode, _builder.Text.Direction is CssValueKeyword.Rtl);
        return CssLogicalProperties.GetProperty(property, direction.Resolve(side));
    }

    private void Apply(CssPropertyId property)
    {
        ApplyDeclaration(property);
        ApplyEffects(property);
    }

    private void ApplyDeclaration(CssPropertyId property)
    {
        var value = FindValue(property, out var origin);

        // The cells of a header are centered, except if the text around them has an alignment
        // already.
        if (property is CssPropertyId.TextAlign
            && origin is StyleOrigin.BuiltIn
            && _part is null
            && _element is { Tag: HtmlTag.Th }
            && _parent.Text.TextAlign is not CssValueKeyword.Start)
        {
            _builder.Inherit(property);
            return;
        }

        switch (value)
        {
            case null:
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.Inherit }:
                _builder.Inherit(property);
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.Initial }:
                _builder.Reset(property);
                break;
            default:
                SetValue(property, value);
                break;
        }

        if (property is CssPropertyId.AnimationName)
        {
            // The name belongs to the style sheet, and not to the element.
            _builder.AnimationTree = _tree;
        }
    }

    private void SetValue(CssPropertyId property, CssValue value)
    {
        var context = _builder.Context;
        var tree = _tree as ShadowRoot;
        context.StartProperty(property, tree, _valueFlip);
        _builder.Set(property, value);
        if (context.HasMissingAnchor)
        {
            _builder.Reset(property);
        }

        if (AnchorTrees.HasNames(property) && (tree is not null || _builder.AnchorTrees != AnchorTrees.None))
        {
            _builder.AnchorTrees = _builder.AnchorTrees.Change(property, tree);
        }
    }

    // The value of the winner, which can be the word "inherit" or "initial". The result is null if
    // the property keeps the value that it had before the cascade. The caller also learns where the
    // decision comes from. The origin is null if all declarations are gone.
    private CssValue? FindValue(CssPropertyId property, out StyleOrigin? origin)
    {
        _valueFlip = null;
        return FindValue(property, _winners[(int)property], _winnerLevels[(int)property], out origin);
    }

    // A word such as "revert" can choose a declaration of the default style sheet.
    private StyleOrigin? FindOrigin(CssPropertyId property)
    {
        FindValue(property, out var origin);
        return origin;
    }

    // The value in the first position of a box, from the property that this change of the position
    // uses for another one
    private CssValue FindFlippedValue(FlippedValue flippedValue, int level)
    {
        var source = FindPhysicalProperty(flippedValue.Source);
        var declaration = FindLowerDeclaration(CssValueKeyword.RevertLayer, ref level, candidate => Affects(candidate, source));
        var flip = new AnchorFlip(_positionFlip, source, _anchors!.ContainerDirection);
        var value = FindValue(source, declaration, level, out _);
        _valueFlip = flip;
        return value is null
            ? CssKeywordValue.Create(CssValueKeyword.Initial)
            : flip.Flip(value);
    }

    private CssValue? FindValue(CssPropertyId property, CssDeclaration? declaration, int level, out StyleOrigin? origin)
    {
        while (declaration is not null)
        {
            _tree = _levels[level].Block.Tree;
            var value = declaration.Value is FlippedValue flippedValue
                ? FindFlippedValue(flippedValue, level)
                : Substitute(declaration, property);
            var keyword = (value as CssKeywordValue)?.Keyword;
            switch (keyword)
            {
                case CssValueKeyword.Unset:
                    origin = _levels[level].Block.Origin;
                    return null;
                case CssValueKeyword.Revert:
                case CssValueKeyword.RevertLayer:
                case CssValueKeyword.RevertRule:
                    declaration = FindLowerDeclaration(property, keyword.Value, ref level);
                    break;
                default:
                    origin = _levels[level].Block.Origin;
                    return value;
            }
        }

        origin = null;
        return null;
    }

    // The declarations of the document that won in the last run, optionally with attributes such as
    // "bgcolor". Variables are replaced, and properties for the start or the end of a line are
    // those for a side. Implicit declarations are not necessary.
    public List<CssDeclaration> FindDocumentDeclarations(bool includesAttributes)
    {
        var declarations = new List<CssDeclaration>();
        foreach (var property in _changedProperties)
        {
            // The property for the side is in the list as well.
            if (FindPhysicalProperty(property) != property)
            {
                continue;
            }

            // Nothing is left after a word such as "revert" if the default style sheet does not
            // define the property.
            var value = FindValue(property, out var origin);
            origin ??= _levels[_winnerLevels[(int)property]].Block.Origin;
            if (origin is not StyleOrigin.Author && !(includesAttributes && origin is StyleOrigin.LegacyAttribute))
            {
                continue;
            }

            if (value is null)
            {
                if (HasDefaultValue(property))
                {
                    declarations.Add(new CssDeclaration(property, CssKeywordValue.Create(CssValueKeyword.Unset), false));
                }

                continue;
            }

            // A shorthand such as "font" also sets many properties to their usual value, which most
            // elements have anyway.
            var initialValue = CssInitialValues.FindValue(property) ?? CssKeywordValue.Create(CssValueKeyword.Initial);
            var isInitial = value is CssKeywordValue { Keyword: CssValueKeyword.Initial } || value.ToString() == initialValue.ToString();
            var declaration = isInitial && IsUsuallyInitial(property)
                ? new CssDeclaration(property, initialValue, false, isImplicit: true)
                : new CssDeclaration(property, value, false);
            declarations.Add(declaration);
        }

        foreach (var property in CssDeclarationWriter.PropertiesInShorthands)
        {
            if (_winners[(int)property] is null && IsUsuallyInitial(property))
            {
                declarations.Add(new CssDeclaration(property, CssInitialValues.GetValue(property), false, isImplicit: true));
            }
        }

        declarations.Sort((first, second) => first.Property.CompareTo(second.Property));
        return declarations;
    }

    // Whether a style sheet of the document or the attribute "style" defines the property, even if
    // this is only its usual value.
    public bool IsDefinedByDocument(CssPropertyId property)
    {
        return _winners[(int)property] is not null && _levels[_winnerLevels[(int)property]].Block.Origin is StyleOrigin.Author;
    }

    // Whether the property has its initial value if the document does not define one.
    private bool IsUsuallyInitial(CssPropertyId property)
    {
        if (HasDefaultValue(property))
        {
            return false;
        }

        var isInherited = (CssProperties.GetTraits(property) & CssPropertyTraits.Inherited) != 0;
        return !isInherited
            || !StyleProperties.HasField(property)
            || CssValue.AreEqual(_parent.GetResolvedValue(property), ComputedStyle.Initial.GetResolvedValue(property));
    }

    // Whether the default style sheet, the user or an old attribute defines the property for the
    // element.
    private bool HasDefaultValue(CssPropertyId property)
    {
        foreach (var level in _levels)
        {
            if (level.Block.Origin is StyleOrigin.Author)
            {
                continue;
            }

            foreach (var declaration in level.Block.Block.Declarations)
            {
                if (Affects(declaration, property))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool Affects(CssDeclaration declaration, CssPropertyId property)
    {
        if (declaration.CustomName is not null)
        {
            return false;
        }

        if (declaration.Property is CssPropertyId.All)
        {
            return (CssProperties.GetTraits(property) & CssPropertyTraits.NotInAll) == 0;
        }

        return PropertyAliases.HasTarget(declaration.Property, property)
            || (_isDirectionKnown && FindPhysicalProperty(PropertyAliases.GetTarget(declaration.Property)) == property);
    }

    // This is a method of its own because a lambda needs memory, and nearly all properties of all
    // elements are values of their own.
    private CssDeclaration? FindLowerDeclaration(CssPropertyId property, CssValueKeyword keyword, ref int level)
    {
        return FindLowerDeclaration(keyword, ref level, candidate => Affects(candidate, property));
    }

    // Finds the declaration that wins if some of the others do not count: those of the same rule,
    // layer or origin.
    private CssDeclaration? FindLowerDeclaration(CssValueKeyword keyword, ref int level, Func<CssDeclaration, bool> affects)
    {
        var current = _levels[level];
        while (level >= 1)
        {
            level--;
            var candidate = _levels[level];
            if (!candidate.IsBelow(current, keyword))
            {
                continue;
            }

            var declarations = candidate.Block.Block.Declarations;
            for (var i = declarations.Length; i >= 1; i--)
            {
                if (declarations[i - 1].IsImportant == candidate.IsImportant && affects(declarations[i - 1]))
                {
                    return declarations[i - 1];
                }
            }
        }

        return null;
    }
}
