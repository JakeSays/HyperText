using System;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Math;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Style.Anchors;
using Std.Html.Style.CustomProperties;
using Std.Html.Style.Environment;
using Std.Html.Style.Formulas;
using Std.Html.Style.Rules;
using Std.Html.Style.Values;

namespace Std.Html.Style;

// Creates the style of one element. The caller sets the properties in a certain order: first those that others depend on,
// such as the font, and then all others.
internal sealed partial class StyleBuilder
{
    // Larger fonts can break the programs that draw them. This limit is the same as in browsers.
    private const float MaximumFontSize = 10_000;

    // Text that depends on the settings of the user does not become smaller than this.
    private const float MinimumRelativeFontSize = 6;

    private const float ThinWidth = 1;
    private const float MediumWidth = 3;
    private const float ThickWidth = 5;
    private const float NormalWeight = 400;
    private const float BoldWeight = 700;
    private const float FullPercentage = 100;

    // Larger or smaller factors would result in sizes outside of the range of numbers.
    private const float MinimumZoom = 1e-6f;
    private const float MaximumZoom = 1e6f;

    // The initial value of these properties is a length, which "zoom" changes.
    private static readonly ImmutableArray<CssPropertyId> InitialLengths =
    [
        CssPropertyId.BorderTopWidth,
        CssPropertyId.BorderRightWidth,
        CssPropertyId.BorderBottomWidth,
        CssPropertyId.BorderLeftWidth,
        CssPropertyId.OutlineWidth,
        CssPropertyId.ColumnRuleWidth,
        CssPropertyId.RowRuleWidth,
    ];

    // Descendants inherit lengths from these properties.
    private static readonly ImmutableArray<CssPropertyId> InheritedLengths =
    [
        CssPropertyId.LetterSpacing,
        CssPropertyId.LineHeight,
        CssPropertyId.StrokeDasharray,
        CssPropertyId.StrokeDashoffset,
        CssPropertyId.StrokeWidth,
        CssPropertyId.TextIndent,
        CssPropertyId.TextShadow,
        CssPropertyId.TextUnderlineOffset,
        CssPropertyId.WebkitBorderHorizontalSpacing,
        CssPropertyId.WebkitBorderVerticalSpacing,
        CssPropertyId.WebkitTextStrokeWidth,
        CssPropertyId.WordSpacing,
    ];

    private readonly StyleEnvironment _environment;
    private readonly ComputedStyle _parent;
    private readonly ComputedStyle _initial;
    private readonly ElementValueContext _context;
    private readonly bool _isQuirksMode;

    // What the values of this element depend on, as far as the properties are set already.
    public ElementValueContext Context => _context;

    public CustomPropertyValues CustomProperties { get; set; }

    // Whether the document itself defines a border or a background for the element.
    public bool HasAuthorBox { get; set; }

    // Whether the element is a part of ruby text.
    public bool IsInRuby { get; set; }

    // The document or shadow root with the declaration of "animation-name", or null for the style sheet of the host
    public ContainerNode? AnimationTree { get; set; }

    // Where the names of anchors come from
    public AnchorTrees AnchorTrees { get; set; }

    // The lengths from the attributes of an element in a formula, or null if it does not have any
    public FormulaSizes? FormulaSizes { get; private set; }

    // Whether a declaration contains the place or the size of an anchor.
    public bool UsesAnchors => _context.UsesAnchors || _initial.UsesAnchors;

    // Whether a declaration such as "border: inherit" uses a value that is not inherited otherwise.
    public bool UsesParentValues { get; private set; }

    public float EffectiveZoom => _context.Zoom;

    public CssColor TextColor => Text.Color.Resolve(default);

    public bool IsDark => _context.IsDark;

    public bool DependsOnElement => _context.DependsOnElement;

    public bool DependsOnViewport => _context.DependsOnViewport;

    // The root is the style of the root element, or null for the root itself.
    public StyleBuilder(StyleEnvironment environment, Element? element, ComputedStyle parent, ComputedStyle initial, ComputedStyle? root, bool isQuirksMode)
    {
        _environment = environment;
        _parent = parent;
        _initial = initial;
        _isQuirksMode = isQuirksMode;
        _context = new ElementValueContext(environment, element, root, parent);
        CustomProperties = parent.CustomProperties;

        // A changed copy of a style still refers to the same anchors.
        AnchorTrees = initial.AnchorTrees;
        FormulaSizes = initial.FormulaSizes;
        ShareGroups(parent, initial);
    }

    // This has to follow after the font, because most of the lengths depend on it.
    public void SetFormulaLengths(ImmutableArray<FormulaLength> lengths)
    {
        FormulaSizes = new FormulaSizes(lengths, ToLength);
    }

    // Creates the style with the initial value of every property.
    public static ComputedStyle CreateInitial()
    {
        var blank = ComputedStyle.CreateBlank();
        var builder = new StyleBuilder(new StyleEnvironment(), null, blank, blank, null, false);
        builder.SetInitialFont(builder._environment.FontSize);
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            // The font already has its size. Its family depends on the user, and the word "initial" stands for it, because "serif" is another
            // setting. The remaining properties do not have a field of their own.
            var isKnown = property is CssPropertyId.FontSize or CssPropertyId.FontFamily || !StyleProperties.HasField(property);
            if (!isKnown && CssInitialValues.FindValue(property) is { } value)
            {
                builder.SetValue(property, value);
            }
        }

        // The word "legacy" is the initial value in the standard, although browsers report "normal".
        builder.ChangeFlex().JustifyItems = CssKeywordValue.Create(CssValueKeyword.Legacy);
        return new ComputedStyle(builder);
    }

    // Creates the style that the root element inherits. The user can choose the size of the font, and the zoom of the page.
    public static ComputedStyle CreateDefault(StyleEnvironment environment, Document document)
    {
        var builder = new StyleBuilder(environment, null, ComputedStyle.Initial, ComputedStyle.Initial, null, false);
        builder._context.Zoom = environment.Zoom;
        if (environment.FontSize != builder.Font.FontSize || environment.Zoom != builder._initial.EffectiveZoom)
        {
            builder.SetInitialFont(environment.FontSize);
        }

        if (DocumentLanguage.Find(document) is { Length: > 0 } language)
        {
            builder.ChangeFont().WebkitLocale = new CssStringValue(language);
        }

        if (document.IsVisuallyOrdered)
        {
            builder.ChangeUser().WebkitRtlOrdering = CssValueKeyword.Visual;
        }

        builder.ScaleLengths();
        return new ComputedStyle(builder);
    }

    // The value is that of a style sheet. A word such as "inherit" is not possible here.
    public void Set(CssPropertyId property, CssValue value)
    {
        if (value is CssSystemFontValue systemFont)
        {
            SetSystemFont(property, systemFont.Font);
            return;
        }

        SetValue(property, value);
        SetQuirkyMargin(property, value is CssNumericValue { Unit: CssUnit.QuirkyEm });
        if (value is CssKeywordValue { Keyword: CssValueKeyword.WebkitMatchParent })
        {
            MatchParentAlignment();
        }
    }

    public void Inherit(CssPropertyId property)
    {
        UsesParentValues |= (CssProperties.GetTraits(property) & CssPropertyTraits.Inherited) == 0;
        CopyFrom(property, _parent);
    }

    public void Reset(CssPropertyId property)
    {
        CopyFrom(property, _initial);
    }

    // Sets a value from the end of a cascade, for example one between two others. Its lengths are pixels of the screen, which already contain the zoom.
    public void SetComputed(CssPropertyId property, CssValue value)
    {
        const float NoZoom = 1;
        var zoom = _context.Zoom;
        _context.Zoom = NoZoom;
        switch (property)
        {
            case CssPropertyId.FontSize:
                // In contrast to all others, this one is the size before the zoom.
                var font = ChangeFont();
                font.SpecifiedSize = float.Max(0, ToPixels(value));
                font.SizeIndex = null;
                font.IsAbsoluteSize = true;
                break;
            case CssPropertyId.Color:
                SetTextColor(value);
                break;
            default:
                SetValue(property, value);
                break;
        }

        _context.Zoom = zoom;
    }

    // The opposite: the value of a property as it is now.
    public CssValue GetComputed(CssPropertyId property)
    {
        return new ComputedStyle(this).GetAnimatedValue(property);
    }

    // All properties of the font are set now. The others can relate to its size.
    public void FinishFont()
    {
        var specifiedSize = float.Min(FindSpecifiedSize(), MaximumFontSize);
        if (specifiedSize != Font.SpecifiedSize)
        {
            ChangeFont().SpecifiedSize = specifiedSize;
        }

        var minimum = Font.IsAbsoluteSize
            ? 0
            : MinimumRelativeFontSize;
        var size = specifiedSize == 0
            ? 0
            : float.Min(float.Max(specifiedSize, minimum) * EffectiveZoom, MaximumFontSize);
        if (size != Font.FontSize)
        {
            ChangeFont().FontSize = size;
        }

        _context.SetFont(Font);
        _context.HasUprightLetters = Text.HasUprightLetters;
    }

    public void FinishLineHeight()
    {
        _context.SetLineHeight(Text.LineHeight);
    }

    public void FinishWritingMode()
    {
        _context.IsVertical = Text.WritingMode is not CssValueKeyword.HorizontalTb;
    }

    // Selects the light or the dark variant of colors. The element lists the variants that it supports, or relies on those of the page.
    public void FinishColorScheme(CssListValue? pageColorScheme)
    {
        var supportsLight = false;
        var supportsDark = false;
        foreach (var value in (User.ColorScheme as CssListValue ?? pageColorScheme)?.Values ?? [])
        {
            supportsLight |= value is CssKeywordValue { Keyword: CssValueKeyword.Light };
            supportsDark |= value is CssKeywordValue { Keyword: CssValueKeyword.Dark };
        }

        _context.SetDark(supportsDark && (_environment.Media.IsDark || !supportsLight));
    }

    public void FinishZoom()
    {
        _context.Zoom = float.Clamp(_parent.EffectiveZoom * Box.Zoom, MinimumZoom, MaximumZoom);
        ScaleLengths();
    }

    // The lengths that are still the initial or inherited ones have to fit to the zoom as well.
    private void ScaleLengths()
    {
        if (EffectiveZoom != _initial.EffectiveZoom)
        {
            foreach (var property in InitialLengths)
            {
                Reset(property);
            }
        }

        if (EffectiveZoom != _parent.EffectiveZoom)
        {
            foreach (var property in InheritedLengths)
            {
                Inherit(property);
            }
        }
    }

    private void SetQuirkyMargin(CssPropertyId property, bool isQuirky)
    {
        switch (property)
        {
            case CssPropertyId.MarginTop when Edge.HasQuirkyMarginTop != isQuirky:
                ChangeEdge().HasQuirkyMarginTop = isQuirky;
                break;
            case CssPropertyId.MarginRight when Edge.HasQuirkyMarginRight != isQuirky:
                ChangeEdge().HasQuirkyMarginRight = isQuirky;
                break;
            case CssPropertyId.MarginBottom when Edge.HasQuirkyMarginBottom != isQuirky:
                ChangeEdge().HasQuirkyMarginBottom = isQuirky;
                break;
            case CssPropertyId.MarginLeft when Edge.HasQuirkyMarginLeft != isQuirky:
                ChangeEdge().HasQuirkyMarginLeft = isQuirky;
                break;
        }
    }

    // The words "start" and "end" stand for another side if the element has another direction than its parent.
    private void MatchParentAlignment()
    {
        var isRightToLeft = _parent.Text.Direction is CssValueKeyword.Rtl;
        ChangeText().TextAlign = _parent.Text.TextAlign switch
        {
            CssValueKeyword.Start or CssValueKeyword.WebkitAuto => isRightToLeft
                ? CssValueKeyword.Right
                : CssValueKeyword.Left,
            CssValueKeyword.End => isRightToLeft
                ? CssValueKeyword.Left
                : CssValueKeyword.Right,
            var alignment => alignment,
        };
    }

    private void SetInitialFont(float size)
    {
        var font = ChangeFont();
        font.SpecifiedSize = size;
        font.FontSize = size * EffectiveZoom;
        font.SizeIndex = FontSizes.MediumIndex;
        font.IsAbsoluteSize = false;
        _context.SetFont(font);
    }

    // Menus, controls such as buttons, and dialogs can have different fonts.
    private void SetSystemFont(CssPropertyId property, CssValueKeyword name)
    {
        switch (property)
        {
            case CssPropertyId.FontSize:
                var font = ChangeFont();
                font.SpecifiedSize = name switch
                {
                    CssValueKeyword.WebkitMiniControl or CssValueKeyword.WebkitSmallControl or CssValueKeyword.WebkitControl => _environment.ControlFontSize,
                    CssValueKeyword.Menu or CssValueKeyword.SmallCaption or CssValueKeyword.StatusBar => _environment.MenuFontSize,
                    CssValueKeyword.Caption or CssValueKeyword.Icon or CssValueKeyword.MessageBox => _environment.FontSize,
                    _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The name does not stand for a font of the system."),
                };
                font.SizeIndex = null;
                font.IsAbsoluteSize = true;
                break;
            case CssPropertyId.FontFamily:
                var family = name switch
                {
                    CssValueKeyword.WebkitMiniControl or CssValueKeyword.WebkitSmallControl or CssValueKeyword.WebkitControl => _environment.ControlFontFamily,
                    CssValueKeyword.Menu or CssValueKeyword.SmallCaption or CssValueKeyword.StatusBar => _environment.MenuFontFamily,
                    CssValueKeyword.Caption or CssValueKeyword.Icon or CssValueKeyword.MessageBox => StyleEnvironment.DialogFontFamily,
                    _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The name does not stand for a font of the system."),
                };
                ChangeFont().FontFamily = new CssListValue(CssListSeparator.Comma, [new CssFontFamilyValue(family)]);
                break;
            default:
                Reset(property);
                break;
        }
    }

    private void CopyFrom(CssPropertyId property, ComputedStyle source)
    {
        if (source.EffectiveZoom != EffectiveZoom && property is not CssPropertyId.FontSize)
        {
            // A length in the value has to become larger or smaller together with the element. Only lengths change here.
            var value = source.GetValue(property);
            var factor = source.EffectiveZoom / EffectiveZoom;
            if (value.Compute(new ResolvedValueContext(factor, null)) != value)
            {
                SetValue(property, value.Compute(new ResolvedValueContext(source.EffectiveZoom, null)));
                return;
            }
        }

        CopyValue(property, source);
        if (property is CssPropertyId.FontSize)
        {
            var font = ChangeFont();
            font.SpecifiedSize = source.Font.SpecifiedSize;
            font.SizeIndex = source.Font.SizeIndex;
            font.IsAbsoluteSize = source.Font.IsAbsoluteSize;
        }
    }

    // The font "monospace" has a smaller size. A text that switches to or from it changes its size, unless the document defines
    // a number of pixels.
    private float FindSpecifiedSize()
    {
        if (Font.IsAbsoluteSize || Font.IsMonospace == _parent.Font.IsMonospace)
        {
            return Font.SpecifiedSize;
        }

        if (Font.SizeIndex is { } index)
        {
            return GetTableSize(index);
        }

        var factor = _environment.MonospaceFontSize / _environment.FontSize;
        return Font.IsMonospace
            ? Font.SpecifiedSize * factor
            : Font.SpecifiedSize / factor;
    }

    private float GetTableSize(int index)
    {
        var medium = Font.IsMonospace
            ? _environment.MonospaceFontSize
            : _environment.FontSize;
        return FontSizes.GetSize(index, medium, _isQuirksMode);
    }

    // The size also depends on the family, so the method that finishes the font computes it.
    private float ToFontSize(CssValue value)
    {
        var font = ChangeFont();
        var parentFont = _parent.Font;
        if (value is CssKeywordValue { Keyword: var keyword })
        {
            font.SizeIndex = FontSizes.FindIndex(keyword);
            if (font.SizeIndex is { } index)
            {
                font.IsAbsoluteSize = false;
                font.SpecifiedSize = GetTableSize(index);
                return font.FontSize;
            }

            font.IsAbsoluteSize = parentFont.IsAbsoluteSize;
            font.SpecifiedSize = keyword switch
            {
                CssValueKeyword.Larger => FontSizes.Enlarge(parentFont.SpecifiedSize),
                CssValueKeyword.Smaller => FontSizes.Reduce(parentFont.SpecifiedSize),
                CssValueKeyword.Math => parentFont.SpecifiedSize * FindScriptFactor(),
                _ => throw new InvalidOperationException($"The value '{value}' is not a font size."),
            };
            return font.FontSize;
        }

        _context.IsReadingFontSize = true;
        var length = ToLength(value);
        _context.IsReadingFontSize = false;
        var isRelative = value is
            CssMathValue { Category: CssMathCategory.Percentage } or
            CssNumericValue
            {
                Unit: CssUnit.Em or CssUnit.QuirkyEm or CssUnit.Percentage or CssUnit.Ex or CssUnit.Ch or CssUnit.Cap or CssUnit.Ic or CssUnit.Lh,
            };
        font.SizeIndex = null;
        font.IsAbsoluteSize = !isRelative || parentFont.IsAbsoluteSize;
        font.SpecifiedSize = float.Max(0, length.Resolve(parentFont.SpecifiedSize));
        return font.FontSize;
    }

    // Indices and exponents in a formula are smaller than the text around them.
    private float FindScriptFactor()
    {
        var parentDepth = _parent.User.MathDepth;
        var depth = User.MathDepth;
        return depth == parentDepth
            ? 1
            : ScriptScale.FindFactor(_environment.Fonts.FindScriptScale(_parent.Font), parentDepth, depth);
    }

    private CssValue ToValue(CssValue value)
    {
        return value.Compute(_context);
    }

    private static CssValueKeyword ToKeyword(CssValue value)
    {
        return KeywordAliases.Normalize(((CssKeywordValue)value).Keyword);
    }

    private StyleLength ToLength(CssValue value)
    {
        return value.Compute(_context) switch
        {
            CssKeywordValue keyword => new StyleLength(KeywordAliases.Normalize(keyword.Keyword)),
            CssNumericValue { Unit: CssUnit.Percentage } percentage => StyleLength.CreatePercentage(percentage.Number),
            CssNumericValue { Unit: CssUnit.Pixel } pixels => StyleLength.CreatePixels(pixels.Number),
            CssNumericValue number => StyleLength.CreateNumber(ToFinite(number.Number)),
            CssMathValue calculation => StyleLength.CreateCalculation(calculation),
            _ => throw new InvalidOperationException($"The value '{value}' is not a length."),
        };
    }

    // A percentage relates to the font of this element, so descendants inherit the pixels and not the percentage.
    private StyleLength ToLineHeight(CssValue value)
    {
        const float LayoutUnits = 64;
        var height = ToLength(value);
        if (!height.HasPercentage)
        {
            return height;
        }

        // Chromium only computes calculations with the precision of the layout.
        var pixels = height.Resolve(Font.FontSize);
        if (value is CssMathValue)
        {
            pixels = float.Floor(pixels * LayoutUnits) / LayoutUnits;
        }

        return StyleLength.CreatePixels(pixels);
    }

    private float ToPixels(CssValue value)
    {
        return ToLength(value).Number;
    }

    // Thin lines stay visible, and all others have a whole number of screen pixels.
    private float ToLineWidth(CssValue value)
    {
        var width = value is CssKeywordValue { Keyword: var keyword }
            ? GetLineWidth(keyword) * EffectiveZoom
            : ToPixels(value);
        return width is > 0 and < 1
            ? 1
            : float.Floor(width);
    }

    // The same for a distance, which can also be negative
    private float ToLineDistance(CssValue value)
    {
        var distance = ToPixels(value);
        return distance is > -1 and < 1
            ? float.Sign(distance)
            : float.Truncate(distance);
    }

    private static float GetLineWidth(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Thin => ThinWidth,
            CssValueKeyword.Medium => MediumWidth,
            CssValueKeyword.Thick => ThickWidth,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The keyword is not a width."),
        };
    }

    private float ToFontWeight(CssValue value)
    {
        const float MinimumWeight = 1;
        const float MaximumWeight = 1000;
        return value is CssKeywordValue { Keyword: var keyword }
            ? keyword switch
            {
                CssValueKeyword.Normal => NormalWeight,
                CssValueKeyword.Bold => BoldWeight,
                CssValueKeyword.Bolder => FindBolderWeight(_parent.Font.FontWeight),
                CssValueKeyword.Lighter => FindLighterWeight(_parent.Font.FontWeight),
                _ => throw new InvalidOperationException($"The value '{value}' is not a weight."),
            }
            : RoundFontNumber(float.Clamp(ToNumber(value), MinimumWeight, MaximumWeight));
    }

    // Fonts only know quarters of these numbers.
    private static float RoundFontNumber(float number)
    {
        const float Quarters = 4;
        return float.Floor(number * Quarters) / Quarters;
    }

    // The table for both words is in CSS Fonts.
    private static float FindBolderWeight(float weight)
    {
        const float BlackWeight = 900;
        return weight switch
        {
            < 350 => NormalWeight,
            < 550 => BoldWeight,
            _ => float.Max(weight, BlackWeight),
        };
    }

    private static float FindLighterWeight(float weight)
    {
        const float ThinnestWeight = 100;
        return weight switch
        {
            < 100 => weight,
            < 550 => ThinnestWeight,
            < 750 => NormalWeight,
            _ => BoldWeight,
        };
    }

    // The width of the letters, as a factor
    private float ToFontStretch(CssValue value)
    {
        return value.Compute(_context) switch
        {
            CssNumericValue percentage => RoundFontNumber((float)percentage.Number) / FullPercentage,
            CssKeywordValue { Keyword: var keyword } => keyword switch
            {
                CssValueKeyword.UltraCondensed => 0.5f,
                CssValueKeyword.ExtraCondensed => 0.625f,
                CssValueKeyword.Condensed => 0.75f,
                CssValueKeyword.SemiCondensed => 0.875f,
                CssValueKeyword.Normal => 1,
                CssValueKeyword.SemiExpanded => 1.125f,
                CssValueKeyword.Expanded => 1.25f,
                CssValueKeyword.ExtraExpanded => 1.5f,
                CssValueKeyword.UltraExpanded => 2,
                _ => throw new InvalidOperationException($"The value '{value}' is not a width."),
            },
            _ => throw new InvalidOperationException($"The value '{value}' is not a width."),
        };
    }

    private float ToNumber(CssValue value)
    {
        return value.Compute(_context) switch
        {
            CssNumericValue { IsPercentage: true } percentage => ToFinite(percentage.Number / FullPercentage),
            CssNumericValue number => ToFinite(number.Number),
            _ => throw new InvalidOperationException($"The value '{value}' is not a number."),
        };
    }

    // A very large number becomes the largest one, and not infinity.
    private static float ToFinite(double number)
    {
        return (float)double.Clamp(number, float.MinValue, float.MaxValue);
    }

    private float ToFraction(CssValue value)
    {
        return float.Clamp(ToNumber(value), 0, 1);
    }

    private float ToZoom(CssValue value)
    {
        var zoom = value is CssKeywordValue
            ? 1
            : ToNumber(value);
        return zoom == 0
            ? 1
            : zoom;
    }

    private int ToInteger(CssValue value)
    {
        // A number of the type "float" does not have enough digits for every integer.
        var number = (CssNumericValue)value.Compute(_context);
        return (int)double.Clamp(number.Number, int.MinValue, int.MaxValue);
    }

    // In the property "color" itself, "currentcolor" stands for the color of the parent.
    private StyleColor ToColor(CssValue value)
    {
        var computed = CssColorComputer.Compute(value, _context);
        return computed is CssColorValue color
            ? new StyleColor(color.Color)
            : new StyleColor(computed);
    }

    // The color of the text is set before all other colors.
    public void SetTextColor(CssValue value)
    {
        ChangeText().Color = new StyleColor(ToColor(value).Resolve(_parent.TextColor));
    }

    private static StyleDisplay ToDisplay(CssValue value)
    {
        return StyleDisplay.Create(value);
    }

    private static StyleTextLines ToLines(CssValue value)
    {
        var values = value is CssListValue list
            ? list.Values
            : ImmutableArray.Create(value);
        var lines = StyleTextLines.None;
        foreach (var item in values)
        {
            lines |= ToKeyword(item) switch
            {
                CssValueKeyword.None => StyleTextLines.None,
                CssValueKeyword.Underline => StyleTextLines.Underline,
                CssValueKeyword.Overline => StyleTextLines.Overline,
                CssValueKeyword.LineThrough => StyleTextLines.LineThrough,
                CssValueKeyword.Blink => StyleTextLines.Blink,
                CssValueKeyword.SpellingError => StyleTextLines.SpellingError,
                CssValueKeyword.GrammarError => StyleTextLines.GrammarError,
                _ => throw new InvalidOperationException($"The value '{value}' is not a line."),
            };
        }

        return lines;
    }
}
