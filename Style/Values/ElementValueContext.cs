using System;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Anchors;
using HyperText.Style.Containers;
using HyperText.Style.Environment;

namespace HyperText.Style.Values;

// What the values of one element depend on. The font and the line height change while the style is
// created: the size of the font relates to the parent, and all other properties relate to the
// element itself.
internal sealed class ElementValueContext : CssValueContext
{
    private const float PercentagesPerSize = 100;

    private readonly StyleEnvironment _environment;
    private readonly Element? _element;

    // The style of the root element, or null while that one is created.
    private readonly ComputedStyle? _root;

    private bool _isDark;
    private ContainerStates? _containers;
    private bool _isPart;

    // The places of anchors, and the builder with the properties that they depend on, or null
    // outside of the layout
    private AnchorSource? _anchors;
    private StyleBuilder? _builder;

    // The current property, the shadow root with its style sheet, and the change of its value for
    // another position
    private CssPropertyId _property;
    private ShadowRoot? _tree;
    private AnchorFlip? _flip;

    public override bool IsDark => _isDark;

    public FontStyleGroup Font { get; private set; }

    // The zoom that the size of the font contains. That of the parent can be another one.
    private float _fontZoom;

    // The height of a line, and the font that it relates to. The size of the font and the line
    // height itself refer to those of the parent.
    public StyleLength LineHeight { get; private set; }

    private FontStyleGroup _lineHeightFont;
    private float _lineHeightZoom;

    public float Zoom { get; set; }

    // Whether the lines of the element are vertical, which matters for units such as "vb".
    public bool IsVertical { get; set; }

    // Whether all letters are upright in vertical lines. This belongs to the font, because the
    // units of both depend on it.
    public bool HasUprightLetters { get; set; }

    // The size of the font relates to the size that the style sheet defines for the parent. The
    // zoom applies later.
    public bool IsReadingFontSize { get; set; }

    // Whether a value depends on the element itself. Other elements cannot use the same style then.
    public bool DependsOnElement { get; private set; }

    // Whether a value depends on the size of the font. The caller resets this before it computes a
    // value.
    public bool DependsOnFont { get; set; }

    // Whether a value depends on the size of the window.
    public bool DependsOnViewport { get; private set; }

    // Whether a value contains the place or the size of an anchor.
    public bool UsesAnchors { get; private set; }

    // Whether the value of the current property is not valid, because its anchor is missing.
    public bool HasMissingAnchor { get; private set; }

    public override int SiblingIndex
    {
        get
        {
            DependsOnElement = true;
            var index = 1;
            for (var sibling = _element?.PreviousElementSibling; sibling is not null; sibling = sibling.PreviousElementSibling)
            {
                index++;
            }

            return index;
        }
    }

    public override int SiblingCount
    {
        get
        {
            var count = SiblingIndex;
            for (var sibling = _element?.NextElementSibling; sibling is not null; sibling = sibling.NextElementSibling)
            {
                count++;
            }

            return count;
        }
    }

    public ElementValueContext(StyleEnvironment environment, Element? element, ComputedStyle? root, ComputedStyle parent)
    {
        _environment = environment;
        _element = element;
        _root = root;
        _isDark = parent.IsDark;
        Font = parent.Font;
        _fontZoom = parent.EffectiveZoom;
        LineHeight = parent.Text.LineHeight;
        _lineHeightFont = parent.Font;
        _lineHeightZoom = parent.EffectiveZoom;
        Zoom = parent.EffectiveZoom;
        IsVertical = !parent.Direction.IsHorizontal;
        HasUprightLetters = parent.Text.HasUprightLetters;
    }

    public void SetDark(bool isDark)
    {
        _isDark = isDark;
    }

    public override CssColor GetSystemColor(CssValueKeyword keyword)
    {
        return _environment.Colors.GetColor(keyword, _isDark);
    }

    // From now on, units such as "em" relate to the font of the element itself. Its size already
    // contains the zoom.
    public void SetFont(FontStyleGroup font)
    {
        Font = font;
        _fontZoom = Zoom;
    }

    // From now on, the unit "lh" stands for the line height of the element itself.
    public void SetLineHeight(StyleLength height)
    {
        LineHeight = height;
        _lineHeightFont = Font;
        _lineHeightZoom = _fontZoom;
    }

    // For a value that contains an attribute.
    public void UseElement()
    {
        DependsOnElement = true;
    }

    // For a value with a condition that depends on the window.
    public void UseViewport()
    {
        DependsOnViewport = true;
    }

    // Units such as "cqw" relate to the containers around the element. For a part such as
    // "::before", the element itself can be one of them.
    public void UseContainers(ContainerStates containers, bool isPart)
    {
        _containers = containers;
        _isPart = isPart;
    }

    // During the layout, values can contain the places of anchors.
    public void UseAnchors(AnchorSource anchors, StyleBuilder builder)
    {
        _anchors = anchors;
        _builder = builder;
    }

    // Everything that the functions for anchors in the next value depend on. The names belong to
    // the tree with the style sheet.
    public void StartProperty(CssPropertyId property, ShadowRoot? tree, AnchorFlip? flip)
    {
        _property = property;
        _tree = tree;
        _flip = flip;
        HasMissingAnchor = false;
    }

    public override double? FindAnchorLength(CssMathAnchor anchor)
    {
        UsesAnchors = true;
        if (_anchors is null)
        {
            return null;
        }

        CssValueKeyword? side = null;
        var percentage = 0.0;
        if (anchor.Side is CssKeywordValue word)
        {
            side = _flip?.FlipSide(word.Keyword) ?? word.Keyword;
        }
        else if (anchor.Side?.Compute(this) is CssNumericValue number)
        {
            percentage = _flip?.FlipPercentage(number.Number) ?? number.Number;
        }

        return _anchors.FindLength(new AnchorQuery(_property, anchor.IsSize, anchor.Name, _tree, side, (float)percentage), _builder!);
    }

    public override void RejectAnchor()
    {
        HasMissingAnchor = true;
    }

    public override double GetLengthSize(CssUnit unit)
    {
        DependsOnFont |= CssUnits.IsRelative(unit) && unit is < CssUnit.ViewportWidth or > CssUnit.ContainerMaximum;
        const float NoZoom = 1;
        var zoom = IsReadingFontSize
            ? NoZoom
            : Zoom;
        return GetLengthSize(unit, zoom);
    }

    private double GetLengthSize(CssUnit unit, float zoom)
    {
        switch (unit)
        {
            case CssUnit.Em:
            case CssUnit.QuirkyEm:
                // The limits for the size of text do not apply to other sizes.
                return Font.SpecifiedSize * zoom;
            case CssUnit.Ex:
            case CssUnit.Cap:
            case CssUnit.Ch:
            case CssUnit.Ic:
                return ChangeZoom(_environment.Fonts.GetUnitSize(Font, unit, HasUprightLetters), _fontZoom, zoom);
            case CssUnit.Lh:
                return ChangeZoom(GetLineHeight(_lineHeightFont, LineHeight), _lineHeightZoom, zoom);
            case CssUnit.Rem:
                return RootFont.SpecifiedSize * zoom;
            case CssUnit.Rex:
                return ChangeZoom(_environment.Fonts.GetUnitSize(RootFont, CssUnit.Ex, HasUprightRootLetters), RootZoom, zoom);
            case CssUnit.Rcap:
                return ChangeZoom(_environment.Fonts.GetUnitSize(RootFont, CssUnit.Cap, HasUprightRootLetters), RootZoom, zoom);
            case CssUnit.Rch:
                return ChangeZoom(_environment.Fonts.GetUnitSize(RootFont, CssUnit.Ch, HasUprightRootLetters), RootZoom, zoom);
            case CssUnit.Ric:
                return ChangeZoom(_environment.Fonts.GetUnitSize(RootFont, CssUnit.Ic, HasUprightRootLetters), RootZoom, zoom);
            case CssUnit.Rlh:
                return _root is null
                    ? ChangeZoom(GetLineHeight(_lineHeightFont, LineHeight), _lineHeightZoom, zoom)
                    : ChangeZoom(GetLineHeight(_root.Font, _root.Text.LineHeight), RootZoom, zoom);
            case CssUnit.ContainerWidth:
            case CssUnit.ContainerHeight:
            case CssUnit.ContainerInline:
            case CssUnit.ContainerBlock:
            case CssUnit.ContainerMinimum:
            case CssUnit.ContainerMaximum:
                // If the container is missing, the window replaces it.
                DependsOnViewport = true;
                DependsOnElement = true;
                return GetContainerSize(unit) / PercentagesPerSize * zoom;
            case >= CssUnit.ViewportWidth and <= CssUnit.ContainerMaximum:
                DependsOnViewport = true;
                return GetViewportSize(unit) / PercentagesPerSize * zoom;
            default:
                return CssUnits.GetCanonicalFactor(unit) * zoom;
        }
    }

    public override double GetRandomNumber(CssRandomKey key)
    {
        // The number has to stay the same when the style is created again, so it comes from the
        // name.
        var hash = new HashCode();
        hash.Add(key.Name, StringComparer.Ordinal);
        hash.Add(key.GeneratedName, StringComparer.Ordinal);
        if (key.IsElementScoped && _element is not null)
        {
            DependsOnElement = true;
            hash.Add(RuntimeHelpers.GetHashCode(_element));
        }

        return (uint)hash.ToHashCode() / (uint.MaxValue + 1.0);
    }

    public override string? FindUri(CssUrlValue url)
    {
        return _element is null
            ? null
            : StyleUris.Resolve(_element.Document, url);
    }

    // The sizes of letters contain the zoom of the element that they come from.
    private static float ChangeZoom(float size, float oldZoom, float newZoom)
    {
        return oldZoom == newZoom
            ? size
            : size / oldZoom * newZoom;
    }

    private FontStyleGroup RootFont => _root?.Font ?? Font;

    private float RootZoom => _root?.EffectiveZoom ?? _fontZoom;

    private bool HasUprightRootLetters => _root?.Text.HasUprightLetters ?? HasUprightLetters;

    private float GetLineHeight(FontStyleGroup font, StyleLength height)
    {
        return height.Kind switch
        {
            StyleLengthKind.Keyword => _environment.Fonts.GetNormalLineHeight(font),
            StyleLengthKind.Number => height.Number * font.FontSize,
            StyleLengthKind.Pixels or StyleLengthKind.Percentage or StyleLengthKind.Sum or StyleLengthKind.Calculation => height.Resolve(font.FontSize),
            _ => throw new InvalidOperationException("The kind of the length is not defined."),
        };
    }

    private float GetContainerSize(CssUnit unit)
    {
        return unit switch
        {
            CssUnit.ContainerWidth => FindContainerLength(true),
            CssUnit.ContainerHeight => FindContainerLength(false),
            CssUnit.ContainerInline => FindContainerLength(!IsVertical),
            CssUnit.ContainerBlock => FindContainerLength(IsVertical),
            CssUnit.ContainerMinimum => float.Min(FindContainerLength(true), FindContainerLength(false)),
            CssUnit.ContainerMaximum => float.Max(FindContainerLength(true), FindContainerLength(false)),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit does not relate to a container."),
        };
    }

    private float FindContainerLength(bool isWidth)
    {
        var length = _element is null
            ? null
            : _containers?.FindLength(_element, _isPart, isWidth);
        var windowLength = isWidth
            ? _environment.Media.ViewportWidth
            : _environment.Media.ViewportHeight;
        return length ?? windowLength;
    }

    private float GetViewportSize(CssUnit unit)
    {
        var width = _environment.Media.ViewportWidth;
        var height = _environment.Media.ViewportHeight;
        return unit switch
        {
            CssUnit.ViewportWidth or
            CssUnit.SmallViewportWidth or
            CssUnit.LargeViewportWidth or
            CssUnit.DynamicViewportWidth => width,
            CssUnit.ViewportHeight or
            CssUnit.SmallViewportHeight or
            CssUnit.LargeViewportHeight or
            CssUnit.DynamicViewportHeight => height,
            CssUnit.ViewportInline or
            CssUnit.SmallViewportInline or
            CssUnit.LargeViewportInline or
            CssUnit.DynamicViewportInline => IsVertical
                ? height
                : width,
            CssUnit.ViewportBlock or
            CssUnit.SmallViewportBlock or
            CssUnit.LargeViewportBlock or
            CssUnit.DynamicViewportBlock => IsVertical
                ? width
                : height,
            CssUnit.ViewportMinimum or
            CssUnit.SmallViewportMinimum or
            CssUnit.LargeViewportMinimum or
            CssUnit.DynamicViewportMinimum => float.Min(width, height),
            CssUnit.ViewportMaximum or
            CssUnit.SmallViewportMaximum or
            CssUnit.LargeViewportMaximum or
            CssUnit.DynamicViewportMaximum => float.Max(width, height),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit does not relate to the window."),
        };
    }
}
