using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Cleaning;

// Reduces the attributes of pasted content. Browsers copy text with all of its properties, most of
// which only have their usual values.
internal sealed class PasteStyles
{
    private static readonly CssParserContext Context = new(true, false, CssParserOptions.Default);

    // Formats that are a part of the content
    private static readonly ImmutableHashSet<CssPropertyId> BasicProperties =
    [
        CssPropertyId.FontStyle,
        CssPropertyId.FontWeight,
        CssPropertyId.ListStyleType,
        CssPropertyId.TextDecorationLine,
        CssPropertyId.VerticalAlign,
    ];

    // What a table needs to look like one
    private static readonly ImmutableHashSet<CssPropertyId> TableProperties =
    [
        CssPropertyId.BorderBottomColor,
        CssPropertyId.BorderBottomStyle,
        CssPropertyId.BorderBottomWidth,
        CssPropertyId.BorderCollapse,
        CssPropertyId.BorderLeftColor,
        CssPropertyId.BorderLeftStyle,
        CssPropertyId.BorderLeftWidth,
        CssPropertyId.BorderRightColor,
        CssPropertyId.BorderRightStyle,
        CssPropertyId.BorderRightWidth,
        CssPropertyId.BorderTopColor,
        CssPropertyId.BorderTopStyle,
        CssPropertyId.BorderTopWidth,
        CssPropertyId.Height,
        CssPropertyId.PaddingBottom,
        CssPropertyId.PaddingLeft,
        CssPropertyId.PaddingRight,
        CssPropertyId.PaddingTop,
        CssPropertyId.TextAlign,
        CssPropertyId.Width,
    ];

    private static readonly ImmutableHashSet<CssPropertyId> LookProperties =
    [
        CssPropertyId.BackgroundColor,
        CssPropertyId.BackgroundImage,
        CssPropertyId.BackgroundPositionX,
        CssPropertyId.BackgroundPositionY,
        CssPropertyId.BackgroundRepeat,
        CssPropertyId.BackgroundSize,
        CssPropertyId.BorderBottomLeftRadius,
        CssPropertyId.BorderBottomRightRadius,
        CssPropertyId.BorderTopLeftRadius,
        CssPropertyId.BorderTopRightRadius,
        CssPropertyId.Color,
        CssPropertyId.Direction,
        CssPropertyId.FontFamily,
        CssPropertyId.FontSize,
        CssPropertyId.FontVariantCaps,
        CssPropertyId.LetterSpacing,
        CssPropertyId.LineHeight,
        CssPropertyId.MarginBottom,
        CssPropertyId.MarginLeft,
        CssPropertyId.MarginRight,
        CssPropertyId.MarginTop,
        CssPropertyId.MaxWidth,
        CssPropertyId.TextDecorationColor,
        CssPropertyId.TextDecorationStyle,
        CssPropertyId.TextIndent,
        CssPropertyId.TextTransform,
        CssPropertyId.TextWrapMode,
        CssPropertyId.WhiteSpaceCollapse,
    ];

    // The attributes for the arrangement and the look of a formula
    private static readonly ImmutableHashSet<string> FormulaAttributes =
    [
        "accent",
        "accentunder",
        "alttext",
        "columnspan",
        "depth",
        "display",
        "displaystyle",
        "form",
        "largeop",
        "linethickness",
        "lspace",
        "mathbackground",
        "mathcolor",
        "mathsize",
        "mathvariant",
        "maxsize",
        "minsize",
        "movablelimits",
        "notation",
        "rspace",
        "scriptlevel",
        "stretchy",
        "symmetric",
        "voffset",
    ];

    private readonly PasteMode _mode;

    // The inherited properties that an element or one around it sets. Even a usual value matters
    // there.
    private readonly Dictionary<ContainerNode, ImmutableHashSet<CssPropertyId>> _properties = [];

    public bool KeepsFonts => _mode is PasteMode.KeepFormatting;

    public PasteStyles(PasteMode mode)
    {
        _mode = mode;
    }

    public void Apply(DocumentFragment content)
    {
        var elements = new List<Element>();
        foreach (var node in content.Descendants)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        // The outer elements come first.
        _properties.Add(content, []);
        foreach (var element in elements)
        {
            RemoveAttributes(element);
            ReduceStyle(element);
        }
    }

    private void RemoveAttributes(Element element)
    {
        var names = new List<AttributeName>();
        foreach (var attribute in element.Attributes.Entries)
        {
            var isAllowed = IsAllowed(element, attribute.Name.Attribute)
                || (element is MathMlElement && FormulaAttributes.Contains(attribute.Name.LocalName));
            if (!isAllowed)
            {
                names.Add(attribute.Name);
            }
        }

        foreach (var name in names)
        {
            element.RemoveAttribute(name);
        }
    }

    private bool IsAllowed(Element element, HtmlAttribute attribute)
    {
        switch (attribute)
        {
            case HtmlAttribute.Alt:
            case HtmlAttribute.Border:
            case HtmlAttribute.Cellpadding:
            case HtmlAttribute.Cellspacing:
            case HtmlAttribute.Colspan:
            case HtmlAttribute.Dir:
            case HtmlAttribute.Height:
            case HtmlAttribute.Href:
            case HtmlAttribute.Reversed:
            case HtmlAttribute.Rowspan:
            case HtmlAttribute.Span:
            case HtmlAttribute.Src:
            case HtmlAttribute.Srcset:
            case HtmlAttribute.Start:
            case HtmlAttribute.Style:
            case HtmlAttribute.Title:
            case HtmlAttribute.Type:
            case HtmlAttribute.Valign:
            case HtmlAttribute.Value:
            case HtmlAttribute.Width:
                return true;
            case HtmlAttribute.Align:
                return KeepsFonts || IsTablePart(element);
            case HtmlAttribute.Bgcolor:
            case HtmlAttribute.Color:
            case HtmlAttribute.Face:
            case HtmlAttribute.Size:
                return KeepsFonts;
            default:
                return false;
        }
    }

    private static bool IsTablePart(Element element)
    {
        return element is TableElement or TableSectionElement or TableRowElement or TableCellElement or TableColumnElement;
    }

    private void ReduceStyle(Element element)
    {
        var outerProperties = _properties[element.Parent!];
        var tagProperties = FindTagProperties(element);
        if (element.GetAttribute(HtmlAttribute.Style) is not { } text)
        {
            _properties.Add(element, outerProperties.Union(tagProperties));
            return;
        }

        var declarations = new List<CssDeclaration>(new CssRuleParser(text, Context).ReadInlineStyle());
        declarations.RemoveAll(item => !IsAllowed(element, item));
        if (SwitchesOff(element, declarations))
        {
            // Google Docs puts everything into such an element.
            var replacement = BlockEditor.Rename(element, HtmlTag.Span);
            element = replacement;
            tagProperties = [];
        }

        declarations.RemoveAll(item => IsUsual(item) && !outerProperties.Contains(item.Property) && !tagProperties.Contains(item.Property));
        var properties = outerProperties.Union(tagProperties);
        foreach (var declaration in declarations)
        {
            properties = properties.Add(declaration.Property);
        }

        _properties.Add(element, properties);
        var result = CssDeclarationWriter.Write(declarations);
        if (result.Length == 0)
        {
            element.RemoveAttribute(HtmlAttribute.Style);
        }
        else
        {
            element.SetAttribute(HtmlAttribute.Style, result);
        }
    }

    private bool IsAllowed(Element element, CssDeclaration declaration)
    {
        if (declaration.CustomName is not null)
        {
            return false;
        }

        // A file on the disk only exists there, and its name would reveal something about the user.
        const string FileProtocol = "file:";
        var property = declaration.Property;
        if (property is CssPropertyId.BackgroundImage && declaration.Value.ToString()!.Contains(FileProtocol, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (BasicProperties.Contains(property))
        {
            return true;
        }

        return KeepsFonts
            ? LookProperties.Contains(property) || TableProperties.Contains(property)
            : IsTablePart(element) && TableProperties.Contains(property);
    }

    // Whether a property has the value that also applies if the declaration is missing.
    private static bool IsUsual(CssDeclaration declaration)
    {
        const double NormalWeight = 400;
        return declaration switch
        {
            { Value: CssKeywordValue { Keyword: CssValueKeyword.Initial } } => true,
            { Property: CssPropertyId.FontWeight, Value: CssNumericValue { Number: NormalWeight } } => true,
            { Property: CssPropertyId.TextIndent or CssPropertyId.LetterSpacing, Value: CssNumericValue { Number: 0 } } => true,

            // The usual font is that of the reader, and "serif" can be another one.
            { Property: CssPropertyId.FontFamily } => false,
            _ => declaration.Value.ToString() == CssInitialValues.GetValue(declaration.Property).ToString(),
        };
    }

    // Whether the style works against the only purpose of an element, for example with
    // "font-weight: normal" on "b".
    private static bool SwitchesOff(Element element, List<CssDeclaration> declarations)
    {
        CssPropertyId? purpose = element.Tag switch
        {
            HtmlTag.B or HtmlTag.Strong => CssPropertyId.FontWeight,
            HtmlTag.Em or HtmlTag.I => CssPropertyId.FontStyle,
            _ => null,
        };
        return purpose is not null && declarations.Exists(item => item.Property == purpose && IsUsual(item));
    }

    // The properties that an element has because of its name
    private static ImmutableHashSet<CssPropertyId> FindTagProperties(Element element)
    {
        switch (element.Tag)
        {
            case HtmlTag.H1:
            case HtmlTag.H2:
            case HtmlTag.H3:
            case HtmlTag.H4:
            case HtmlTag.H5:
            case HtmlTag.H6:
                return [CssPropertyId.FontWeight, CssPropertyId.FontSize, CssPropertyId.MarginBottom, CssPropertyId.MarginTop];
            case HtmlTag.B:
            case HtmlTag.Strong:
                return [CssPropertyId.FontWeight];
            case HtmlTag.Th:
                return [CssPropertyId.FontWeight, CssPropertyId.TextAlign, CssPropertyId.VerticalAlign];
            case HtmlTag.Cite:
            case HtmlTag.Dfn:
            case HtmlTag.Em:
            case HtmlTag.I:
            case HtmlTag.Var:
                return [CssPropertyId.FontStyle];
            case HtmlTag.Code:
            case HtmlTag.Kbd:
            case HtmlTag.Samp:
            case HtmlTag.Tt:
                return [CssPropertyId.FontFamily, CssPropertyId.FontSize];
            case HtmlTag.Pre:
                return [CssPropertyId.FontFamily, CssPropertyId.FontSize, CssPropertyId.MarginBottom, CssPropertyId.MarginTop, CssPropertyId.TextWrapMode, CssPropertyId.WhiteSpaceCollapse];
            case HtmlTag.A:
            case HtmlTag.Del:
            case HtmlTag.Ins:
            case HtmlTag.S:
            case HtmlTag.Strike:
            case HtmlTag.U:
                return [CssPropertyId.Color, CssPropertyId.TextDecorationLine];
            case HtmlTag.Sub:
            case HtmlTag.Sup:
                return [CssPropertyId.FontSize, CssPropertyId.VerticalAlign];
            case HtmlTag.Blockquote:
            case HtmlTag.Dd:
            case HtmlTag.Dl:
            case HtmlTag.Ol:
            case HtmlTag.P:
            case HtmlTag.Ul:
                return [CssPropertyId.ListStyleType, CssPropertyId.MarginBottom, CssPropertyId.MarginLeft, CssPropertyId.MarginRight, CssPropertyId.MarginTop, CssPropertyId.PaddingLeft];
            case HtmlTag.Center:
            case HtmlTag.Table:
                return [CssPropertyId.TextAlign];
            case HtmlTag.Td:
                return [CssPropertyId.PaddingBottom, CssPropertyId.PaddingLeft, CssPropertyId.PaddingRight, CssPropertyId.PaddingTop, CssPropertyId.VerticalAlign];
            default:
                return [];
        }
    }
}
