using System;
using System.Collections.Immutable;
using System.Globalization;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Style;

namespace HyperText.Editing.Formats;

// A format whose property is inherited, so an inner element decides about its content.
internal sealed class InheritedFormat : CharacterFormat
{
    // A font is bold from this weight on.
    private const float MinimumBoldWeight = 600;

    private const float NormalWeight = 400;
    private const float BoldWeight = 700;
    private const string On = "on";

    public static readonly InheritedFormat Bold = new(
        CssPropertyId.FontWeight,
        [HtmlTag.B, HtmlTag.Strong],
        null,
        HtmlTag.B,
        "normal",
        static style => style.Font.FontWeight >= MinimumBoldWeight
            ? On
            : null);

    public static readonly InheritedFormat Italic = new(
        CssPropertyId.FontStyle,
        [HtmlTag.I, HtmlTag.Em, HtmlTag.Cite, HtmlTag.Dfn, HtmlTag.Var],
        null,
        HtmlTag.I,
        "normal",
        static style => style.Font.FontStyle is CssKeywordValue { Keyword: CssValueKeyword.Normal or CssValueKeyword.Initial }
            ? null
            : On);

    public static readonly InheritedFormat Font = new(
        CssPropertyId.FontFamily,
        [],
        HtmlAttribute.Face,
        null,
        null,
        static style => style.Font.FontFamily is CssKeywordValue { Keyword: CssValueKeyword.Initial }
            ? null
            : style.Font.FontFamily.ToString());

    public static readonly InheritedFormat Size = new(
        CssPropertyId.FontSize,
        [HtmlTag.Big, HtmlTag.Small],
        HtmlAttribute.Size,
        null,
        null,
        static style => FormatSize(style.Font.FontSize / style.EffectiveZoom));

    public static readonly InheritedFormat Color = new(
        CssPropertyId.Color,
        [],
        HtmlAttribute.Color,
        null,
        null,
        static style => style.TextColor.ToString());

    private readonly CssPropertyId _property;
    private readonly ImmutableArray<HtmlTag> _tags;

    // The attribute of the old element "font", or null
    private readonly HtmlAttribute? _attribute;

    // The short element for the format, or null
    private readonly HtmlTag? _wrapperTag;

    // The value of the property that switches the format off, or null
    private readonly string? _offValue;

    private readonly Func<ComputedStyle, string?> _findValue;

    public string PropertyName { get; }

    private InheritedFormat(
        CssPropertyId property,
        ImmutableArray<HtmlTag> tags,
        HtmlAttribute? attribute,
        HtmlTag? wrapperTag,
        string? offValue,
        Func<ComputedStyle, string?> findValue)
    {
        _property = property;
        PropertyName = CssProperties.GetName(property);
        _tags = tags;
        _attribute = attribute;
        _wrapperTag = wrapperTag;
        _offValue = offValue;
        _findValue = findValue;
    }

    // Prepares an element for a move into another one, so that its text looks the same there. This
    // only changes the element if the new place has other formats.
    public static void KeepAll(ContentTree tree, Element element, Element newParent)
    {
        if (element.ParentElement is not { } parent)
        {
            return;
        }

        foreach (var format in (InheritedFormat[])[Bold, Italic, Font, Size, Color])
        {
            var value = format.FindExactValueIn(tree, parent);
            if (value != format.FindExactValueIn(tree, newParent)
                && value == format.FindExactValueIn(tree, element)
                && !StyleText.IsSet(element, format.PropertyName))
            {
                format.SetOn(element, value);
            }
        }
    }

    // Prepares an element for text that moves from one block to another, so that it looks the same
    // there. This only includes the formats that the style of its old block defines, or also those
    // of the new one. The name of a block is not a format of its text, so the text of a heading
    // becomes normal text in a paragraph.
    public static void KeepDefined(ContentTree tree, Element block, Element newBlock, Element element, bool includesNewBlock)
    {
        foreach (var format in (InheritedFormat[])[Bold, Italic, Font, Size, Color])
        {
            var isDefined = format.IsDefinedOutside(block, newBlock) || (includesNewBlock && format.IsDefinedOutside(newBlock, block));
            var value = format.FindExactValueIn(tree, block);
            if (isDefined && value != format.FindExactValueIn(tree, newBlock))
            {
                format.SetOn(element, value);
            }
        }
    }

    // Removes everything from the style of an element that it would inherit anyway.
    public static void RemoveUseless(ContentTree tree, Element element)
    {
        if (element is not (SpanElement or FontElement or DivElement or ParagraphElement or ListItemElement) || element.ParentElement is not { } parent)
        {
            // The names of other elements define formats, too.
            return;
        }

        foreach (var format in (InheritedFormat[])[Bold, Italic, Font, Size, Color])
        {
            if (StyleText.Find(element, format.PropertyName) is not null && format.FindExactValueIn(tree, element) == format.FindExactValueIn(tree, parent))
            {
                StyleText.Set(element, format.PropertyName, null);
            }
        }
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        return _findValue(tree.GetStyle(container));
    }

    // Fonts can have more weights than normal and bold.
    public override string? FindExactValueIn(ContentTree tree, Element container)
    {
        if (_property is not CssPropertyId.FontWeight)
        {
            return FindValueIn(tree, container);
        }

        var weight = tree.GetStyle(container).Font.FontWeight;
        if (weight == NormalWeight)
        {
            return null;
        }

        return weight == BoldWeight
            ? On
            : weight.ToString(CultureInfo.InvariantCulture);
    }

    public override string? Normalize(string? value)
    {
        if (value is null || _wrapperTag is not null)
        {
            return value;
        }

        // Only the size depends on anything else, and absolute units have a fixed relation to each
        // other.
        return CssValueText.Parse(_property, value) switch
        {
            CssColorValue color => color.Color.ToString(),
            CssNumericValue { Unit: var unit } size when _property is CssPropertyId.FontSize && CssUnits.IsLength(unit) && !CssUnits.IsRelative(unit) =>
                FormatSize((float)(size.Number * CssUnits.GetCanonicalFactor(unit))),
            { } other => other.ToString(),
            _ => value,
        };
    }

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return IsPurpose(element)
            || (_attribute is { } attribute && element is FontElement && element.HasAttribute(attribute))
            || StyleText.Find(element, PropertyName) is not null;
    }

    public override bool IsPurpose(Element element)
    {
        return _tags.Contains(element.Tag);
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        StyleText.Set(element, PropertyName, null);
        if (_attribute is { } attribute && element is FontElement)
        {
            element.RemoveAttribute(attribute);
        }
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        if (value is On && _wrapperTag is { } tag)
        {
            return document.CreateElement(tag);
        }

        if ((value ?? _offValue) is not { } usedValue)
        {
            return null;
        }

        var wrapper = document.CreateElement(HtmlTag.Span);
        StyleText.Set(wrapper, PropertyName, usedValue);
        return wrapper;
    }

    // In a light font, the element "b" only selects the next weight, which is the normal one. A
    // style sheet can also change the look of each element.
    public override void Complete(ContentTree tree, Element wrapper, string? value)
    {
        // If the text does not define a font, it has the one around it, which can be that of the
        // reader.
        const string Inherited = "inherit";
        var normalValue = Normalize(value);
        if (!HasValue())
        {
            StyleText.Force(wrapper, PropertyName, FindText(value) ?? Inherited, HasValue);
        }

        bool HasValue()
        {
            return FindValueIn(tree, wrapper) == normalValue || FindExactValueIn(tree, wrapper) == normalValue;
        }
    }

    // A style sheet or a shorthand can also set the property, for example for the color of links.
    // The shorthand "font" even does so with the usual value.
    public override bool CanBeInside(ContentTree tree, Element element)
    {
        return base.CanBeInside(tree, element)
            && FindValueIn(tree, element) == FindValue(tree, element)
            && !StyleText.IsSet(element, PropertyName)
            && !(tree.HasRules(element) && tree.HasDeclaration(element, _property));
    }

    private static string FormatSize(float pixels)
    {
        const int Digits = 2;
        return MathF.Round(pixels, Digits).ToString(CultureInfo.InvariantCulture) + "px";
    }

    // Whether the style of a block sets the format, or that of an element around it which does not
    // contain the other block.
    private bool IsDefinedOutside(Element block, Element otherBlock)
    {
        for (var element = block; element is not null && !element.Contains(otherBlock); element = element.ParentElement)
        {
            if (StyleText.Find(element, PropertyName) is not null)
            {
                return true;
            }
        }

        return false;
    }

    private void SetOn(Element element, string? value)
    {
        if (FindText(value) is { } text)
        {
            StyleText.Set(element, PropertyName, text);
        }
    }

    // The value of the property, or null if the format cannot be switched off
    private string? FindText(string? value)
    {
        const string BoldValue = "bold";
        const string ItalicValue = "italic";
        var onValue = _property is CssPropertyId.FontWeight
            ? BoldValue
            : ItalicValue;
        return value is On
            ? onValue
            : value ?? _offValue;
    }
}
