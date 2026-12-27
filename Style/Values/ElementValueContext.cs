using System;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Math;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Style.Environment;

namespace Std.Html.Style.Values;

// What the values of one element depend on. The font and the line height change while the style is created: the size of the
// font relates to the parent, and all other properties relate to the element itself.
internal sealed class ElementValueContext : CssValueContext
{
    private const float PercentagesPerSize = 100;

    private readonly StyleEnvironment _environment;
    private readonly Element? _element;

    // The style of the root element, or null while that one is created.
    private readonly ComputedStyle? _root;

    private readonly float _parentZoom;
    private bool _isDark;

    public override bool IsDark => _isDark;

    public FontStyleGroup Font { get; set; }

    public StyleLength LineHeight { get; set; }

    public float Zoom { get; set; }

    // The size of the font relates to the size that the style sheet defines for the parent. The zoom applies later.
    public bool IsReadingFontSize { get; set; }

    // Whether a value depends on the element itself. Other elements cannot use the same style then.
    public bool DependsOnElement { get; private set; }

    // Whether a value depends on the size of the font. The caller resets this before it computes a value.
    public bool DependsOnFont { get; set; }

    // Whether a value depends on the size of the window.
    public bool DependsOnViewport { get; private set; }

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
        _parentZoom = parent.EffectiveZoom;
        _isDark = parent.IsDark;
        Font = parent.Font;
        LineHeight = parent.Text.LineHeight;
        Zoom = parent.EffectiveZoom;
    }

    public void SetDark(bool isDark)
    {
        _isDark = isDark;
    }

    public override CssColor GetSystemColor(CssValueKeyword keyword)
    {
        return _environment.Colors.GetColor(keyword, _isDark);
    }

    // For a value that contains an attribute.
    public void UseElement()
    {
        DependsOnElement = true;
    }

    public override double GetLengthSize(CssUnit unit)
    {
        DependsOnFont |= CssUnits.IsRelative(unit) && unit is < CssUnit.ViewportWidth or > CssUnit.ContainerMaximum;
        if (!IsReadingFontSize)
        {
            return GetLengthSize(unit, Zoom);
        }

        // The computed sizes of the parent and of the root contain their zoom.
        const float NoZoom = 1;
        return unit switch
        {
            CssUnit.Em or CssUnit.QuirkyEm => Font.SpecifiedSize,
            CssUnit.Rem => RootFont.SpecifiedSize,
            CssUnit.Ex or CssUnit.Cap or CssUnit.Ch or CssUnit.Ic or CssUnit.Lh => GetLengthSize(unit, NoZoom) / _parentZoom,
            CssUnit.Rex or CssUnit.Rcap or CssUnit.Rch or CssUnit.Ric or CssUnit.Rlh => GetLengthSize(unit, NoZoom) / (_root?.EffectiveZoom ?? NoZoom),
            _ => GetLengthSize(unit, NoZoom),
        };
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
                return _environment.Fonts.GetUnitSize(Font, unit);
            case CssUnit.Lh:
                return GetLineHeight(Font, LineHeight);
            case CssUnit.Rem:
                return RootFont.SpecifiedSize * zoom;
            case CssUnit.Rex:
                return _environment.Fonts.GetUnitSize(RootFont, CssUnit.Ex);
            case CssUnit.Rcap:
                return _environment.Fonts.GetUnitSize(RootFont, CssUnit.Cap);
            case CssUnit.Rch:
                return _environment.Fonts.GetUnitSize(RootFont, CssUnit.Ch);
            case CssUnit.Ric:
                return _environment.Fonts.GetUnitSize(RootFont, CssUnit.Ic);
            case CssUnit.Rlh:
                return GetLineHeight(RootFont, _root?.Text.LineHeight ?? LineHeight);
            case >= CssUnit.ViewportWidth and <= CssUnit.ContainerMaximum:
                DependsOnViewport = true;
                return GetViewportSize(unit) / PercentagesPerSize * zoom;
            default:
                return CssUnits.GetCanonicalFactor(unit) * zoom;
        }
    }

    public override double GetRandomNumber(CssRandomKey key)
    {
        // The number has to stay the same when the style is created again, so it comes from the name.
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

    public override string? FindAddress(CssUrlValue url)
    {
        return _element is null
            ? null
            : StyleAddresses.Resolve(_element.Document, url);
    }

    private FontStyleGroup RootFont => _root?.Font ?? Font;

    private float GetLineHeight(FontStyleGroup font, StyleLength height)
    {
        return height.Kind switch
        {
            StyleLengthKind.Keyword => _environment.Fonts.GetNormalLineHeight(font),
            StyleLengthKind.Number => height.Number * font.FontSize,
            _ => height.Resolve(font.FontSize),
        };
    }

    // Outside of a container with a known size, the units for containers relate to the window.
    private float GetViewportSize(CssUnit unit)
    {
        var width = _environment.Media.Width;
        var height = _environment.Media.Height;
        return unit switch
        {
            CssUnit.ViewportWidth or
            CssUnit.ViewportInline or
            CssUnit.SmallViewportWidth or
            CssUnit.SmallViewportInline or
            CssUnit.LargeViewportWidth or
            CssUnit.LargeViewportInline or
            CssUnit.DynamicViewportWidth or
            CssUnit.DynamicViewportInline or
            CssUnit.ContainerWidth or
            CssUnit.ContainerInline => width,
            CssUnit.ViewportHeight or
            CssUnit.ViewportBlock or
            CssUnit.SmallViewportHeight or
            CssUnit.SmallViewportBlock or
            CssUnit.LargeViewportHeight or
            CssUnit.LargeViewportBlock or
            CssUnit.DynamicViewportHeight or
            CssUnit.DynamicViewportBlock or
            CssUnit.ContainerHeight or
            CssUnit.ContainerBlock => height,
            CssUnit.ViewportMinimum or
            CssUnit.SmallViewportMinimum or
            CssUnit.LargeViewportMinimum or
            CssUnit.DynamicViewportMinimum or
            CssUnit.ContainerMinimum => float.Min(width, height),
            CssUnit.ViewportMaximum or
            CssUnit.SmallViewportMaximum or
            CssUnit.LargeViewportMaximum or
            CssUnit.DynamicViewportMaximum or
            CssUnit.ContainerMaximum => float.Max(width, height),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit does not relate to the window."),
        };
    }
}
